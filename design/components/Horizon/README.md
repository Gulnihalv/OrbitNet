# Horizon

Karşılama ve bölüm girişlerinin zemini: gezegenin kıvrımı, krem bulut fırçaları ve birkaç yıldız. Tamamı bu pakette SVG olarak çizilir — **hiçbir dış görsel kullanılmaz**, renkleri token'lardan alır, iki temada da çalışır.

Kurgu sabittir: sahne alttan hizalanır (`preserveAspectRatio="xMidYMax slice"`), gezegen kıvrımı alt kenarı doldurur, bulutlar ufkun üstünde sağa doğru incelir, yıldızlar seyrektir. Sol üst köşe **metin için boş bırakılmıştır**; başlık bloğu oraya oturur.

Gezegen yüzeyinde ince bir grain vardır (`feTurbulence`, doygunluk 0). Gradyan ve dış gölge yoktur.

Sahnede en fazla bir sıcak vurgu bulunur (bulutların biri `kum-sarisi`); turuncu hiç yoktur, çünkü o renk sayfadaki tek eylem içindir.

Tüketici neyi sağlar: konumlandırılmış bir kap ve yükseklik. Aynı sayfada iki ufuk kullanılmaz. `idSuffix` ile aynı sayfada ikinci bir örnek çiziliyorsa filtre kimlikleri ayrışır.
