# OrbitNet

Resmi .NET 10 dokümantasyonuna dayanan, Türkçe sorulara kaynaklı cevap veren ve öğrenmeyi bir uzay hikâyesine bağlayan RAG tabanlı bir öğrenme platformu.

## Nasıl çalıştırılır

Gereksinimler: .NET 10 SDK, Docker, [Ollama](https://ollama.com/download).

### 1. Veritabanı (Postgres + pgvector)

```bash
cp .env.example .env        # değerleri düzenle; .env commit edilmez
docker compose up -d        # ilk açılışta "vector" eklentisi otomatik kurulur
```

### 2. Ollama (yerel, Docker'da değil)

Docker, Mac'te GPU'ya (Metal) erişemediği için Ollama'yı yerel kur ve modeli çek:

```bash
brew install ollama         # ya da ollama.com/download
ollama serve                # uygulama zaten çalışıyorsa gerekmez
ollama pull qwen3:8b        # model adı: src/OrbitNet.Api/appsettings.Development.json -> Llm:Model
```

Başka bir model kullanmak için `Llm:Model` ayarını değiştir (dosyada ya da `dotnet user-secrets set "Llm:Model" "<model>"`).

### 3. Gizli ayarlar

Postgres bağlantı dizesi (şifre `.env` içindekiyle aynı olmalı):

```bash
dotnet user-secrets set "ConnectionStrings:Postgres" "Host=localhost;Port=5432;Database=orbitnet;Username=orbitnet;Password=<.env'deki şifre>" --project src/OrbitNet.Api
```

Anthropic (test ve demo için; `Llm:Provider` = `Anthropic`) kullanacaksan anahtarı yalnızca secrets'a yaz:

```bash
dotnet user-secrets set "Llm:ApiKey" "<anahtar>" --project src/OrbitNet.Api
dotnet user-secrets set "Llm:Provider" "Anthropic" --project src/OrbitNet.Api
```

GitHub girişi (Development dışında) için bir [GitHub OAuth uygulaması](https://github.com/settings/developers) oluştur;
callback adresi `https://<alan-adı>/auth/callback` olmalı. Development'ta giriş yoktur, herkes sabit test kullanıcısıdır.

```bash
dotnet user-secrets set "Auth:GitHub:ClientId" "<id>" --project src/OrbitNet.Api
dotnet user-secrets set "Auth:GitHub:ClientSecret" "<secret>" --project src/OrbitNet.Api
```

`Limits:Secret`, girişsiz çerezi imzalar ve IP özetine tuz olur; Development dışında zorunludur
(uzun, rastgele bir değer; değiştirilirse girişsiz kimlikler sıfırlanır).

Yayında bunlar ortam değişkeni olarak verilir (`Llm__ApiKey`, `ConnectionStrings__Postgres`,
`Auth__GitHub__ClientId`, `Auth__GitHub__ClientSecret`, `Limits__Secret`).

TLS'i bir ters vekil sonlandırıyorsa `ASPNETCORE_FORWARDEDHEADERS_ENABLED=true` verilmelidir; yoksa GitHub'a giden
`redirect_uri` `http://` olur ve girişsiz limit herkesi vekilin IP'si olarak görür.

Günlük haklar `Limits:*`, global bütçe sigortası `Budget:*` ayarlarındadır (`appsettings.json`).

### 4. Çalıştır

```bash
dotnet run --project src/OrbitNet.Api
curl http://localhost:5005/health            # Postgres kontrolü
curl http://localhost:5005/api/dev/llm-ping  # yalnızca Development: cevap, model ve süre
```

Development ortamında Api açılışta migration'ları uygular, `content/chapters.json` bölümlerini, sabit test kullanıcısını ve (retriever/quiz sahte iken) pasif bir sahte indeksi yazar. Production'da bunların hiçbiri çalışmaz; test kullanıcısı da yoktur. Yeni migration eklemek için (`dotnet tool install -g dotnet-ef`):

```bash
dotnet ef migrations add <Ad> --project src/OrbitNet.Infrastructure -o Data/Migrations
```

API belgesi `http://localhost:5005/openapi/v1.json`, deneme arayüzü (yalnızca Development) `http://localhost:5005/scalar`. Akışlı sohbeti denemek için:

```bash
curl -N http://localhost:5005/api/chat -H 'content-type: application/json' -d '{"message":"DbContext nedir?"}'
```

### Test

```bash
dotnet build && dotnet test   # veritabanı testleri için Docker çalışıyor olmalı (Testcontainers)
```

## Mimari

## Lisans
