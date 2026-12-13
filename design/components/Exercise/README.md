# Exercise

Görevi tamamlayan alıştırma: dokümandaki örnek kodda **tek bir boşluk**. Boşluk gerçek bir `input`'tur, gizli bir `label` taşır ve kod bloğunun içinde akar.

Altı durum, sırayla:

| Durum | Ne görünür | Puan |
| --- | --- | --- |
| `bos` | boş alan, "Kontrol et" ve "İpucu al" | — |
| `yanlis` | turuncu kenarlıklı alan, çarpı ikonu ve metin, "Bir daha dene" + "İpucu al" | — |
| `ipucu1` | birinci ipucu kutusu açık, "İkinci ipucu" | — |
| `ipucu2` | iki ipucu da açık, "Çözümü göster" | — |
| `cozum` | çözüm alana yazılı ve salt okunur: "Çözümü gördün, görev tamamlandı · +0" | +0 |
| `dogru` | yeşil kenarlıklı alan, tik ve kısa kutlama | +15, ipucu alındıysa +10 |

Doğru ve yanlış **yalnızca renkle ayrılmaz**: her ikisinde de ikon ve metin vardır, alan ayrıca `aria-invalid` taşır. Doğru ve çözüm satırları `role="status"` ile duyurulur.

İpucu almak cezalandırılmaz, yalnızca puanı düşürür; çözümü görmek görevi yine tamamlar. Akışın hiçbir yerinde kullanıcı kilitlenmez.

Tüketici neyi sağlar: `before` / `after` kod parçaları, `solution`, `hint1`, `hint2`, `state` ve eylem geri çağrıları. Bileşen doğruluğu kendi bilmez.
