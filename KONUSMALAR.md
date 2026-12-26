# Konuşmalar

Avludan bitişe kadar bütün metinler. Her satır ekranda tek satıra sığar. Zindandaki konuşmalar `Hikaye.cs` içinde hazır.

**Biçim:** Ara sahnede `Konus("Joscelin", "...")`, oynarken `Game.I.Say("...")`. Parantezli sözler içinden geçirdikleridir.

## Avlu

| Ne zaman | Kim | Söz |
|---|---|---|
| Avluya girince | Joscelin | Bütün ordu burada... Yukarıdan gitmeliyim. |
| Hedef yazısı | | Sol üstteki merdivenden surlara çık |
| Kampa fazla yaklaşınca | Oyun | Kampın ortasında yakalandın! Merdiven sol üstte. |

## Surlar

| Ne zaman | Kim | Söz |
|---|---|---|
| Kule kapısında E, anahtar yokken | Joscelin | Kilitli. Anahtar generalin odasında olmalı. |
| Hedef yazısı | | Surların solundan generalin odasına git |
| İlk bulut gelince | Joscelin | (Ay bulutun ardına girince göremiyorlar.) |
| Hemen ardından | Oyun | Rüzgâr yükselince bulut geliyor, çan sesinde ay açılıyor. |
| İlk saklanma yerinde | Oyun | Burada görünmezsin. Sonraki bulutu bekle. |
| Generalin odasına girince | Joscelin | (Oda boş. General askerlerinin yanında olmalı.) |
| Anahtarı alınca | Oyun | Kule anahtarı! Aynı yoldan kuleye dön. |

## Kule

| Ne zaman | Kim | Söz |
|---|---|---|
| Kapı açılınca | Oyun | Kule açıldı. Tepeye çık. |
| Sandıkta E, anahtar yokken | Joscelin | Bu da kilitli. Anahtarı buralarda olmalı. |
| Harita açılınca | Joscelin | Surların sonu... Altından nehir geçiyor! |
| Sandık açıldıktan hemen sonra | General | Tutsak kulede! Yakalayın onu! |

`general_bagir` sesi yalnız "Yakalayın onu!" kısmını söyler. Yazı ekrana gelince çalsın.

## Alarm ve kaçış

| Ne zaman | Kim | Söz |
|---|---|---|
| Askerler solda dizilince | General | Yolun sonu Kont. Teslim ol! |
| Cevap | Joscelin | Tek yol sağ taraf. |
| Koşu başlarken | Oyun | Space: kutuların üstünden atla! |
| İlk çarpmada | Oyun | Sendeledin, yaklaşıyorlar! |
| Yakalanınca | Oyun | Yakalandın! Koşu baştan başlıyor. |
| Surun kenarında | Joscelin | Ya nehir, ya zindan! |

## Bitiş ekranı

**Başlık:** Harput Kalesi'nden kaçtın!

> Joscelin karanlık suya atladı, Harput arkasında kaldı.
> Rivayete göre Fırat'ı şişirilmiş tulumlara tutunarak geçti.
> Belek Gazi ise hızla geri dönüp kaleyi yeniden aldı.

**Küçük not:** Bu oyun gerçek olaylardan esinlenen bir kurgudur. Kaçış 1123'te yaşandı.

**En altta:** Süre, yakalanma sayısı ve "Tekrar oyna: R"

## Süre bitince

**Başlık:** Belek Gazi kaleye döndü

> Atlılar kapıya vardı, kaçış yolu kapandı.
