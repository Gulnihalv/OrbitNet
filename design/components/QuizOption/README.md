# QuizOption

Quiz şıkkı. Seçim yapılınca **bütün şıklar kilitlenir** (`disabled`) ve sonuç hemen görünür; geri alma yoktur.

Üç durum: `bos`, `dogru`, `yanlis`. Doğru şık yalnızca yeşile boyanmaz — kenarlık 1px'ten 2px'e kalınlaşır, zemin `dogru-zemin` olur ve başa tik ikonu gelir. Yanlış şıkta aynı mantık turuncu, `yanlis-zemin` ve çarpı ikonuyla kurulur. Doğru ve yanlış **yalnızca renkle ayrılmaz**.

Şıklar `role="radiogroup"` içine konur, her biri `aria-checked` taşır. Minimum yükseklik 56px, metin sola yaslı ve kırılabilir.

Seçimden sonra altında açıklama ve `SourceQuote` gelir: doğru cevabın gerekçesi her zaman dokümandan gösterilir.
