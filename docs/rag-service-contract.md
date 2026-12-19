# Python RAG servisi sözleşmesi

OrbitNet API'si (`RemoteRagPipeline`, `RemoteQuizGenerator`) bu sözleşmeye göre Python servisini (`rag/`, FastAPI) çağırır.
Sözleşme değişirse önce bu dosya, sonra iki taraf güncellenir.

- Varsayılan adres: `http://localhost:8001` (`Rag:Remote:BaseUrl`)
- Seçim: `Rag:Mode = Remote` (varsayılan `Fake`)
- Tüm gövdeler UTF-8 JSON, alan adları camelCase.
- `chunkId`, `data/chunks.jsonl` içindeki parça kimliğidir (dosyada alan adı `id`; veritabanında `chunks.chunk_id`).
  Parçalar API tarafında `dotnet run --project src/OrbitNet.Indexer -- --import-chunks` ile Postgres'e aktarılır;
  atıf ve quiz kayıtları bu satırlara bağlanır.

## POST /answer

İstek:

```json
{
  "question": "DbContext neden kısa ömürlü olmalı?",
  "history": [
    { "role": "user", "content": "DbContext nedir?" },
    { "role": "assistant", "content": "DbContext, veritabanı oturumunu temsil eder…" }
  ],
  "chapterSlug": "ef-core-dbcontext"
}
```

- `history`: en fazla 6 mesaj, eskiden yeniye; mevcut soru dahil değildir. `role`: `user` | `assistant`.
- `chapterSlug`: bölümle sınırlı arama için; yoksa `null`.

Yanıt: `Content-Type: text/event-stream`. Olay sırası şunlardan biridir:

```
meta -> citations -> delta* -> done      (cevap)
meta -> refusal -> done                  (ret)
error                                    (herhangi bir noktada, akışı bitirir)
```

| Olay | Veri |
|---|---|
| `meta` | `{ "rewrittenQuery": string, "condition": string }` |
| `citations` | `{ "items": [{ "n": 1, "chunkId": string, "url": string, "title": string, "headingPath": string, "quote": string }] }` |
| `delta` | `{ "text": string }` |
| `refusal` | `{ "reason": "not_found" \| "out_of_scope" }` |
| `done` | `{ "usage": { "inputTokens": int, "outputTokens": int }, "latencyMs": int }` |
| `error` | `{ "message": string }` |

Örnek (cevap):

```
event: meta
data: {"rewrittenQuery":"DbContext lifetime short-lived unit of work","condition":"hybrid+rerank"}

event: citations
data: {"items":[{"n":1,"chunkId":"1e07c393bc03cf60991eac250cc50c84","url":"https://learn.microsoft.com/en-us/ef/core/dbcontext-configuration#the-dbcontext-lifetime","title":"DbContext Lifetime, Configuration, and Initialization","headingPath":"The DbContext lifetime","quote":"The lifetime of a DbContext begins when the instance is created…"}]}

event: delta
data: {"text":"DbContext tek bir iş birimi için tasarlandığından "}

event: delta
data: {"text":"kısa ömürlüdür [1]."}

event: done
data: {"usage":{"inputTokens":812,"outputTokens":64},"latencyMs":2310}
```

Örnek (ret):

```
event: meta
data: {"rewrittenQuery":"Python decorators","condition":"hybrid+rerank"}

event: refusal
data: {"reason":"out_of_scope"}

event: done
data: {"usage":{"inputTokens":0,"outputTokens":0},"latencyMs":420}
```

Örnek (hata):

```
event: error
data: {"message":"embedding sağlayıcısı zaman aşımına uğradı"}
```

### API tarafındaki davranış

- `meta` istemciye iletilmez; `rewrittenQuery` ve `condition` istek başına `RagTrace`'e, `rewrittenQuery` ayrıca kullanıcı mesajına yazılır.
- `citations.items[].quote` → mevcut atıfın `snippet` alanı. Aktif indeks sürümünde olmayan `chunkId` istemciye iletilir ama kaydedilmez ve uyarı loglanır; cevap kesilmez. Eski sürüme geri düşülmez.
- `refusal.reason` olduğu gibi iletilir; `done` değerleri (`usage`, `latencyMs`) `RagTrace`'e de yazılır.
- Bilinmeyen olay adları yok sayılır (ileriye dönük uyumluluk).
- `error` olayı, `done`'dan önce biten akış, bağlantı hatası, HTTP hata kodu ya da zaman aşımı: web istemcisine
  `error` olayı (`{ "code": "rag_unavailable", "message": "Dil servisine ulaşılamadı." }`) gider. Hiç `delta` gelmediyse
  asistan mesajı kaydedilmez; yarım cevap geldiyse o ana kadarki metin `is_complete = false` ile kaydedilir.
- Zaman aşımı (`Rag:Remote:Timeout`, varsayılan 30 sn) yanıt başlığı için ve ardışık iki olay arasındaki bekleme için ayrı ayrı uygulanır.

## POST /quiz

İstek:

```json
{
  "chapterSlug": "ef-core-dbcontext",
  "sources": [
    { "url": "https://learn.microsoft.com/en-us/ef/core/dbcontext-configuration", "anchor": "the-dbcontext-lifetime" }
  ],
  "count": 5
}
```

`sources`: bölümün görevlerindeki kaynak sayfa ve başlık anchor'ları (`chapter_tasks.url`, `section_anchor`).

Yanıt (`200 application/json`):

```json
{
  "questions": [
    {
      "question": "DbContext'in ömrü ne zaman biter?",
      "options": ["Dispose edildiğinde", "Uygulama kapanınca", "SaveChanges sonrası", "İlk sorguda"],
      "correctIndex": 0,
      "explanation": "Bağlamın ömrü dispose edildiğinde biter.",
      "sourceQuote": "The lifetime of a DbContext begins when the instance is created and ends when the instance is disposed.",
      "chunkId": "1e07c393bc03cf60991eac250cc50c84"
    }
  ]
}
```

API tarafında doğrulanır; biri tutmazsa quiz üretilemez (`502`, "Quiz üretilemedi."):

- Tam `count` soru dönmeli.
- Her soruda tam 4 dolu seçenek, `0 <= correctIndex <= 3`.
- `question`, `explanation`, `sourceQuote`, `chunkId` dolu; `chunkId` aktif indeks sürümünde bulunmalı.

Zaman aşımı: `Rag:Remote:QuizTimeout` (varsayılan 90 sn).

## GET /health

Servis hazırsa `200` ve gövde:

```json
{ "chunksSha256": "9f2c…e1" }
```

`chunksSha256`: servisin yüklediği `data/chunks.jsonl` dosyasının baytlarının SHA-256'sı (küçük harf hex, 64 karakter).
`--import-chunks` aynı değeri `index_versions.strategy` içine `chunks_sha256` olarak yazar. İkisi farklıysa Python
başka bir parça kümesi üzerinde çalışıyordur ve atıflar bilinmeyen `chunkId`'ye düşer.

API'nin `GET /health` ucu Remote modda bunu denetler (`Rag:Remote:HealthTimeout`, varsayılan 3 sn):

| Durum | Yanıt |
|---|---|
| Python ulaşılamıyor / 200 değil | `503` |
| Hash'ler aynı | `200 { "status": "Healthy", "database": "postgres", "rag": "python" }` |
| Hash'ler farklı, Python hash bildirmiyor, etkin indeks sürümü yok ya da sürümde hash yok | `200 { "status": "Degraded", …, "message": "<açıklama>" }` |

## Mesaj kalıcılığı

Asistan mesajları `messages` tablosunda şu kolonları taşır; `done` olayından doldurulur:

| Kolon | Anlam |
|---|---|
| `is_complete` | `false`: akış `delta`'dan sonra koptu, cevap yarım. Varsayılan `true`. |
| `input_tokens`, `output_tokens` | `done.usage` (yarım cevapta boş) |
| `latency_ms` | `done.latencyMs` (yarım cevapta boş) |
| `rag_condition` | `meta.condition` |

`is_complete = false` mesajlar `/answer` isteğinin `history` alanına girmez. Hiç `delta` gelmeden biten akışta
asistan mesajı kaydedilmez. Remote modda atıf ve quiz `chunkId`'leri yalnızca etkin indeks sürümünde aranır.

## Ayarlar

```json
"Rag": {
  "Mode": "Remote",
  "Remote": {
    "BaseUrl": "http://localhost:8001",
    "Timeout": "00:00:30",
    "QuizTimeout": "00:01:30",
    "HealthTimeout": "00:00:03"
  }
}
```

`Mode = Remote` iken `Rag:Steps` gerekmez.
