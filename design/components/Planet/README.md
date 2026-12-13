# Planet

Her bölüm bir gezegendir. **Gezegenlerin adı yoktur** — yalnızca bölüm adıyla anılırlar; yanlarında çap, nüfus ya da kurgusal açıklama bulunmaz.

Görsel koddan üretilir: girdi bir **tohum** (tamsayı) ve beş renkli bir **palettir**. Aynı tohum her zaman aynı gezegeni verir, dosya saklanmaz. Üretim 40×40 piksel ızgarada çalışır; gürültü alanı kara/okyanus/tepe/kutup bölgelerine ayrılır, ışık sol üstten gelir ve sağ alt limb koyulaşır.

Beş palet: `verdant` (yeşil-mavi), `desert` (kum-kızıl), `ice` (buz-gri-mavi), `ember` (kor-turuncu), `ocean` (derin mavi). Renkler token'dır (`gezegen-<palet>-<rol>`), gezegenin içinde sabit renk yoktur.

Dört durum ve her birinin **iki işareti**:

| Durum | İşaret 1 | İşaret 2 |
| --- | --- | --- |
| `kilit` | gri tonlu ve soluk | kesikli `cizgi-200` halka |
| `acik` | tam renk | halka yok |
| `devam` | tam renk | kesikli `kum-sarisi` yörünge + yörüngede küçük Linq simgesi |
| `bitti` | tam renk | ince, tam `yaprak-yesil` halka |

Boy serbesttir (viewBox ölçeklenir, `crispEdges` ile ızgara keskin kalır); 72px altında yörüngedeki Linq simgesi okunmaz, o boyda `devam` yerine `acik` kullan.

Tüketici neyi sağlar: `palette`, `seed`, `state`, `size` ve gezegen tek başına bilgi taşıyorsa `alt`. Varsayılan olarak dekoratiftir (`aria-hidden`), çünkü durum her zaman yanındaki metinde de yazar.
