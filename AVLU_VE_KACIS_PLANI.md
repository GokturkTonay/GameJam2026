# Avlu, surlar, kule ve kaçış planı

Zindandan sonraki bütün bölüm ve kimin ne yapacağı. **Teslim 19:00.**

✅ = Mustafa'nın anlattığı, 💡 = Claude'un önerisi, değiştirilebilir

| Kim | İşi | Bölümü |
|---|---|---|
| **1. Göktürk** | Avlu, surlar ve kulenin kodu, web çıktısı | [Görevler](#1-göktürk-kod) |
| **2. Mustafa** | Haritalar, çizimler, kaçış koşusu | [Görevler](#2-mustafa-harita-çizim-kaçış-koşusu) |
| **3. Hasan** | Sesler, müzik, konuşmalar, test, sunum | [Görevler](#3-hasan-ses-yazı-test-sunum) |

💡 Bu dağılım öneri, işleri kendi aranızda değişebilirsiniz.

---

## Olay örgüsü

1. ✅ **Avlu:** Zindandan çıkıp avluya **soldan** gireriz. Avlu tamamen açık. Sağ taraf ordu kampı: çok sayıda asker dolaşıyor, bir kısmı ateş başında oturuyor. **Sol üstte** surlara çıkan merdiven var.
2. ✅ **Surlar, kule kapısı:** Merdivenden çıkınca sağda kule girişi var ama **anahtar istiyor**. Mecburen sola gideriz.
3. ✅ **Surlar, sol taraf:** Baştan sona sur. Ay ışığı ve bulutlu hava var, çok asker var. Bulut geçerken karanlıktan yararlanıp askerlerin yanından geçeriz. Yolda 3-4 asker topluluğu, aralarında da sonraki bulutu beklediğimiz saklanma yerleri var.
4. ✅ **Generalin odası:** Yolun sonunda. Kule anahtarını buradan alıp aynı yoldan geri döneriz. 💡 General o sırada odada değil.
5. ✅ **Kule:** Anahtarla girip en tepeye çıkarız. Odada bir sandık ve bir anahtar var. Anahtarı alıp sandığı açar, haritalara bakıp kaçış yerini öğreniriz.
6. ✅ **Alarm:** Sandık açılınca general bağırır. Aşağı ineriz: bütün askerler kuleyi sarmış, **solda** durup bize bakıyor.
7. ✅ **Kaçış:** Arkamızı dönüp surlardan **sağa** koşarız. Sağdan kutular gelir, arkadan askerler kovalar. Dinozor oyunu gibi, çarpmadan kaçarız.
8. ✅ **Son:** Surlardan nehre atlayıp kaçarız.

### Üç anahtar kuralı 💡

Kılavuz 3 bölge ve 3 anahtar istiyor. Hikâye buna uyuyor:

| Bölge | Anahtar | Nereden |
|---|---|---|
| 1. Zindan | Avlu anahtarı | Bayıltılan bileyiciden (hazır) |
| 2. Avlu ve surlar | Kule anahtarı | Generalin odasından |
| 3. Kule | Sandık anahtarı | Kulenin tepesindeki odadan |

---

## Haritalar

### Avlu

```
 [MERDİVEN]                    
  surlara                  çadır      çadır
     |        saman              ATEŞ 1
     |                   devriye      çadır
 GİRİŞ ->   kuyu    araba            ATEŞ 2
            fıçılar      devriye     talim yapanlar
 (soldan)      <- güvenli yan ->|<- ORDU KAMPI ->
```

- Oyuncu kampı görür ama oraya gitmesi gerekmez. Yolu giriş ile merdiven arası.
- 💡 Kampa fazla yaklaşınca yakalanılsın. Zindandaki "yasak bölge" bunu zaten yapıyor.

### Surlar

```
GENERALİN    topluluk    topluluk    topluluk    MERDİVEN     KULE
 ODASI  ---- 4 ---- S ---- 3 ---- S ---- 2 ---- S ---- 1 ---- (avludan) ---- KİLİTLİ
 anahtar                                                                     KAPI
        <------------- önce sola: anahtarı almaya ------------|
        |------------- sonra sağa: anahtarla kuleye ------------------------->

 S = saklanma yeri (nöbetçi siperi, balista arkası, ok fıçıları)
```

💡 Yetişmezse 4. topluluk yapılmaz, 3 tane yeter.

### Kule ve kaçış

```
 KULE TEPESİ: sandık (haritalar), anahtar, pencere
      | alarmdan sonra aşağı
 ASKERLER | KULE KAPISI -> -> koşu -> kutu -> kutu -> ... -> NEHRE ATLAMA
  (solda)
```

---

## Bulut ve ay ışığı kuralı

✅ Ay açıkken askerler görür, bulut gelince karanlıkta yanlarından geçilir.

| 💡 Başlangıç değeri | Sayı | Neden |
|---|---|---|
| Ay açık | 8 saniye | Saklanma yerinde beklenir |
| Bulut | 7 saniye | Bir topluluğu geçmeye yeter |
| Uyarı | Bulut gelmeden ve gitmeden 1,5 saniye önce | Işık yavaşça değişir, rüzgâr sesi gelir |
| İki saklanma yeri arası | En çok 12 kare | Sessiz yürüyüş 7 saniyede yaklaşık 15 kare gider |
| Askerin görüşü | Ay açıkken 6 kare, bulutta 1,6 kare | Koddaki aydınlık ve karanlık görüşü |

- **Ateş ve meşale bulutta da yanar.** Geçiş yolu ateş ışığının (5,2 kare) dışında kalmalı.
- **Koşmak 4 kareden duyulur.** Topluluğun yanından Shift ile geçilir.
- Saklanma yerinde ay açıkken de görünmemeli. Zindandaki masa altına saklanma burada da kullanılabilir.
- Yakalanınca son saklanma yerine dönülür. Her saklanma yeri kayıt noktası olsun.

---

## 1. Göktürk: kod

**Dosyaların:** `Scripts/Ustten/`, `Avlu`, `Surlar` ve `Kule` sahneleri. Bu sahneleri başkası açıp kaydetmesin.

### Şart

- [x] **Sahne geçişi:** Zindan → Avlu → Surlar → Kule → Surlar (alarm) → Kaçış → Bitiş. Şu an `Exit` doğrudan oyunu bitiriyor, sonraki sahneyi açmalı.
- [x] **Taşınan bilgiler:** Süre, alınan anahtarlar ve yakalanma sayısı sahneler arasında kaybolmasın. `Game.Elapsed` şu an her sahnede sıfırdan başlıyor.
- [x] **Bulut:** Bütün haritayı aydınlatıp karartan ay. Şu an `*` kareleri hep aydınlık. `Level.IsLit`, `Level.BakeLight` ve `Ink` ayın kapalı olduğunu bilmeli.
- [x] **Asker topluluğu:** 3-5 asker bir arada durur, farklı yönlere bakar. Birinin görmesi yeter. `HikayeGardiyan` türlerinden başlayın.
- [x] **Kilitli kule kapısı:** Anahtarsız gelince "Kilitli. Anahtar generalin odasında olmalı." der. `IronDoor` örnek alınabilir.
- [x] **Kule odası:** Anahtar alınır, sandık açılır, harita ekrana gelir, alarm başlar.
- [x] **Alarm sahnesi:** Kuleden çıkınca askerler solda dizili, bize bakıyor. Kısa sahneden sonra `Kacis` sahnesi açılır.
- [ ] **Süre:** `timeLimit` 8 dakika. 💡 Bölüm uzadığı için 12-14 dakika yapın, oynayıp ölçün.
- [ ] **Web çıktısı:** Oyunun ilk sahnesi `ZindanHikaye` olsun, 18:30'da çıktı alınıp Chrome'da denensin.

### Yetişirse

- [x] Kampta dolaşan ve ateş başında oturan askerler (süs, oyuncuyla ilgilenmez)
- [x] Bulutun gölgesi zeminde kayarak gelsin

**Dikkat:** Karanlık her karede haritanın tamamı için hesaplanıyor. Haritaları **en çok 60 x 30 kare** tutun, yoksa tarayıcıda kasabilir. Bu yüzden tek büyük harita yerine ayrı sahneler öneriyorum.

---

## 2. Mustafa: harita, çizim, kaçış koşusu

**Dosyaların:** `Levels/avlu.txt`, `Levels/surlar.txt`, `Levels/kule.txt`, `Art/`, `Kacis` sahnesi ve kodu. Claude ile yapılacak.

### Haritalar (önce bunlar, Göktürk bekliyor)

- [ ] `avlu.txt`: soldan giriş, sol üstte merdiven, sağda kamp
- [ ] `surlar.txt`: sağda kule kapısı, solda 3-4 topluluk, aralarda saklanma yerleri, en solda generalin odası
- [ ] `kule.txt`: tek oda, sandık, anahtar, merdiven

### Çizimler

**Hazır, yeniden çizilmeyecek:**

| Yer | Klasör (`Art/Ustten`) | Ne var |
|---|---|---|
| Avlu | `Avlu` | Surlar, burç, toprak ve saman zemin, kuyu, araba, fıçı, at yeri, saman balyası |
| Surlar | `Surlar` | Korkuluklar, sur zemini, nöbetçi siperi, balista, kazan, ayaklı meşale, sancak, gece ufku |
| Oda ve kule | `KaleIci` | Halı, masa, dolap, sandık, pencere, silahlık |
| Merdiven | `Merdiven` | Düz ve sarmal, taş ve ahşap |

**Çizilecek:**

- [ ] Kamp ateşi (2-3 kare) ve çadır
- [ ] Ateş başında oturan asker
- [ ] General: diğer askerlerden hemen ayırt edilmeli
- [ ] Sandığın açık hali
- [ ] Ekranı kaplayan kaçış haritası: kule, surlar ve nehir işaretli
- [ ] Nehir ve suya atlama

### Kaçış koşusu

- [ ] ✅ Karakter kendiliğinden sağa koşar, kutular sağdan gelir, askerler arkadan kovalar.
- [ ] 💡 **Space** ile kutunun üstünden atlanır. Tek tuş, başka kontrol yok.
- [ ] 💡 Süre 30 saniye. Hız yavaş başlar, son 10 saniyede artar.
- [ ] 💡 İlk çarpmada sendeler ve askerler yaklaşır, ikincide yakalanır. Yakalanınca **yalnız koşu** baştan başlar.
- [ ] 💡 Kutular hep atlanabilir aralıkta gelsin, rastgelelik oyunu imkânsız yapmasın.
- [ ] ✅ Sonunda surun kenarı görünür, karakter nehre atlar, bitiş ekranı gelir.

---

## 3. Hasan: ses, yazı, test, sunum

**Dosyaların:** `Audio/Resources/Ses/` klasörü ve konuşma metinleri. Sahnelere dokunman gerekmiyor.

### Ses eklerken

- Dosya adları **aşağıdaki gibi** olsun. Kod sesi adıyla bulacak: `Resources.Load<AudioClip>("Ses/adim_tas")`. Sesleri kodda çalmak Göktürk'ün (koşuda Mustafa'nın) işi.
- Efektler `.wav`, müzik ve uzun ortam sesleri `.ogg`. Kısa efektlerin başında boşluk kalmasın, yoksa geç çalıyormuş gibi olur.
- Yalnız **kullanım izni açık** sesleri al (CC0 en rahatı). İnternetten aldığın her sesin adını ve bağlantısını `Audio/KAYNAKLAR.md` dosyasına yaz.
- Önce **Şart** olanları bitir. **Listedeki bütün dosyalar klasörde ve oyuna bağlı.** Sonradan eklenenler: her bölgeye ayrı müzik (`muzik_avlu`, `muzik_surlar`, `muzik_kule`), harf harf konuşma sesleri (`konus_*`, `konusma_gec`), `hatira`, `saman_dus`, `esek`. Dinlemek için `Araclar/sesleri_dinle.html`, kaynağı için `Assets/_Game/Audio/KAYNAKLAR.md`. `general_bagir`, `gardiyan_kovala` ve `gardiyan_farketti` bilgisayar sesi, ekipten biri aynı adla yeniden kaydederse daha iyi olur.

### Müzik ve ortam

| Dosya | Nerede | Nasıl olmalı | Öncelik |
|---|---|---|---|
| `muzik_gizlilik` | Zindan, avlu, surlar | Sakin, gergin, alçak. Döngü, 1-2 dk. 💡 Ud veya ney olursa Harput havası verir | **Şart** |
| `muzik_kacis` | Alarm ve koşu | Hızlı davul. Döngü, 30-60 sn | **Şart** |
| `muzik_bitis` | Bitiş ekranı | Rahatlatan, kısa. 20-30 sn | Yetişirse |
| `ortam_zindan` | Zindan | Su damlası, uzak zincir. Döngü | Yetişirse |
| `ortam_kamp` | Avlu | Ateş çıtırtısı, uzaktan konuşma uğultusu, at sesi. Döngü | **Şart** |
| `ortam_ruzgar` | Surlar | Hafif rüzgâr. Döngü | **Şart** |

### Zindan

| Dosya | Ne zaman | Nasıl olmalı | Öncelik |
|---|---|---|---|
| `adim_tas` | Taşta her adım | Kısa, tok. 2-3 çeşidi olsun: `_1`, `_2`, `_3` | **Şart** |
| `adim_saman` | Samanda her adım | Çok hafif hışırtı | Yetişirse |
| `comlek_kirik` | Kırık çömleğe basınca | Keskin çatırtı, oyuncu irkilsin | **Şart** |
| `tangir` | Ara sahnede arkadan gelen ses | Metal bir şey düşer, yankılı | **Şart** |
| `anahtar_al` | Her anahtar alındığında | Şıngırtı | **Şart** |
| `kapi_parmaklik` | Hücre kapısı açılınca | Demir gıcırtısı | **Şart** |
| `kapi_demir` | Avlu ve kule kapısı açılınca | Ağır kilit, sonra kapı | **Şart** |
| `kapi_kilitli` | Kilitli kapıda E | Kısa kilit tıkırtısı | Yetişirse |
| `horlama` | Uyuyan gardiyan | Döngü, yaklaşınca duyulur | Yetişirse |
| `kilic_bileme` | Bileyici çalışırken | Taşa sürtünen metal. Döngü | **Şart** |
| `ot_katma` | Uyku otu testiye katılınca | Küçük şıpırtı | Yetişirse |
| `icme` ve `bayilma` | Bileyici içince, sonra düşünce | Yudum, ardından "güm" | **Şart** |
| `mesale_sondur` | Meşale sönünce | Kısa tıslama | Yetişirse |
| `golge_dal` | Q ile gölgeye girince | Boğuk, yumuşak "vuuş" | **Şart** |
| `masa_gir` | Masanın altına girip çıkınca | Kumaş ve tahta sesi | Yetişirse |
| `gardiyan_farketti` | "?" çıkınca | Kısa, meraklı "Hm?" | **Şart** |
| `gardiyan_kovala` | "!" çıkınca | "Dur!" ya da sert vurgu | **Şart** |
| `yakalandin` | Yakalanınca | Tek, tok davul | **Şart** |

**Orta salonda ayak sesi olmayacak.** Mustafa'nın kararı, ses eklerken geri getirmeyin.

### Avlu, surlar ve kule

| Dosya | Ne zaman | Nasıl olmalı | Öncelik |
|---|---|---|---|
| `bulut_geliyor` | Bulut gelmeden 1,5 saniye önce | Yükselen rüzgâr. **Oynanış için önemli:** oyuncu "şimdi geç" dediğini anlamalı | **Şart** |
| `bulut_gidiyor` | Bulut gitmeden 1,5 saniye önce | Tiz ve kısa bir uyarı, ilkinden kolay ayrılmalı | **Şart** |
| `ates` | Kamp ateşinin yanında | Çıtırtı. Döngü | Yetişirse |
| `asker_konusma` | Toplulukların yanında | Anlaşılmayan mırıltı. Döngü | Yetişirse |
| `merdiven` | Merdiven çıkıp inerken | Hızlı taş adımlar | Yetişirse |
| `sandik_ac` | Kuledeki sandık açılınca | Ahşap gıcırtı, kilit sesi | **Şart** |
| `harita_ac` | Harita ekrana gelince | Kâğıt hışırtısı | Yetişirse |
| `general_bagir` | Sandık açıldıktan hemen sonra | "Yakalayın onu!" Ekipten biri seslendirebilir | **Şart** |
| `boru` | Alarmda | Uzun, tek savaş borusu | **Şart** |

### Kaçış koşusu

| Dosya | Ne zaman | Nasıl olmalı | Öncelik |
|---|---|---|---|
| `kosu` | Koşu boyunca | Hızlı adımlar. Döngü | Yetişirse |
| `zipla` | Space'e basınca | Kısa hışırtı | **Şart** |
| `kutu_carp` | Kutuya çarpınca | Tahta kırılması | **Şart** |
| `kalabalik_kovala` | Arkadaki askerler | Bağırış ve zırh sesi. Döngü, askerler yaklaştıkça yükselir | Yetişirse |
| `suya_atlama` | Nehre düşünce | Kısa düşüş, büyük "şlap" | **Şart** |

### Konuşmalar

Hepsinin son hali ve ek yazılar: [KONUSMALAR.md](KONUSMALAR.md)

- [x] **Avluya giriş:** Joscelin: "Bütün ordu burada... Yukarıdan gitmeliyim."
- [x] **Kilitli kule:** Joscelin: "Kilitli. Anahtar generalin odasında olmalı."
- [x] **İlk bulut:** Joscelin: "Ay bulutun ardına girince göremiyorlar."
- [x] **Harita:** Joscelin: "Surların sonu... Altından nehir geçiyor!"
- [x] **General:** "Tutsak kulede! Yakalayın onu!"
- [x] **Askerler solda:** Joscelin: "Tek yol sağ taraf."
- [x] **Bitiş yazısı.** 💡 Rivayete göre Joscelin kaçarken Fırat'ı şişirilmiş tulumlara tutunarak geçmiş. Nehre atlayışı buna bağlarsak **Harput puanına** yarar. "Rivayete göre" sözü kalsın.

### Test ve sunum

- [ ] Her birleştirmeden sonra oyunu baştan sona oyna, takıldığın yeri yaz
- [ ] Oyunu hiç görmemiş birine oynat, nerede ne yapacağını anlamadığına bak ([TEST_LISTESI.md](TEST_LISTESI.md))
- [x] Sunum metni: 1 dakikada hikâye, özgün fikir (gölgeye dalma ve bulut), Harput ögeleri ([SUNUM.md](SUNUM.md))

---

## Zaman planı

| Saat | Hedef |
|---|---|
| **17:15** | Haritalar hazır. Sahneler boş haliyle birbirine bağlı. İlk 5 ses klasörde |
| **17:45** | Bulut ve bir topluluk çalışıyor. Koşu oynanıyor. Şart seslerin yarısı hazır |
| **18:15** | Oyun zindandan nehre kadar **baştan sona oynanıyor**. Bundan sonra yeni özellik yok |
| **18:30** | Web çıktısı alınır, Chrome'da denenir |
| **18:45** | Yalnız hata düzeltme. ZIP yedeği hazır |
| **19:00** | Teslim: bağlantı ve ZIP |

### Yetişmezse sırayla şunları kesin

1. 4. topluluk, sonra 3. topluluk
2. Kamptaki süs askerlerin hareketi: dursalar da olur
3. Kule odasındaki ayrı anahtar bulmacası: anahtar sandığın hemen yanında dursun
4. Sahnedeki kalabalık: solda 5-6 asker yeter

**Kesilmeyecekler:** bulut, kaçış koşusu, bitiş ekranı. Bitmeyen oyun sıralamaya girmiyor.

### Birlikte çalışma

- Aynı sahneyi iki kişi aynı anda açıp kaydetmesin.
- İşe başlamadan pull, küçük parça bitince push. `.meta` dosyaları hep birlikte gitsin.
- Hikâyeli zindan henüz GitHub'da değil. **İlk iş o pushlanmalı**, avlu kodu onun üstüne kurulacak.

## Sonra ayarlanacak

- **Generalin odası, vişne mermeri:** Elazığ'ın vişne mermeri **sadece kolonlarda** olacak. Zemin, duvar, masa ve diğer eşyalar normal kalacak.
  - Şu an odada iki kolon var (sol ve sağ üst köşe). Yerleri ve sayısı sonra ayarlanacak.
  - Çizim: `Assets/_Game/Art/Resources/Hikaye/visne_sutun.png`
  - Yer: `Assets/_Game/Levels/surlar_taslak.txt` içindeki `//esya visne_sutun` satırları. İlk sayı çifti çizimin yeri, ikincisi geçilmez kare.

## Sürpriz kural

16:00'da açıklanan kural: ______________________

Hangi bölümde kullanılacak: ______________________ (10 puan)
