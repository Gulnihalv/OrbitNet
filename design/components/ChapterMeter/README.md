# ChapterMeter

İlerleme çubuğu. Ölçü **tamamlanan bölüm / toplam bölüm**'dür — MVP'de üç bölüm vardır, yani en çok "3 / 3". Soru sayısı, seviye ya da puan değildir.

Dolu dilim `yaprak-yesil`, boş dilim `cizgi-500`. Quiz içinde kullanıldığında o anki soru `sinyal-turuncu` ile işaretlenir (`current`), böylece "bitti / şu an / sırada" üç durumu hem renk hem konumla ayrılır.

Sayı her zaman yazılıdır ve çubuk `role="img"` ile "3 bölümden 1 tamam" biçiminde okunur; ilerlemeyi yalnızca renkten okumak gerekmez.

Sayfa durumu zaten yazıyorsa `bare` ile yalnızca çubuk çizilir — quizde başlık satırı soruyu saydığı için ölçerin kendi sayacı tekrara düşer.
