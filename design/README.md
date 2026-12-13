# OrbitNet

OrbitNet, resmi EF Core 10 dokümantasyonuna dayanan Türkçe bir öğrenme platformu. Kullanıcı bir soru sorar, sistem dokümandan parçalar getirir ve cevabı **yalnızca** o parçalara dayanarak yazar — her iddianın yanında kaynağı durur.

Kullanıcı bir astronot, yardımcısı robot Linq. **Netera** bir yıldız sistemi; her bölüm bu sistemdeki bir gezegen. Hikâye hafiftir: az metin, çok his. Başarı hissini animasyon, rozet, ilerleme çubuğu ve birkaç saniyelik kutlamalar verir — uzun diyalog ya da ara sahne yoktur. **Her sahnede ve kutlamada "Geç" vardır.**

MVP'de **üç bölüm** vardır. İlerleme ölçüsü her yerde aynıdır: *tamamlanan bölüm / toplam bölüm*.

## Öğrenme akışı — tasarımın omurgası

Her bölüm **3 görevden** oluşur. Her görevin üç adımı vardır:

| Adım | Ne var | Zorunlu mu |
| --- | --- | --- |
| **Oku** | 4-6 cümlelik Türkçe özet + "Resmi dokümanda oku" bağlantısı | hayır |
| **Sor** | 2-3 tıklanabilir başlangıç sorusu + serbest soru | hayır |
| **Uygula** | Dokümandaki örnek koddan boşluk doldurma alıştırması | **evet** |

Görev, **alıştırma çözülünce** tamamlanır. Bölüm, 3 görev bitip quiz geçilince (en az **3/5**) tamamlanır. **Quiz baştan açıktır**; görevler bir öneridir, kilit değil.

Alıştırmanın altı durumu ve puanı: boş → yanlış ("Bir daha dene" + "İpucu al") → 1. ipucu → 2. ipucu → çözüm gösterildi (*+0*, görev yine tamamlanır) → doğru (*+15*, ipucu alındıysa *+10*). Hiçbir yolda kullanıcı kilitlenmez.

## İçeriğin kuralları

**Kaynağı olmayan cümle yazılmaz.** Cevabın içindeki her iddia bir `CiteChip` ile biter; o rozet kaynak panelindeki karta gider. Kaynak bulunamazsa cevap üretilmez — `Notice` çıkar ve bunu söyler.

**Üç ses vardır, karışmazlar.**

| Ses | Nerede | Nasıl |
| --- | --- | --- |
| Arayüz | Butonlar, etiketler, başlıklar | Inter, kısa, emir kipi |
| Linq | **Cevabın yalnızca üstünde, tek satır** | italik serif, `kum-sarisi` |
| Doküman | Alıntılar ve kaynak yolları | serif, İngilizce orijinali, **çevrilmez** |

Cevabın gövdesi hiçbir zaman Linq'in ağzından yazılmaz. "Nasıl çalışır" sayfasında hikâye hiç yoktur: maskot, gezegen ve oyun dili kullanılmaz.

**Hata metni kullanıcıyı suçlamaz.** Kalıp üç adımdır: ne arandı, ne bulunamadı, ne denenebilir. Üç cümleyi geçmez.

## Gezegenler

Her bölüm bir piksel gezegendir. **Gezegenlerin adı yoktur** — yalnızca bölüm adıyla anılırlar. Yanlarında çap, nüfus ya da kurgusal açıklama **bulunmaz**; yalnızca bölüm adı, bölüm numarası ve ilerleme yazar (ör. `2/3 görev · quiz geçildi`).

Görseller koddan üretilir: girdi bir **tohum** ve beş renkli bir **palettir** (`verdant`, `desert`, `ice`, `ember`, `ocean`). Dosya saklanmaz; aynı tohum her zaman aynı gezegeni verir.

Dört durum ve her birinin iki işareti: `kilit` gri tonlu + kesikli halka · `acik` tam renk · `devam` yörüngede küçük Linq simgesi · `bitti` ince parlak halka. Durum her zaman yanındaki metinde de yazar.

## Görsel temeller

### Renk

İki tema: **Gece** (varsayılan) ve **Aydınlık**. Her token iki değer taşır; bileşenlerde sabit renk yoktur.

Palet üç halkadan oluşur:

- **Zemin merdiveni** — `uzay-900` (sayfa) → `uzay-800` (çukur) → `uzay-700` (kart) → `uzay-600` (yükseltilmiş). Derinlik gölgeyle değil, bu dört tonla ve `cizgi-500` saç teliyle anlatılır. Sistemde **tek gölge** vardır: `shadow-bildirim`.
- **Mürekkep merdiveni** — `krem-100` → `krem-300` → `krem-400` → `krem-500` (12px'in altına inmez).
- **Üç vurgu** — mercan `sinyal-turuncu` (ana eylem, aktif öğe), adaçayı `yaprak-yesil` (doğru, ilerleme, kaynak numaraları), tozlu mavi `okyanus-mavi` (ikincil). Ödül ve anlatı için `kum-sarisi`. Bir ekranda **tek bir turuncu nesne** bulunur.

Dolu vurgu yüzeylerinin üstündeki mürekkep ayrı bir token'dır: `uzerine-murekkep` (gecede koyu, aydınlıkta beyaz). Buton metnini doğrudan `uzay-900` ile yazma.

`gezegen-*` token'ları yalnızca gezegen üretecinin girdisidir; arayüzde kullanılmaz.

### Tipografi

Dört aile, dört iş: **Pixelify Sans** (marka, etiketler, sayaçlar, büyük başlıklar), **Inter** (arayüzün tamamı), **Source Serif 4** (Linq'in cümlesi ve doküman alıntıları), **JetBrains Mono** (kod, adım numaraları, ölçümler). Piksel yazı 13px'in altına inmez; 46px'i yalnızca karşılama ekranı kullanır.

### Boşluk ve köşe

Ölçek 2px'in katlarıdır; omurga **4 / 8 / 12 / 24**. Kart iç boşluğu 16–20px, panel 18–24px, sayfa kenarı 32px (telefonda 16px), sütun arası 28px. Köşe yarıçapı bileşenin ağırlığına göre büyür: rozet 4 → sekme 10 → buton ve kart 12 → kutu 14 → balon ve giriş 16 → bildirim 18 → tuval 20.

Dokunma hedefi 44px'in altına inmez; birincil butonlar 48px'tir.

### Düzen

Masaüstü 1280px, gövde en fazla 1360px. Sohbet üç sütunludur (geçmiş 260 · akış esner · kaynaklar 340). Quiz tek sütun 720px'e sıkışır.

Telefon 390px: üst menü daralır (menü butonu), gezinme alta geçer, sütunlar tek sütuna iner, sayfa kenarı 16px olur.

## İkonografi ve illüstrasyon

İkonlar `stroke` ile çizilir: 24×24 kutu, 2.4px kalınlık, yuvarlak uç. Tik, çarpı, ok, ampul, yenile ve kilit pakette gelir.

Ufuk sahnesi (`Horizon`) ve gezegenler **özgün SVG'dir ve koddan üretilir**. Linq ve rozetler de özgün SVG'dir. İnternetten görsel, emoji ve gradyan yığını yoktur; grain dışında doku kullanılmaz.

## Erişilebilirlik

Bütün metin renkleri iki temada da kendi zemininde ölçüldü ve **hepsi 4.5:1'i geçiyor**. En dar çiftler: gecede `sinyal-turuncu` / `uzay-700` 4.6:1, aydınlıkta `sinyal-turuncu` / `uzay-800` 4.8:1. Vurgu renkleri `uzay-600` üstünde metin olarak kullanılmaz.

Taslaklardaki mercan `#e8603f` bir basamak açıldı (`#ea6440`): kart zemininde 4.47:1 ile eşiğin altında kalıyordu.

Kenarlık renkleri (`cizgi-500` 1.4:1, `cizgi-400` gecede 1.7:1) 3:1'in altındadır. Bu bilinçlidir — çerçeveler dekoratiftir — ve şu sonucu doğurur: **kenarlık tek başına durum anlatmaz.** Her durumun en az iki işareti olur:

- Doğru şık: 2px yeşil kenarlık + `dogru-zemin` + tik ikonu
- Yanlış şık: 2px turuncu kenarlık + `yanlis-zemin` + çarpı ikonu
- Alıştırma: renk + ikon + metin, alan ayrıca `aria-invalid`
- Gezegen durumu: renk/doygunluk + halka + yanındaki yazılı durum
- Odak: her kontrolde `:focus-visible` ile turuncu halka — kaldırma

Formlarda gerçek `button`, `input` ve `label` kullanılır; gizli etiketler `ob-gizli-etiket` ile verilir. İlerleme çubukları `role="img"` ile "3 bölümden 1 tamam" biçiminde okunur.

Animasyonlar `prefers-reduced-motion: reduce` ayarında durur; bu kural `bundle.css`'in sonundadır ve kaldırılmaz.

## Yer tutucular

Gerçek içerik yerine: `[BÖLÜM ADI]`, `[GİRİŞ METNİ]`, `[KAPANIŞ METNİ]`, `[GÖREV HEDEFİ]`, `[ÖZET]`, `[BAŞLANGIÇ SORUSU]`, `[ALIŞTIRMA KODU]`, `[İPUCU 1]`, `[İPUCU 2]`, `[ÇÖZÜM]`, `[QUIZ SORUSU]`, `[SEÇENEK]`, `[KAYNAK BAŞLIĞI]`, `[KAYNAK ALINTISI]`, `[PUAN]`, `[SERİ]`, `[KALAN SORU]`. Örnek sohbet cevabı ve örnek alıştırma gerçek EF Core metnini kullanır (AddDbContext, AsNoTracking).

## Sistemde olmayanlar

Tablo bileşeni, modal, seçim ve onay kutuları, bildirim merkezi. Bunlar tarifte geçmediği için uydurulmadı; gerektiğinde ölçülerek eklenmeli. Font dosyaları da sistemde tutulmuyor: dört aile de Google Fonts'tan yüklenir.
