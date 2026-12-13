# ChapterCard

Bir bölümün kartı: gezegeni, numarası, adı, giriş cümlesi ve ilerlemesi.

Kartta **gezegen adı, çap ya da kurgusal açıklama yoktur.** Durum satırı her zaman "BÖLÜM n · DURUM" biçimindedir; ilerleme satırı mono yazıyla görev ve quiz durumunu verir — ör. `2/3 görev · quiz geçildi`.

Dört durum gezegenin dört durumuyla eşleşir ve kartta ikinci bir işaret alır: `devam` kartın kenarlığını turuncuya çevirir, `kilit` kartı soluklaştırır ve eylemi kapatır, `bitti` durum satırını yeşile alır. Renk tek başına durumu anlatmaz; durum metni her zaman yazılıdır.

Quiz **baştan açıktır**: kilitli bir bölümün dışında, görevler bitmeden de quize girilebilir. Bu yüzden karttaki birincil eylem "Devam et", ikincil eylem "Bölüm quizi"dir; ikisi de aynı anda kapalı değildir.

Tüketici neyi sağlar: `number`, `name`, `intro`, `progress` metni, `state`, gezegenin `palette` ve `seed` değeri, bir de `action`.
