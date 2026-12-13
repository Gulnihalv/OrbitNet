# TaskCard

Bir görevin kartı. Her bölüm üç görevden oluşur; kart görev numarasını, hedefini ve durumunu taşır.

Üç durum: `baslamadi`, `devam`, `tamamlandi`. Durum hem piksel yazılı metinle hem renkle, tamamlanmışsa ayrıca tik ikonuyla gösterilir. Seçili kart (`selected`) turuncu kenarlık alır — seçim ile durum ayrı şeylerdir, karıştırma.

Kart gerçek bir `button`'dır ve `aria-pressed` taşır; üç kart yan yana bir ızgarada durur ve seçileni altındaki adım panelini değiştirir.

Görev, **alıştırma çözülünce** tamamlanır. Oku ve Sor adımları isteğe bağlıdır; kart bunları ayrıca işaretlemez.
