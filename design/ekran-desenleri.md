# Ekran desenleri

Dokuz masaüstü ekranı, üç telefon hâli ve bir açık tema panosu. Hepsi Bileşenler sekmesinde "Ekranlar" grubunda; durum varyasyonları "Durumlar" grubunda ve ilgili bileşenin kendi panosunda.

## Ortak iskelet

1. **Yıldız katmanı** — `StarField`, mutlak konumlu, `aria-hidden`.
2. **Üst menü** — `TopBar`: logo, Sohbet · Bölümler · Keşif günlüğü · Nasıl çalışır; sağda bölüm ilerlemesi, kalan soru hakkı, profil ya da "Giriş yap".
3. **Gövde** — en fazla 1360px, 32px kenar boşluğu, bölümler arası 28px.

Telefonda üst menü daralır ve gezinme alt çubuğa geçer; alt çubuktaki her hedef 48px yüksekliğindedir.

## Ekranlar

| # | Ekran | Omurga | Kullanılmaz |
| --- | --- | --- | --- |
| 1 | Karşılama | `Horizon` + vaat + "İlk soruyu sor" + üç özellik kartı + sistem bakışı | `ChapterCard` ayrıntısı |
| 2 | Netera sistemi | Yörünge rotası üzerinde üç gezegen, dört durum + seçili bölüm kartı | ufuk |
| 3 | Bölüm sayfası | Gezegen + giriş, üç `TaskCard`, seçili görevin adımları, altta quiz kartı | ufuk |
| 4 | Sohbet | Üç sütun: geçmiş · akış · kaynaklar, üstte görev paneli | gezegen, ufuk |
| 5 | Quiz | Tek sütun 720px, ilerleme, şıklar, açıklama + alıntı, kutlama | gezegen (sonuçta çıkar) |
| 6 | Bölüm tamamlandı | `ChapterComplete`, ortalanmış, "Geç" ile | başka her şey |
| 7 | Keşif günlüğü | Sayı şeridi + üç bölüm kartı + rozetler + son hareketler | ufuk |
| 8 | Nasıl çalışır | `StepFlow` + ölçüm kartları + lisans ve KVKK notu | **hikâye dili** |
| 9 | Giriş | `LoginPanel` + kısıtın nazik anlatımı + üç gezegenin durumu | ufuk |

## Telefon (390px)

Sohbet, bölüm ve quiz ekranlarının telefon hâlleri çizilidir. Ortak kurallar: tek sütun, 16px kenar, üst menü `compact`, gezinme altta, alt çubuğun yüksekliği kadar (96px) alt boşluk. Sohbette geçmiş listesi ve kaynak paneli menü butonunun arkasına geçer; quizde şıklar tam genişlik olur, soru 20px'e iner.

## Durumlar nerede

| Ne | Nerede |
| --- | --- |
| Sohbetin beş hâli (akış, bulunamadı, hata, limit, boş) | "Durumlar" grubundaki pano |
| Alıştırmanın altı hâli | `Exercise` panosu |
| Quizin üç çıkışı | `QuizResult` panosu |
| Gezegenin dört durumu ve beş paleti | `Planet` panosu |
| Bölümün dört durumu | `ChapterCard` panosu |
| Görevin üç durumu | `TaskCard` panosu |
| Açık tema | "Nasıl çalışır · açık tema" panosu |

## Yineleyen düzenler

- **Üç sütun (sohbet)**: `260px · minmax(0,1fr) · 340px`, arası 28px.
- **Sayı şeridi**: `repeat(4, minmax(0,1fr))`, 12px aralık. Üç tondan en fazla ikisi aynı şeritte.
- **Görev ızgarası**: `repeat(3, minmax(0,1fr))`, 12px.
- **Akış adımları**: `repeat(6, minmax(0,1fr))`, mono numara + 14px ad + 12px not; son kart yeşil kenarlıkla biter.
- **İllüstrasyon üstünde etiket**: her zaman `uzay-900` zeminli kapsülde (`radius-8`, 6/10px). Ufkun üstüne çıplak metin yalnızca sol üst köşede yazılır.
