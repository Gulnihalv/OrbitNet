# Button

Üç ağırlıkta tek buton: **birincil** ilerletir, **ikincil** alternatif yoldur, **sessiz** cevabın altındaki küçük eylemlerdir.

Bir ekranda yalnızca bir birincil buton bulunur — turuncu, sayfadaki tek yüksek doygunluklu yüzeydir ve gözün gideceği yeri söyler. İki turuncu buton yan yana gelirse ikisi de işe yaramaz.

| Tür | Ne zaman | Ölçü |
| --- | --- | --- |
| `birincil` | Devam et, Gönder, Sonraki soru | 48px yükseklik, `radius-12`, `sinyal-turuncu` üstünde `uzay-900` metin (5.0:1) |
| `ikincil` | Bölüm quizi, atla, geri dön | 48px, `cizgi-400` kenarlık |
| `sessiz` | Faydalı / Faydalı değil / Bu konuda quiz yap | 44px — dokunma hedefinin alt sınırı |

`cizgi-400` kenarlığı zemine 1.7:1'dir; **kenarlık tek başına odak göstergesi değildir**. Odakta `:focus-visible` ile turuncu halka (`shadow-hale-turuncu`) çıkar, onu kaldırma.

Tüketici neyi sağlar: `href` verirsen `<a>`, vermezsen `<button>` üretilir; ikon istemiyorsan `trailingIcon` gönderme. Etiket metni iki kelimeyi geçmesin, emir kipinde yazılır ("Devam et", "Sonraki soru").
