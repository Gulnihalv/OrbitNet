# Durumlar · Sohbetin beş hâli

Sohbet ekranının cevap dışındaki bütün hâlleri tek panoda:

| Hâl | Bileşen | Ne der |
| --- | --- | --- |
| Akış hâlinde | `LinqMessage` `streaming` | son cümlenin sonunda imleç yanar |
| Kaynakta bulunamadı | `Notice` `sinyal` | uydurmak yerine söyler |
| Hata | `Notice` `hata` | dil modeline ulaşılamadı, tekrar dene |
| Günlük limit | `Notice` `limit` | giriş yap, 30 soru hakkı kazan |
| Boş sohbet | `StarterQuestions` | 2-3 tıklanabilir başlangıç sorusu |

Dördünde de kullanıcı suçlanmaz ve bir sonraki adım yazılıdır.
