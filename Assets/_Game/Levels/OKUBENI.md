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

## Avlu, surlar ve kule

`avlu.txt`, `surlar.txt` ve `kule.txt` gelene kadar oyun `avlu_taslak.txt`, `surlar_taslak.txt` ve `kule_taslak.txt` dosyalarını kullanır. En kolayı taslağı kopyalayıp `avlu.txt` adıyla kaydetmek ve onu değiştirmek. Yeni dosyayı ekledikten sonra Unity'de bir kez **Oyun > Avlu, surlar ve kule sahnelerini kur** seçin. Sonraki değişikliklerde gerekmez.

Haritada yalnız `#` `.` `,` `J` `E` `c` yeter, gerisi aşağıdaki satırlarla eklenir. Yer: `sütun,satır`, 0'dan sayılır, satırlar yukarıdan aşağı. Eşya yerleri küsuratlı olabilir (`12,6.5`). Haritalar en çok 60 x 30 kare olsun.

| Satır | Anlamı |
|---|---|
| `//gok bulut` / `//gok acik` | Üstü açık yer. `bulut`: ay açılıp kapanır. `acik`: ay hep açık |
| `//kapali 2,5 8,11` | Sol üst ve sağ alt köşe. Ay ışığı düşmez, gölgesine dalınır |
| `//siper 46,10 48,11` | Saklanma yeri: ay açıkken de görünmez, kayıt noktasıdır |
| `//yasak 25,6 41,21 yazı` | Girince yakalanılır, yazı ekrana gelir |
| `//zemin sur_zemin` | Bütün zemini döşer. Sonuna iki köşe yazılırsa yalnız orayı |
| `//esya kuyu 12,11 11,11 12,11` | Çizim ve yeri. Sonraki kareler geçilmez olur, arkası görünmez |
| `//yerde hali_buyuk_mavi 9,8` | Yere serilen çizim, üstünden yürünür |
| `//sira sur_duz 4,5.4 44` | Çizimi yan yana 44. sütuna kadar dizer |
| `//canli sancak 44,5.2` | `sancak_0`, `sancak_1`... karelerini oynatır |
| `//ates 31,12` / `//isik 5,5` | Kamp ateşi / yalnız ışık. 5,2 kareyi aydınlatır, bulutta da yanar |
| `//asker Nobet 40,6 sol` | Durup etrafı tarayan asker. Yön: `sag` `sol` `yukari` `asagi`. Yan yana 3-4 tanesi topluluk olur |
| `//asker Gezen 6,9 6,14 11,14` | Noktalar arasında devriye gezen asker |
| `//sus Otur 29,12 sag`, `//sus Dur ...`, `//sus Gezen 27,10 27,19` | Süs askerler, oyuncuyla ilgilenmez |
| `//hatira kursu 3,20 Kürsü \| Yazı` | Harput hatırası. Çizimi `Resources/Hikaye/hatira_kursu`. Sayı değişirse `Game.HatiraSayisi` da değişsin |
| `//nokta ad 32,13` | Avlu: `kamp` ve `merdiven` (kameranın gösterdiği yerler). Surlar: `kule` (alarmda çıkılan yer) |
| `//nesne kapi 54,4` | Surlar: kule kapısı. Ayrıca `//nesne anahtar`, kulede `//nesne sandik` ve `//nesne anahtar` |

Eşya adları `Art/Ustten` içindeki `Avlu`, `Surlar`, `KaleIci` ve `Merdiven` klasörlerindeki dosya adlarıdır. Yeni çizim ekleyince menüyü yine bir kez çalıştırın. Şu adlar gelince kendiliğinden kullanılır: `kamp_atesi_0` `kamp_atesi_1`, `asker_otur0` `asker_otur1`, `general_0` `general_1` `general_2`, `sandik_acik`, `kacis_haritasi`.

**Yakalanınca:** hikâye sahnelerinde kayıt noktası yoktur, sahnenin başına (`J`) dönülür. Zindanda hücrenin önünden (`//nokta hucreonu`) başlanır. Süre biterse bütün oyun en baştan başlar.

## Kaçış sahnesi

Sahnenin adı `Kacis` olsun, `Assets/_Game/Scenes` içine kaydedin ve **Oyun > Sahne sırasını düzelt** seçin. Alarmdan sonra kendiliğinden açılır. Sahneye `Ustten.Game` bileşeni koyun (harita gerekmez): süre ve yakalanma sayısı ona gelir. Koşu bitince `Ustten.Game.I.Win()` bitiş ekranını açar. Sesler: `Ustten.Ses.Cal("zipla")`.
