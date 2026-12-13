# Tasarım sistemi

Bu klasör, Claude Design'da hazırlanan OrbitNet tasarım sisteminin dışa aktarımıdır.
Kaynak: https://claude.ai/artifact/RxGaKC8jGx14TnyZXNRdkW (aktarım tarihi: 2026-12-14)

- `README.md`: ilkeler, renk, tipografi, erişilebilirlik
- `ekran-desenleri.md`: ekranların iskeleti ve durumların nerede olduğu
- `tokens.json`: renk (gece + aydınlık), tipografi, boşluk, köşe token'ları
- `components/<Ad>/README.md` + `preview.html`: bileşen kuralları ve örnek kullanım
- `components/bundle.js`, `bundle.css`, `index.d.ts`: tasarımdaki bileşenlerin referans implementasyonu
  (React.createElement ile yazılmış; web/ altında TypeScript bileşenlerine taşınır, doğrudan import edilmez)

Tasarım değişirse bu klasör yeniden dışa aktarılır; elle düzenlenmez.
