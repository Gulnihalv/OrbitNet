# QuizResult

Quizin üç çıkışı. Geçme eşiği **3 / 5**'tir ve bu eşik her üç halde de ekranda yazar.

- `gecti`: gezegen "tamamlandı" durumunda görünür, doğru sayısı ve kazanılan puan yazar, birincil eylem bölüme döner.
- `kaldi`: gezegen "açık" kalır, doğru sayısı yazar, birincil eylem **"Yeni quiz dene"**. Ceza, bekleme ya da kilit yoktur.
- `kesildi`: oturum kapandığında. Gezegen gösterilmez, puan yazılmaz; tek yol yeni bir quiz başlatmaktır ve bunun nedeni bir cümleyle söylenir.

Her halde **"Geç"** vardır. `role="status"` ile duyurulur.
