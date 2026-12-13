# LinqMessage

Linq'in cevabı: solda 44px avatar, sağda üç parça — anlatı satırı, cevap kartı, eylem satırı.

Köşe yazımı anlamlıdır: kartın **sol üst köşesi 4px**, diğerleri 16px. Balon avatardan çıkıyor gibi durur. Kullanıcının balonunda ayna hâli kullanılır (sağ alt köşe 4px).

Anlatı satırı (`linq-sesi`) italik serif ve `kum-sarisi`dir; burada Linq konuşur, cevap vermez. Cevabın kendisi her zaman nötr arayüz metnidir — maskot sesi gövdeye karışmaz.

`streaming` verilirse **son paragrafın sonunda**, satır içinde turuncu blok imleç yanar (karta `data-streaming` düşer, imleci CSS çizer); cevap bitince kaldır. Kendi yerine koymak istersen `ob-imlec` sınıflı bir `span` kullan.

Tüketici neyi sağlar: gövdeyi `children` olarak kendin yazarsın — paragraflar, `ob-kod`/`ob-pre` sınıflı kod, satır sonlarındaki `CiteChip`'ler. `actions` dizisi `{label, onClick}` alır ve sessiz butona dönüşür.
