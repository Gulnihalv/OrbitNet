# StarField

Sayfa zemininin yıldızları. Mutlak konumlu, `pointer-events: none`, `aria-hidden` bir SVG katmanıdır.

Yıldızlar yüzde ile yerleştirilir, böylece her ekran boyunda aynı dağılımda kalır. Yoğunluk düşüktür — sekiz ile on iki arası. Daha fazlası metnin arkasında gürültüye dönüşür.

Renk: çoğu `krem-100`, birkaçı `kum-sarisi`, opaklık 0.4–0.6. Yıldızlar parlamaz, animasyonlu değildir; sistemde hareket yoktur.

Tüketici neyi sağlar: konumlandırılmış bir ebeveyn (`position: relative`). İstersen `stars` dizisiyle kendi dağılımını ver: `[x%, y%, r, opaklık, 'krem'|'kum']`.
