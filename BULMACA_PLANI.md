# Bulmaca ve bölüm planı

[OYUN_TASARIMI.md](OYUN_TASARIMI.md) dosyasının devamıdır. Oyun artık **üstten, hafif çapraz bakışlı** (Enter the Gungeon gibi) bir gizlilik ve bulmaca oyunu. Zıplama ve atılma yok, dövüş yok; ışık, gölge, ses ve üç ana anahtar aynı kalıyor. Ayrıntılar öneridir, ekip onayı bekliyor.

## 1. Kısaca

- **3 büyük bölge var, ayrı ayrı bir sürü oda yok.** Her bölge kesintisiz tek bir mekân. Kapı ve yükleme ekranı yalnız bölgeler arasında.
- Her bölgede **1 ana bulmaca, 1-2 küçük bulmaca, nöbetçili bir geçiş** ve sağda solda **2 gizli köşe** var.
- **Dört zemin** her bölgede kullanılır.
- **İki tür ışık** var: söndürülebilen meşale ve söndürülemeyen dış ışık.
- Harput yalnız arka planda değil, bulmacaların içinde.

| | 1. Zindan | 2. Kale içi | 3. Surlar |
|---|---|---|---|
| **Mekân** | Eski su sarnıcı | Avlu, depo, gardiyan odası | Burçlar ve son kapı |
| **Yön** | Hücreden salona, oradan sağa ve sola | Ortadan sağa sola, iki kez geçilir | Soldan sağa |
| **Ana bulmaca** | Üç çark ve üç parmaklık | Ay ışığı ve çan | Beş meşale |
| **Anahtar** | Demir | Bronz | Gümüş |
| **Söndürülemeyen ışık** | Sarnıcın ağzından inen ay ışığı | Pencereler | Açık gökyüzü, bulutla gidip gelir |
| **Harput** | Sarnıç-zindan, Süt Kalesi | Kürsübaşı, Çayda Çıra | Buzluk, Harput Kabartması |

**Anahtar zinciri:** kol başı → **demir anahtar** → çan tokmağı → **bronz anahtar** → **gümüş anahtar** → üç kilitli son kapı

Kol başı ve çan tokmağı kapı açmaz, eksik bir düzeneği tamamlar. Oyuncu önce eksik düzeneği görür, parçayı sonra bulur.

**Durum:** 1. bölgenin oynanışı `ZindanUstten` sahnesinde oynanabilir. 2. ve 3. bölge henüz yapılmadı. Haritayı değiştirmek için [harita rehberi](Assets/_Game/Levels/OKUBENI.md), çizim koymak için [çizim rehberi](Assets/_Game/Art/Resources/Ustten/OKUBENI.md).

## Ana mekanik: gölgeye dalma

✅ Ekip kararı. Tek cümlesi: **"Işıkta insansın, karanlıkta gölge."** `GolgeDeneme` sahnesinde oynanabilir, asıl zindana henüz eklenmedi.

| | Dışarıda | Gölgenin içinde |
|---|---|---|
| **Işıklı yer** | Yürür, nöbetçi görür | **Giremez**, ışık duvar gibidir |
| **Parmaklık** | Geçemez | **Altından yüzer** |
| **Hız ve ses** | Normal, ayak sesi çıkar | Yaklaşık iki kat hızlı, sessiz |
| **Nöbetçi** | Görür | Göremez, yakalayamaz |
| **Anahtar, kol, meşale, kutu** | Kullanır | Kullanamaz |

- **Q** ile dalınır ve çıkılır. Gölgeler yerde mor göl gibi, sınırları parlak çizgiyle görünür.
- **En çok 2 saniye** kalınır. Karakterin üstündeki nefes çubuğu biter, oyuncu ses çıkararak dışarı atılır. Dışarıda 1,4 saniyede dolar.
- **İs kesesi:** Fare veya F ile atılır, ışıklı yere 6 saniyelik gölge boyar. Üç hakkı var, gerçek gölgede yüzerken dolar. Meşaleye atılırsa söndürür.
- **Ay ışığı isi siler**, orası boyanamaz.

### Bulmacalarda kullanımı

💡 Aşağıdakiler öneri. İlk üçü deneme sahnesinde hazır.

| Bölge | Bulmaca | Oyuncu ne düşünür |
|---|---|---|
| **Zindan** | **Kutunun gölgesi:** Kutu meşalenin önüne itilir, gölgesi parmaklığa uzanır, oyuncu altından yüzer. | "Kutu nerede durursa gölgesi oraya düşer?" |
| **Zindan** | **Gölgeden gölgeye:** Sütun gölgeleri arasında ışıklı boşluk var, nöbetçi geçiyor. Nefes 2 saniye. | "Ne zaman dalayım, ne zaman koşayım?" |
| **Zindan** | **Kendi yolunu boya:** Gölge düşmeyen parmaklığa is atılır. Ortadaki ay ışığı boyanamaz, yürünür. | "Üç isi nereye harcayayım?" |
| **Kale içi** | **Ay ışığı deposu:** Işık çizgisi gölgeyi ikiye böler. Ayna çevrilince hem taşa ulaşır hem gölge yolunu açar. | "Işığı nereye çevirirsem yol karanlık kalır?" |
| **Kale içi** | **Uyuyan gardiyan:** Çevresi mumla aydınlık. Çömleğin üstüne is boyanırsa sessizce yüzülür, balya ise güvenli ikinci yol. | "Yüzeyim mi, saman mı sereyim?" |
| **Surlar** | **Bulut:** Ay açıkken gölge yalnız siperlerin arkasında. Bulut gelince her yer gölge olur. | "Bulut bitmeden hangi sipere yetişirim?" |
| **Surlar** | **Beş meşale:** Doğru düzende sönük meşalelerin karanlığı birleşip gümüş anahtara giden gölge yolu olur. | "Hangileri sönük olursa yol birleşir?" |

### Dikkat

- **Karanlıktaki parmaklık artık kilit değildir.** Geçilmemesi gereken yerde parmaklık ışık altında olmalı ya da yerine **demir kapı** konmalı. Asıl zindanda üç çarkın, kol başının ve çıkışın parmaklıkları buna göre elden geçmeli, yoksa bulmacalar atlanır.
- Parmaklığın bir yanında kalan oyuncu geri dönebilmeli: her iki yanda gölge veya is dolduracak bir yer olsun.
- "Karanlıkta yarım saniye durunca gizlenme" kuralının yerini dalma alır, iki ayrı gölge kuralı olmasın.
- Gölge sınırı hep görünür kalmalı. Yeni pixel art zeminlerde mor renk ayrıca denenmeli.

## 2. Işıklar

| | Meşale | Dış ışık (ay) |
|---|---|---|
| **Renk** | Turuncu, titrer | Soluk mavi-beyaz, sabit |
| **E ile söner mi** | Evet | **Hayır**, E yazısı hiç çıkmaz |
| **Nasıl aşılır** | Söndürerek | Kutuyu siper ederek, nöbetçi arkasını dönünce geçerek, aynayla yönünü değiştirerek veya bulutu bekleyerek |

- İkisinde de nöbetçi seni görür. Fark, çözüm yolunda: **meşaleyi kapatırsın, ay ışığına uyum sağlarsın.**
- Dış ışığın geldiği yer her zaman görünür: pencere, delik veya mazgal.
- **Bulut (yalnız surlarda):** Ay 4 saniye açık, 5 saniye bulutlu. Bulut gelmeden önce gölgesi zeminde kayar, oyuncu hazırlanır.

## 3. Dört zemin

Kural hep aynı: **samanda sessiz ve yavaş, taşta normal, suda sesli ve yavaş, çömlekte çok sesli.**

| Zemin | 1. Zindan: öğren | 2. Kale içi: kullan | 3. Surlar: birleştir |
|---|---|---|---|
| **Taş** | Ana yol | Kutu itme yolu | Burç üstleri |
| **Saman** | Nöbetçinin arkasından sessiz geçiş | Balya dağıtıp çömleklerin üstünü örtme | Kovalamadan sonra saklanma yeri |
| **Su** | Sarnıcın dibi: kısa ama sesli yol | Avludaki yalak: nöbetçiyi yana çekme | Yağmur birikintisi: nöbetçi seni duyar |
| **Çömlek** | Bir kez basıp sesini öğrenme | Gardiyanın çevresindeki "alarm" | Bilerek basıp nöbetçiyi meşaleden uzaklaştırma |

**Yol seçimi kuralı:** Nöbetçinin yanında en az iki yol olsun. Biri kısa ve sesli, diğeri uzun ve sessiz.

**Kutu da zemine uyar:** Taşta 4, suda 8, çömlekte 10 kareden duyulur, samanda sessizdir.

## 4. Bakış, hareket ve gizlilik

| Konu | Nasıl |
|---|---|
| **Kamera** | Üstten, hafif çapraz: duvarların önden yüzü ve karakterlerin boyu görünür. Joscelin'i izler, baktığı yöne hafif kayar. |
| **Düzenek çalışınca** | Kamera kısa süre açılan yeri gösterir. |
| **Hareket** | WASD ile sekiz yön, Shift ile sessiz yürüme |
| **Kutu** | Üstüne yürüyünce itilir, E basılıyken geri çekilir |
| **Gölge** | Q ile içine dalınır, en çok 2 saniye (bkz. Ana mekanik). Asıl zindanda şimdilik eski kural var: karanlıkta yarım saniye durunca görünmez olunur |
| **Nöbetçi** | Devriye gezer. Görüş alanı yerde koni olarak görünür; duvar ve kutu bu koniyi keser. |

**Zorluk nerede:** Tuş becerisinde değil, "Hangi yoldan, ne zaman geçeyim?" sorusunda. Nöbetçili her yerde bekleyecek bir gölge ve ikinci bir yol olur.

**Kilit nedir:** Geçilmemesi gereken yere duvar, kapı veya **ışık altında** parmaklık konur. Karanlık parmaklığın altından yüzülür. Parmaklığın arkası görünür, oyuncu hedefi önceden bilir.

---

## 5. Bölge 1: Zindan (eski sarnıç)

**Harput bağı:** Kalede Belek Gazi'nin esirleri tuttuğu yer, zindan olarak kullanılan eski bir **su sarnıcı** olarak tanıtılıyor. Yaklaşık 60 basamakla iniliyor. Bu yüzden zindanımız nemli, dibinde su var, çıkış uzun bir merdiven.

```
                      çark C (kolu yok) ─ 1 ─ 2 ─ 3 ─ DEMİR ANAHTAR
                         |
 60 basamak              |              su basmış niş (taş mühür)
     |                YIKIK SALON ──────/
 SEMBOLLER ── kapı ── çark A   ay ışığı   çark B
 4 plaka              kutu   su / saman   plaka ── parmaklık ── kol başı
                         |
 HÜCRE ── kutu ── koridor (iki yol: ışıklı taş, karanlık saman)
                         \
                          gizli girinti (süt testisi)
```

Eski prototipteki hücre, yıkık salon ve sembol salonu burada tek kesintisiz harita.

### Akış

1. **Hücre ve koridor (hazır):** Eğil, meşaleyi söndür, gölgede bekle. Koridordaki sandık artık itilir.
2. **Sarnıcın ağzı:** Tavandaki delikten salonun ortasına ay ışığı iniyor, sönmüyor. Geçmek için nöbetçinin arkasını dönmesini bekler veya kutuyu siper edersin. Kutunun kısa yolu sudan geçer ve seslidir, uzun yolu samandan geçer ve sessizdir. **Dış ışığın dersi burada.**
3. **Plaka:** Kutuyu plakaya bırakırsın, sağdaki parmaklık açık kalır. Arkasında **kol başı** var. Plakaya kendin basarsan inince kapanır, bu yüzden kutu gerekir.
4. **Üç çark:** Kol başını C çarkına takar, arka arkaya üç parmaklığı açar, **demir anahtarı** alırsın.
5. **Sembol plakaları (hazır):** Dört plakaya doğru sırayla bas. Sembolün altındaki çentik sayısı sırasıdır. İki ipucu ışıkta, ikisi karanlıkta okunur ve dördü zindanın farklı yerlerindedir. Bulunan ipucu ekranın köşesindeki deftere yazılır.
6. **Basamaklar:** Kısa ve sakin bir çıkış, uzaktan gelen nal sesleri.

### Ana bulmaca: üç çark

Demir anahtarın önünde arka arkaya üç parmaklık var, **üçü de açıkken** geçilir. Çark, bağlı olduğu parmaklıkları tersine çevirir: açık olan kapanır, kapalı olan açılır.

| | 1 | 2 | 3 |
|---|---|---|---|
| Başlangıç | açık | **kapalı** | açık |
| A çevrilince (1 ve 2 değişir) | kapalı | açık | açık |
| B çevrilince (2 ve 3 değişir) | kapalı | kapalı | kapalı |
| C çevrilince (hepsi değişir) | açık | açık | açık |

- **Çözüm:** Her çarkı birer kez çevirmek. Sıra fark etmez. C olmadan çözülmez.
- **Zekice yanı:** Tek parmaklık kapalı diye kolay sanılır, ama önce hepsinin kapanmasını göze almak gerekir.
- **İpucu:** Çarkların üstündeki üç çentikten sarı olanlar, bağlı oldukları parmaklıkları gösterir.
- **Dikkat:** Üç çarka da parmaklıklar hangi durumda olursa olsun ulaşılabilmeli.

### Sağda solda

- **Koridorun altındaki karanlık girinti:** Çatlak bir süt testisi ve beyaz harçlı duvar. *Süt Kalesi efsanesi.*
- **Sağ, su basmış niş:** Taş mühür. Suya girmek ses çıkarır, almak küçük bir risktir.
- **Arka plan:** Damlayan su, zincirler, duvara kazınmış gün çizgileri, eski su izleri.

---

## 6. Bölge 2: Kale içi (avlu)

**Harput bağı:** Tüccar kılığındaki dostlar avluya sızdı. Bir köşede insanların kürsünün etrafında toplandığı sıcak bir **kürsübaşı** odası var.

```
              gizli köşe: çıra tabağı (yüklerin arkası)
                              |
 DEPO <──────────────── AVLU ────────────────> GARDİYAN ODASI ──> surlar kapısı
 3 pencere           tokmaksız çan             çömlek, saman balyası
 aynalı araba        yalak, tüccar yükleri     uyuyan gardiyan
 ay taşı             nöbetçi geçitte           bronz anahtar
     |
 gizli köşe: kürsübaşı
```

### Akış

1. **Avluya giriş:** Oyuncu tokmaksız **kervan çanını** ve sağdaki geçidi tutan nöbetçiyi görür. Oradan geçilmez, sol taraf açıktır.
2. **Sola, depo:** Ay ışığı bulmacasını çözer, **çan tokmağını** alır.
3. **Avluya dönüş:** Tokmağı takar, çanı çalar, yüklerin arasına saklanır. Nöbetçi çana gider.
4. **Sağa, gardiyan odası:** Boşalan geçitten girer, sessizce **bronz anahtarı** alır.

Çan nöbetçiden 12 kare uzakta, 14 kareden duyulur olsun. Oyuncunun yaklaşık **10 saniyesi** olur. Çan tekrar çalınabilir.

### Ana bulmaca: ay ışığı

Duvardaki pencereden odaya düz bir ay ışığı girer. Işık aynaya çarpınca 90 derece döner, **ay taşına** ulaşınca tokmağın dolabı açılır.

- Işık söndürülemez, yalnız **yönü değiştirilir**.
- **Sabit ayna:** E ile çevrilir.
- **Aynalı araba:** Kutu gibi itilir ve çekilir, aynası dönmez.
- **Sıradan kutu:** Işığın yolunu kesiyor, kenara çekilmeli.

```
 pencere                 ay taşı
    |                       |
    |                       |  <- araba buraya itilince ışık yukarı döner
 sabit ayna ── kutu ────── araba
```

- **Zekice yanı:** Işık çizgisi hep görünür, oyuncu sondan başa düşünür: "Taşa hangi sütundan ulaşılır, araba nerede durmalı?"
- Işığın geçtiği yer aydınlanır, orada nöbetçi seni görür.

### Ses bulmacası: uyuyan gardiyan

Gardiyan saman yatağında uyur, çevresini kırık çömlekler sarmıştır. Çömleğe basmak onu uyandırır.

- Yan depodan bir **saman balyası** itersin. Balya çömleklerin önüne gelince E ile dağıtılır, önündeki 3 kareyi samanla kaplar.
- Samanın üstünden sessizce geçip **bronz anahtarı** alırsın.
- Yanında bir de **taş sandık** var. Onu çömleklere itersen ses çıkar, gardiyan uyanır.
- **Yanlış seçim oyunu kilitlemez:** Gardiyan bakınır, yeniden uyur. İki balya var.

### Sağda solda

- **Sol, deponun arkası, kürsübaşı:** Ortada kürsü, çevresinde minderler, fonda kısık bir ezgi. Burada nöbetçi yok, dinlenme yeri.
- **Üst, tüccar yüklerinin arkası:** İçinde mum yanan bir **çıra tabağı**. *Çayda Çıra efsanesi: Düğün gecesi ay tutulunca tabaklara mum dikilmiş.* Bizim ışık fikrimize çok uyuyor.
- **Arka plan:** Deve yükleri, kumaşlar, çömlekler, bakır kaplar, kedi.

---

## 7. Bölge 3: Surlar

**Harput bağı:** Aşağıda karanlık Harput ovası, uzakta Belek Gazi'nin atlılarının meşaleleri görünür. Gökyüzü yavaşça ağarır.

```
 gizli köşe: buz                         gizli köşe: kabartma parçası
 (sol, kayalık)                          (sağ burcun altı)
      |                                        |
 GİRİŞ ─ siper ~ siper ~ siper ─ iki ayna ─ BEŞ MEŞALE ─ nöbetçi ─ SON KAPI
         bulutlu geçiş        kabartma    gümüş anahtar          üç kilit
```

### Akış

1. **Bulutlu geçiş:** Ay açıkken siperin arkasında bekle, bulut gelince sonraki sipere koş.
2. **İki ayna:** Işığı kesen kutuyu çek, iki aynayı çevir. Ay ışığı kabartmaya düşer, meşale bulmacasının ilk ipucu görünür. Ayna çözülürken bulut ışığı kesmez.
3. **Beş meşale:** Doğru düzen, **gümüş anahtar**.
4. **Son kapı:** Üç anahtar üç kilide takılır. Son sürgüde boru çalar, nöbetçi uyanır, kısa bir koşuyla oyun biter. Burada yeni bulmaca yok.

### Ana bulmaca: beş meşale

Meşaleler **üstü kapalı bir geçitte**, ay ışığı buraya girmez. Hepsi yanık başlar. Doğru düzen 1 saniye korununca bölme açılır.

| Meşale | 1 | 2 | 3 | 4 | 5 |
|---|---|---|---|---|---|
| Ay ışığındaki kabartma | yanık | sönük | sönük | | |
| Karanlıkta parlayan harç yazısı | | | sönük | yanık | yanık |
| **Doğru düzen** | **yanık** | **sönük** | **sönük** | **yanık** | **yanık** |

1. Harç yazısını okumak için **yanması gereken 4 ve 5'i önce söndürmek**, sonra yeniden yakmak gerekir.
2. Nöbetçi **2. meşale** sönünce gelip yakar. Bu yüzden 2 **en son** söndürülür. Bunu oyuncuya nöbetçi öğretir.
3. Çömleğe basıp nöbetçiyi uzağa çekmek de geçerli bir çözümdür.

### Sağda solda

- **Sol, kayalık:** Yaz gecesinde erimeyen bir buz parçası. *Buzluk Mağarası'nda buz yazın oluşur.*
- **Sağ, burcun altı:** Üstünde tekerlekli kuşatma kulesi olan taş parçası. *Harput Kabartması.*
- **Arka plan:** Bayraklar, mazgallar, köy ışıkları, yaklaşan atlılar.

---

## 8. Harput hatıraları

Gizli köşelerdeki **6 hatıra** isteğe bağlıdır, oyunu bitirmek için gerekmez. Alınca tek cümlelik bilgi çıkar, süre o sırada durur.

| # | Hatıra | Ekranda çıkan yazı |
|---|---|---|
| 1 | Süt testisi | "Efsaneye göre su kıtken Harput Kalesi'nin harcına süt katılmış." |
| 2 | Taş mühür | "Harput Kalesi'nde Urartu döneminden taş mühür bulundu." |
| 3 | Kürsü | "Harput'ta kış geceleri kürsübaşında toplanılır, sohbet edilir, türkü söylenir." |
| 4 | Çıra tabağı | "Efsaneye göre düğün gecesi ay tutulmuş, tabaklara mumlar dikilmiş: Çayda Çıra." |
| 5 | Buz parçası | "Harput'taki Buzluk Mağarası'nda buz yazın oluşur, kışın erir." |
| 6 | Kabartma parçası | "2016'da Harput'ta, bir kuşatmayı anlatan yaklaşık 4 bin yıllık kabartma bulundu." |

**Bitiş ekranı, "Bugün Harput":** Eğri minare görüntüsü ve bulunan hatıralar yan yana. "6 hatıranın 4'ünü buldun" yazısı tekrar oynamaya çağırır.

### Tarih için dikkat

- Süt Kalesi ve Çayda Çıra **efsanedir**, yazılarda "efsaneye göre" kalmalı.
- Kürsübaşı ve Çayda Çıra'nın 1122'de var olduğunu doğrulamadım. Hatıralar kurgu içinde Harput kültürüne selamdır, bitişteki kurgu notu bunları da kapsasın.
- Mühür ve kabartma günümüzde bulundu. Yazıları Joscelin'in sözü gibi değil, **oyuncuya not** olarak gösterin.
- Eğri minare 1122'de yoktu, yalnız bitiş ekranında kalsın.
- Türbe ve ibadet yerleri oyun alanı olmasın.

**Kaynaklar:** [Harput Kalesi'nde açılan mekânlar](https://www.istiklal.com.tr/foto-galeri/harput-kalesinde-tarihi-mekanlar-ziyarete-acildi-927233h), [sarnıç haberi](https://www.ntv.com.tr/n-life/kultur-ve-sanat/kazi-calismalarinda-bulunan-2-bin-500-yillik-su-sarnici-turizme-kazandiriliyor,jVLy1auySUu3bpv8Ce1jTQ), [Süt Kalesi](https://kureansiklopedi.com/tr/detay/harput-kalesi-sut-kalesi-217dc), [Çayda Çıra](https://kureansiklopedi.com/tr/detay/cayda-cira-d2a05), [Buzluk Mağarası](https://kureansiklopedi.com/tr/detay/buzluk-magarasi-82cd4), [taş mühür](https://www.ntv.com.tr/sanat/2-bin-700-yillik-tas-muhur-bulundu,WDYm4w60lk-FqwDvdVIIIQ), [Harput Kabartması](https://www.haber7.com/elazig/2283746-tesadufen-bulunan-kabartma-4-bin-yillik-cikti)

## 9. Değişmeyen kurallar

- **Oyun kilitlenmez:** Kutular hem itilir hem çekilir, çarklar geri döner, parçalar kaybolmaz.
- **Yakalanınca** en yakın kayıt noktasına dönülür. Çözülen bulmaca çözülü, kutu yerinde kalır.
- **Neden-sonuç aynı ekranda görünür.** Görünmüyorsa kamera kısa süre oraya bakar.
- **Renk tek ipucu olmaz.** Anahtar ve kilitler üçgen, daire, yıldız şekliyle de eşleşir.
- **Takılana yardım:** 60 saniye ilerleme olmazsa kısa, 60 saniye sonra daha açık bir ipucu.

## 10. Yapım sırası

16:00'da ilk bağlantı, 19:00'da teslim. Her aşamanın sonunda oyun baştan sona oynanabilir olmalı.

| Aşama | Ne |
|---|---|
| **1. Şart** | Zindan: itilen kutu, plaka, kol başı, üç çark, söndürülemeyen ışık |
| **2. Şart** | Kale içi ve surların sade hali: gardiyandan bronz anahtar, beş meşale, üç kilitli kapı |
| **3. Güçlü ek** | Ay ışığı deposu, çan, saman balyası, bulut |
| **4. Harput** | 6 hatıra, bitiş ekranı, arka plan eşyaları |
| **5. Vakit kalırsa** | İki ayna, bekleyince çıkan ipuçları |

**16:00 hedefi:** 1. ve 2. aşama. **Harput 20 puan**, bu yüzden 4. aşama tamamen kesilmesin: en az süt testisi, çıra tabağı ve bitiş ekranı kalsın.

**Yetişmezse:** Çan tokmağı avluda bir yükün arkasına, kabartma ipucu meşale geçidinin girişine konur.

## 11. Ekibin vereceği kararlar

- [ ] **Süre:** İlk oynayışı hatıralar dahil 9-13 dakika tahmin ediyorum, ölçülmedi. Atlı süresi 8 yerine 14 dakika olsun mu?
- [ ] **Ek parçalar:** Kol başı ve çan tokmağı kabul mü?
- [ ] **Hatıralar:** 6 tane mi, yoksa bölge başına 1 tane mi?
