# Harita dosyaları

`zindan.txt`, `kale_ici.txt` ve `surlar.txt` haritaların kendisidir. Not Defteri'yle değiştirip oyunu başlatınca yeni hali gelir. Her harf bir kare.

| Harf | Anlamı |
|---|---|
| `#` | Duvar |
| `.` `,` `~` `;` | Taş, saman, su, çömlek |
| `*` | Söndürülemeyen ay ışığı düşen zemin |
| `T` | Duvar meşalesi (altı açık bir duvara koyun) |
| `J` / `E` / `c` | Başlangıç / çıkış / kayıt noktası |
| `K` | İtilen kutu |
| `P` ve `g` | Ağırlık plakası ve açtığı parmaklık |
| `1` `2` `3` | Çarkların oynattığı parmaklıklar (1 ve 3 açık başlar) |
| `A` `B` `C` | Çarklar: A 1-2'yi, B 2-3'ü, C hepsini değiştirir. C kol başı ister. |
| `a` `i` `D` | Kol başı, demir anahtar, demir kapı |
| `0` `5` `6` `7` | Sembol plakaları: daire, çizgi, üçgen, çarpı |
| `q` `r` `v` `y` | 1. ipucu (karanlıkta), 2. (ışıkta), 3. (karanlıkta), 4. (ışıkta). Altı açık duvara konur. |
| `x` | Semboller çözülünce açılan parmaklık |
| `t` `m` | Harput hatıraları: süt testisi, taş mühür |
| `Z` `b` | Kervan çanı ve tokmağı |
| `R` | Bronz kapı |
| `Y` | Tüccar yükü (yolu ve görüşü keser) |
| `w` | Ay ışıklı pencere (altı açık duvara, önüne `*` koyun) |
| `o` `u` `z` `k` | Harput hatıraları: çıra tabağı, kürsü, buz parçası, kabartma |
| `M` | Mangal: sönmez, yolu keser. Gölge için önüne kutu itilir |
| `S` | Sütun: gölge düşürür. Zindancı Başı çarpınca feneri söner |
| `H` | Hiç açılmayan parmaklık. Altı gölgeyse yüzülerek geçilir |
| `X` | Boss kapısı: dövüş başlayınca iner, bitince kalkar. Altından yüzülmez |
| `s` `G` | İs kesesi, gümüş anahtar |

## Alttaki emir satırları

Yerler `sütun,satır` diye yazılır. İkisi de 0'dan sayılır, satırlar yukarıdan aşağı.

| Satır | Ne yapar |
|---|---|
| `bolge 1` | Bölge numarası (1-3) |
| `nobetci 33,37 13,37` | Bu noktalar arasında gezen nöbetçi. Tek noktada duruyorsa sona baktığı yön: `<` `>` `^` `v` |
| `fenerli 20,19 43,19` | Fenerli nöbetçi: önündeki gölgeyi siler |
| `uyuyan 57,18` | Belinde bronz anahtar olan uyuyan gardiyan |
| `boss 1 25,8 10,6 31,14` | Boss: türü, yeri, arenanın iki köşesi. 1 Zindancı Başı, 2 Muhafız Başı, 3 Cınavız |
| `gok 16,8 47,27` / `ay 5,8 7,18` | Açık gökyüzü (eşyalar gölge düşürür) / pencereden inen ay huzmesi |
| `bulut` | Bulutlar ayı sırayla kapatır |
| `su 41,9 45,12` | Su: is tutmaz |
| `zemin mavi 48,12 62,24` | Zemin görünüşü: `toprak`, `karisik`, `saman`, `mavi`, `burc` (sur taşı). Mavide duvarlar da iç mekân olur |
| `engel kuyu 27,16 2x2` | Yolu ve ışığı kesen eşya: çizim adı, sol üst köşe, boyu |
| `sus testi 62,20` / `hali hali_kucuk 57,23` | Yolu kesmeyen süs / yere serilen halı (ortası) |
| `sonkapi 76,8` | Üç anahtar isteyen son kapı |
| `yazi 7,38 1.6 metin` | Bu uzaklığa gelince bir kez çıkan ipucu |

Metinlerde renk: `*kırmızı titrek*`, `~mor dalga~`, `_altın_`, `^buz mavisi^`. Sinematik ve konuşmalar `Scripts/Ustten/Story.cs` dosyasının başındadır.

Yeni çizim ekleyince Unity'de **Oyun > Çizim listesini yenile** menüsünü çalıştırın.
