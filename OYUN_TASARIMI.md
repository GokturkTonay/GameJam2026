# Harput Kalesi'nden Kaçış

## 1. Temel

- **Tür:** Celeste gibi 2D platform oyunu
- **Motor:** Unity 6000.3.10f1
- **Platform:** Tarayıcı (Chrome), klavye ve fare
- **Süre:** Yaklaşık 5 dakikalık oyun, 3 bölüm
- **Ekip:** 3 kişi + Claude

**Senaryo:** Yıl 1122. Harput Kalesi'nin zindanında bir mahkûmsun. Gün doğmadan üç anahtarı bul, nöbetçilere yakalanma, kapıdan kaç.

| Bölüm | Amaç |
|---|---|
| 1. Zindan | Hücreden çık, 1. anahtarı bul |
| 2. Kale içi | Nöbetçilere görünmeden 2. anahtarı al |
| 3. Surlar | 3. anahtarı al, süre bitmeden kapıdan kaç |

- **Kazanma:** Üç anahtarla kapıdan çıkmak
- **Kaybetme:** Yakalanmak veya sürenin bitmesi

### Gerçek hikâye (hoca kullanmamızı istiyor)

1. **1122, esaret:** Artuklu beyi Belek Gazi, Urfa Kontu I. Joscelin'i yakalayıp Harput Kalesi'ne hapseder.
2. **1123, kral da esir:** Kurtarmaya gelen Kudüs Kralı II. Baudouin de yenilir ve aynı kaleye getirilir.
3. **Sızma:** Belek seferdeyken yaklaşık 50 kişi tüccar ve keşiş kılığında kaleye girer, esirleri kurtarır, kaleyi kısa süre ele geçirir.
4. **Kaçış:** Joscelin yardım getirmek için gece birkaç adamıyla kaleden gizlice çıkar. Rivayete göre Fırat'ı şişirilmiş tulumlara tutunarak geçer.
5. **Dönüş:** Belek hızla dönüp kaleyi geri alır. Joscelin kurtulmuştur, kral yeniden esirdir.

Kılavuza göre oyunun hikâyesi kurgudur, bu olaydan esinlenir. Oyunda yıl 1122'dir, gerçek kaçış ise 1123'tedir.

## 2. Kurallar

**Oyunda olması şart:**
- [ ] 3 bölüm
- [ ] 3 anahtar
- [ ] Nöbetçi
- [ ] Süre
- [ ] Başlangıç ekranı
- [ ] Bitiş ekranı
- [ ] En az 3 Harput ögesi (kale, eğri minare, Süt Kalesi efsanesi gibi)
- [ ] En az 1 özgün fikir
- [ ] Baştan sona bitirilebiliyor (bitmeyen oyun sıralamaya girmez)

**Teknik:**
- [ ] Chrome'da bağlantıyla açılıyor, kurulum ve üyelik istemiyor
- [ ] Oyun çalışırken yapay zekâya bağlanmıyor
- [ ] Unity web çıktısı ilk iki saatte denendi

**Yasak:** İbadet yeri ve türbelerde dövüş geçmez.

**Bize kalan:** Görünüm, karakter, çizim tarzı, anahtarların bulunma şekli, özgün fikir.

## 3. Saatler

| Saat | Ne var |
|---|---|
| 10:00-11:00 | Açılış, kurallar, fikir ve plan |
| 11:00-14:00 | İlk oynanabilir sürüm |
| 14:00-16:00 | Öğle yemeği ve oyunlar |
| **16:00** | İlk bağlantı gönderilir, sürpriz kural açıklanır |
| 16:00-19:00 | Geliştirme, görsel, ses, son hatalar |
| **19:00** | Teslim: çalışan bağlantı (itch.io veya GitHub Pages) + ZIP yedeği |
| 19:00 sonrası | Diğer takımlar dener, sunum, jüri, ödül |

## 4. Puanlama

| Ölçüt | Puan |
|---|---|
| Oynanış ve eğlence | 35 |
| Özgün fikir | 25 |
| Harput'un oyuna etkisi | 20 |
| Sürpriz kural | 10 |
| Sunum | 10 |

---

# Bizim dolduracaklarımız

✅ = ekip kararı, 💡 = Claude'un önerisi, onay bekliyor

## 5. Özgün fikir

💡 **Meşale söndürme:** Meşalenin içinden atılınca meşale söner. Atılma hakkı yenilenir (platform), çevre 3 saniye karanlık olur ve nöbetçiler oyuncuyu göremez (gizlilik). Sonra meşale yeniden yanar.

## 6. Mekanikler

- ✅ Dövüş yok. Gizlilik ve platform birleşik.
- ✅ 2D platform: koşma, zıplama, atılma, eğilme
- 💡 **Eğilme:** Alçak geçitlerden geçilir, sandık arkasında nöbetçinin görüşünden saklanılır. Eğilirken yavaş yürünür.
- ✅ **Gölgede saklanma (Bob the Robber gibi):** Karanlıktaki oyuncu görünmez, ışıktaki görünür
- ✅ **Yuvarlanma:** Oyuncu nöbetçiden yuvarlanarak kaçar, yuvarlanırken yakalanmaz
- 💡 Yerde atılma tuşu yuvarlanma, havada atılma yapar. Yuvarlanınca nöbetçinin içinden geçilir, sonra kısa bir bekleme olur.
- ✅ Anahtar bazen bir yerden, bazen nöbetçiden alınır
- ✅ Işık veya ezber bulmacası
- ✅ **Uyuyan gardiyan:** 2. anahtar uyuyakalan gardiyandan alınır.
- 💡 Yanına eğilerek yaklaşılır. Koşma, zıplama ve atılma ses çıkarır ve onu uyandırır. Anahtar E ile alınır, gardiyana zarar verilmez.
- 💡 **Işık bulmacası:** Meşaleler belli bir sırayla parlar. Oyuncu sırayı ezberler, meşalelerin içinden aynı sırayla atılır. Yanlışta sıra baştan gösterilir. Zindanda 3, surlarda 5 meşale.

### Kontroller 💡

| Hareket | Tuş |
|---|---|
| Yürüme | A/D veya sol/sağ ok |
| Zıplama | Space |
| Atılma (havada) / yuvarlanma (yerde) | J veya X, yön tuşlarıyla |
| Eğilme | S veya aşağı ok (basılı tut) |
| Anahtar alma | E |
| Duraklatma | Esc |

## 7. Karakter ve düşmanlar

- **Nöbetçi:** ✅ Yerinde bekler. Oyuncuyu görürse kovalar, gözden kaybederse yerine geri döner.
- **Oyuncu:** ✅ Urfa Kontu I. Joscelin. 💡 Yıpranmış soylu kıyafeti, zırhsız ve silahsız; karanlıkta seçilen açık renkli bir pelerin.
- **Yakalanınca:** 💡 Görülmek yakalanmak değildir, nöbetçi **dokunursa** yakalanılır. O zaman oda başına dönülür, süre akmaya devam eder. Süre biterse oyun kaybedilir. **Hocaya sorulacak:** Kılavuz yakalanmayı kaybetme sayıyor, bu kabul mü?

### Nöbetçi nasıl davranır 💡

| Durum | Ne yapar | Sonraki durum |
|---|---|---|
| Bekliyor | Yerinde durur, görüş alanı ekranda görünür | Oyuncuyu ışıkta görürse: Fark etti |
| Fark etti (?) | Yarım saniye bakar, kaçmak için fırsat verir | Hâlâ görüyorsa: Kovalıyor |
| Kovalıyor (!) | Oyuncudan biraz yavaş koşar, zıplamaz | Oyuncu gölgeye girer veya uzaklaşırsa: Arıyor |
| Arıyor | Son gördüğü yerde 2 saniye bakınır | Bulamazsa: Yerine dönüyor |
| Yerine dönüyor | İlk yerine yürür | Bekliyor |

Uyuyan gardiyan da uyanınca aynı şekilde davranır, yerine dönünce yeniden uyur.

## 8. Bölgeler ve anahtarlar

- ✅ 3 farklı bölge, en az 5 dakika oynanış
- ✅ Sıra sabit: **Zindan → Kale içi → Surlar**.
- ✅ Tarihe uygun olacak
- ✅ Harita sabit: odalar elle tasarlanır ve her oyunda aynı sırayla gelir
- 💡 Bölge başına 4 oda, toplam 12 oda. Her bölgenin son odası anahtar odası.
- 💡 Her oda tek ekran. Bir odanın çıkışı sonraki odanın girişine denk gelir.

| Bölge | Yeni öğrenilen | Anahtar nasıl alınır | Hedef süre |
|---|---|---|---|
| 1. Zindan | Zıplama, atılma, eğilme, meşale söndürme | **Yerden:** Zor bir çıkıntıda. Sonra 3 meşaleli bulmaca çıkış kapısını açar | 1,5 dk |
| 2. Kale içi | Yerinde duran nöbetçiler, gölgede ve sessiz ilerleme | **Gardiyandan:** Uyurken sessizce | 2 dk |
| 3. Surlar | Art arda atılma, az gölge | **Bulmacadan:** 5 meşalenin sırasını ezberleyerek | 2 dk |

**Akış:** 1. anahtar → bulmaca → zindandan çıkış → uyuyan gardiyandan 2. anahtar → surlar → bulmacayla 3. anahtar → son kapı

Her anahtar sonraki bölgenin kapısını açar. Son kapı üç anahtarı birden ister.

### Süre: atlılar gelmeden kaç

- ✅ Oyuncu belirli bir sürede kaleden kaçmak zorunda. Süre biterse oyun kaybedilir.
- 💡 Üç bölge için tek süre: **8 dakika**. Hedef oynanış 5,5 dakika, kalanı hata payı. Testte ayarlanır.
- 💡 Yakalanınca süre sıfırlanmaz, akmaya devam eder. Duraklatma ve yazı ekranlarında durur.
- ✅ Sayı gösteren sayaç yok. Süreyi **kaleye yaklaşan atlılar** gösterir: seferden dönen Belek Gazi ve atlıları.
- 💡 Ekranın üstünde ince bir yol çizgisi olur: solda atlılar, sağda kale. Atlılar süreyle birlikte kaleye ilerler. Zindanda dışarısı görünmediği için bu çizgi her bölgede durur.
- 💡 Surlarda atlılar arka planda da görünür, meşaleleriyle gittikçe büyür. Gökyüzü şafağa döner.
- 💡 Nal sesleri zamanla yükselir. Son 1 dakikada boru çalar ve müzik hızlanır.
- 💡 Atlılar kaleye varınca: "Belek Gazi kaleye döndü, kaçış yolu kapandı." Oyun baştan başlar.

### Bölgelerin tarihle bağı 💡

| Bölge | Tarihî dayanak | Oyunda |
|---|---|---|
| 1. Zindan | Joscelin 1122'de Harput'ta hapsedildi | Yerin altında hücreler ve taş basamaklar |
| 2. Kale içi | Yaklaşık 50 kişi tüccar kılığında kaleye girdi | Avluda tüccar yükleri ve sandıkları, gölge yapan saklanma yerleri |
| 3. Surlar | Joscelin kaleden kaçtı, kral geride kaldı | Gece surlardan kaçış, gökyüzünde yaklaşan şafak |

### Oyundaki yazılar 💡

- **Giriş:** "Yıl 1122. Artuklu beyi Belek Gazi, Urfa Kontu Joscelin'i esir aldı ve Harput Kalesi'ne kapattı. Belek seferde ama atlıları dönüş yolunda. Onlar varmadan, gün doğmadan üç anahtarı bul ve kaleden çık."
- **Kale içi:** "Tüccar kılığındaki dostların avluya sızdı. Sandıkların gölgesini kullan."
- **Bitiş:** "Joscelin kaleden kaçtı ve yardım aramaya gitti. Belek Gazi geri dönüp Harput'u yeniden aldı."
- **Bitişte küçük not:** "Bu oyun gerçek olaylardan esinlenen bir kurgudur. Kaçış 1123'te yaşandı."

**Anlatım:** Belek Gazi kötü karakter değil, güçlü ve saygın bir komutan olarak anlatılır.

## 9. Harput ögeleri

1. 💡 **Harput Kalesi:** Bütün mekân; zindan, kale içi, surlar
2. 💡 **Süt Kalesi efsanesi:** Su az, süt bol olduğu için harca süt katıldığı anlatılır. Beyaz harçlı duvarlar, zıplanabilen duvarları gösterir.
3. 💡 **Belek Gazi ve 1122 olayı:** Giriş yazısı ve oyunun hikâyesi
4. 💡 **Eğri minare:** Bitiş ekranında "Bugün Harput" görüntüsünde

**Dikkat:** Eğri minarenin camisi 1156-1157'de yapıldı, 1122'de yoktu. Tarihe uygun kalmak için bölümlerin arka planına koymuyoruz.

## 10. Görsel ve ses

- Pixel art, 2D


## 11. Görev dağılımı

| Kim | İş | Klasör (`Assets/_Game`) |
|---|---|---|
| Claude | Hareket, meşale, nöbetçi, anahtar, süre, oda geçişi kodu | `Scripts` |
| 1. kişi: ______ | Unity sahnesi, ekranlar, birleştirme, web çıktısı | `Scenes`, `UI` |
| 2. kişi: ______ | Pixel art ve animasyon | `Art` |
| 3. kişi: ______ | Oda tasarımı, sesler, test, sunum | `Prefabs`, `Audio` |

## 12. Sürpriz kural (16:00)

