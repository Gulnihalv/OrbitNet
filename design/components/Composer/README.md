# Composer

Sohbetin yazma alanı. Kutu, gönder butonu ve altındaki tek satırlık kural metninden oluşur.

Kutunun kendisi `uzay-700` zeminli ve `cizgi-400` kenarlıklıdır; **odak kenarlığa değil kutunun tamamına gelir** — `:focus-within` ile kenarlık turuncuya döner ve `shadow-hale-turuncu` halkası çıkar. `cizgi-400` zemine 1.7:1 olduğu için odağı yalnızca kenarlıkla anlatmak yetmez.

Gönder butonu 48×48, `radius-12`, dolu turuncu: sayfadaki tek turuncu nesne odur. Metin alanı iki satırla başlar ve içerik uzadıkça büyür; kendi kendine kaydırma çubuğu göstermez.

Altındaki not (`mikro`, `krem-500`) sistemin sözünü tekrar eder: cevapların yalnızca resmi dokümana dayandığını yazar. Bu satır süs değil, beklenti ayarıdır — kaldırma.

Tüketici neyi sağlar: `onSubmit`, denetim ve gönderme. Bileşen metni kendisi tutmaz.
