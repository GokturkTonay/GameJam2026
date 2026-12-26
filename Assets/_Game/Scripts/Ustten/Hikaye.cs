using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Ustten
{
    /// Hikâyeli zindan (ZindanHikaye sahnesi): açılış ara sahnesi, hedefler, uyku otu, yasak bölge.
    /// Yerler harita dosyasındaki "//esya", "//gardiyan", "//nokta", "//yasak", "//sessiz", "//kiler", "//salon", "//isik", "//mesale", "//masa" ve "//soz" satırlarından okunur.
    [DefaultExecutionOrder(-50)]
    public class Hikaye : MonoBehaviour
    {
        public static Hikaye I { get; private set; }

        [Tooltip("Anahtarı çalmak için tanınan süre (saniye)")] public float calmaSuresi = 2.5f;
        public float gardiyanHizi = 3.2f;

        public bool HasCellKey { get; private set; }
        public bool HasPoison { get; private set; }
        public bool Poisoned { get; private set; }
        public Vector2 IckiYeri { get; private set; }
        /// Oyuncu bir masanın altında: kimse görmez.
        public bool MasaAltinda { get { return masa != null; } }
        /// Ara sahne sürüyor, kontrol oyuncuda değil.
        public bool Playing { get; private set; }
        /// Tuşa basıp anahtarın çalınabildiği an.
        public bool StealTime { get; private set; }

        readonly Dictionary<string, Vector2> nokta = new Dictionary<string, Vector2>();
        readonly Dictionary<Vector2Int, string> soz = new Dictionary<Vector2Int, string>();
        RectInt yasak, sessiz, kiler;
        bool kilerGoruldu;
        RectInt salon;
        SaklanmaMasasi masa;
        Vector2Int masaGirisi;
        HikayeGardiyan uyuyan, bileyici, devriye;
        SpriteRenderer verilen; // el değiştiren anahtar
        System.Action bitir; // ara sahneyi sonuna sarar
        bool teslimEdildi, konusuldu;
        SpriteRenderer bileyi, oyuncu; // oyuncu: ara sahnedeki gardiyan
        Coroutine sahne;
        string speaker = "", line = "", goal = "", shout = "";
        float fade = 1f, stealLeft;
        bool next, yiyor, yuruyor; // yiyor: ara sahnedeki gardiyan orcik yiyor
        Level L { get { return Level.I; } }

        void Awake() { I = this; }
        void OnDestroy() { if (I == this) I = null; }

        void Start()
        {
            Oku();
            if (string.IsNullOrEmpty(Game.I.titleText))
                Game.I.titleText = "Harput Kalesi'nin zindanı, gece.\nBelek Gazi'nin atlıları dönüş yolunda. Onlar varmadan kaç.\n\nYürü: WASD veya oklar\nE: al, konuş, kapı aç, meşale söndür\nQ: koyu gölgenin içine dal\nKutu: üstüne yürü, it     E basılı tut, geri çek\n\nBaşla: Space veya Enter";
            L.hero.external = true;
            L.hero.move = Vector2.zero;
            sahne = StartCoroutine(Acilis());
        }

        /// Art/Resources/Hikaye içindeki çizim. Dosya yoksa yedek kullanılır.
        public static Sprite Cizim(string ad, Sprite yedek = null) { var s = Resources.Load<Sprite>("Hikaye/" + ad); return s != null ? s : yedek; }

        // --- Haritadaki ek satırlar ---
        static float F(string s) { return float.Parse(s, CultureInfo.InvariantCulture); }
        // Dosyada satırlar yukarıdan aşağı sayılır, oyunda y yukarı doğru artar.
        Vector2 P(string s) { var a = s.Split(','); return new Vector2(F(a[0]), L.H - 1 - F(a[1])); }

        RectInt Alan(string[] p) { Vector2 a = P(p[1]), b = P(p[2]); return new RectInt((int)a.x, (int)b.y, (int)(b.x - a.x) + 1, (int)(a.y - b.y) + 1); }

        /// Burada çıkan ses hiçbir gardiyanı çekmez (orta salon).
        public bool Sessiz(Vector2 at) { return sessiz.Contains(Level.Cell(at)); }
        /// Oyuncu kilerde samanın dışına bastı mı? Gölgenin içindeyken sayılmaz.
        public bool SamandanCikti() { var c = Level.Cell(L.hero.Pos); return kiler.Contains(c) && !L.hero.Diving && L.Ground(c) != ','; }

        T Ekle<T>(string ad, Sprite s, Vector2Int c, Vector2 at) where T : Thing
        {
            var r = Level.Draw(ad, s, at, Level.Order(at.y), L.transform);
            var t = r.gameObject.AddComponent<T>();
            t.cell = c;
            t.view = r;
            L.things.Add(t);
            return t;
        }

        void Oku()
        {
            var rows = new List<string>();
            var esya = new List<string[]>();
            var gardiyan = new List<string[]>();
            foreach (var raw in L.map.text.Replace("\r", "").Split('\n'))
            {
                if (!raw.StartsWith("//")) { if (raw.Length > 0 && !raw.StartsWith("nobetci")) rows.Add(raw); continue; }
                var p = raw.Substring(2).Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
                if (p.Length < 2) continue;
                switch (p[0])
                {
                    case "esya": esya.Add(p); break;
                    case "gardiyan": gardiyan.Add(p); break;
                    case "nokta": nokta[p[1]] = P(p[2]); break;
                    case "yasak": yasak = Alan(p); break;
                    case "sessiz": sessiz = Alan(p); break;
                    case "hatira": HarputHatirasi.Ekle(raw); break;
                    case "salon": salon = Alan(p); break;
                    case "isik": case "mesale":
                        var ic = Level.Cell(P(p[1]));
                        Ekle<SonmezMesale>("Salon isigi", null, ic, ic).gizli = p[0] == "isik";
                        if (p[0] == "mesale") L.At(ic).view.sortingOrder = -70;
                        break;
                    case "masa":
                        var mc = Level.Cell(P(p[1]));
                        var m1 = Ekle<SaklanmaMasasi>("Masa", Cizim("salonmasa", Art.Crate), mc, new Vector2(mc.x + 0.5f, mc.y - 0.3f));
                        var m2 = Ekle<SaklanmaMasasi>("Masa sag", null, mc + Vector2Int.right, mc + Vector2Int.right);
                        m2.view = m1.view;
                        m2.sag = true;
                        break;
                    case "kiler": kiler = Alan(p); break;
                    case "soz": soz[Level.Cell(P(p[1]))] = string.Join(" ", p, 2, p.Length - 2); break;
                }
            }
            for (int y = 0; y < rows.Count; y++)
                for (int x = 0; x < rows[y].Length; x++)
                {
                    char ch = rows[y][x];
                    if (ch != '=' && ch != 'H') continue;
                    var c = new Vector2Int(x, L.H - 1 - y);
                    if (ch == 'H') { Ekle<HucreKapisi>("Hucre kapisi", Art.Bars(false), c, c); continue; }
                    var b = Ekle<HucreParmakligi>("Hucre parmakligi", Art.Bars(false), c, c);
                    if (soz.ContainsKey(c)) b.soz = soz[c];
                }

            foreach (var p in esya) // //esya çizim yer [kapladığı kareler]
            {
                Vector2 at = P(p[2]);
                Sprite s = Cizim(p[1]);
                if (p[1] == "raf") Ekle<ZehirRafi>("Raf", s, Level.Cell(at), at);
                else if (p[1] == "dibek") { Ekle<DibekKahvesi>("Dibek kahvesi", s, Level.Cell(at), at); IckiYeri = at; }
                else
                {
                    var r = Level.Draw(p[1], s, at, Level.Order(at.y), L.transform);
                    if (p[1] == "bileyi0") bileyi = r;
                }
                for (int i = 3; i < p.Length; i++)
                {
                    var c = Level.Cell(P(p[i]));
                    Ekle<Sus>("Engel", null, c, c).engel = true;
                }
            }

            foreach (var p in gardiyan) // //gardiyan tür yer baktığı yön [içtiği yer veya devriye dairesinin yarıçapları]
            {
                var tur = (HikayeGardiyan.Tur)System.Enum.Parse(typeof(HikayeGardiyan.Tur), p[1]);
                var c = Level.Cell(P(p[2]));
                var r = Level.Draw("Gardiyan " + p[1], Art.Guard(0, 0), c, Level.Order(c.y), L.transform);
                var g = r.gameObject.AddComponent<HikayeGardiyan>();
                g.view = r;
                g.tur = tur;
                g.patrol = new[] { c };
                if (tur == HikayeGardiyan.Tur.Devriye) // yer: dairenin ortası, sonraki: yarıçaplar
                {
                    var y = p[4].Split(',');
                    g.merkez = P(p[2]);
                    g.yaricap = new Vector2(F(y[0]), F(y[1]));
                    g.patrol = new[] { Level.Cell(g.merkez - new Vector2(g.yaricap.x, 0f)) };
                    devriye = g;
                }
                g.bak = p[3] == "sag" ? Vector2.right : p[3] == "sol" ? Vector2.left : p[3] == "yukari" ? Vector2.up : Vector2.down;
                if (tur == HikayeGardiyan.Tur.Bileyici) g.icki = Level.Cell(P(p[4]));
                if (tur == HikayeGardiyan.Tur.Uyku) { uyuyan = g; g.yok = true; var o = Ekle<ElindekiOrcik>("Orcik", null, c, c); o.sahibi = g; o.view = r; }
                if (tur == HikayeGardiyan.Tur.Bileyici) bileyici = g;
                L.guards.Add(g);
            }
            // Oyuncu salona girene kadar ikisi salonda konuşuyor
            devriye.sahnede = bileyici.sahnede = true;
            devriye.sahneYeri = nokta["devriye"];
            bileyici.sahneYeri = nokta["bileyici"];
            devriye.sahneBak = Vector2.right;
            bileyici.sahneBak = Vector2.left;
            L.Refresh();
        }

        // --- Açılış ---
        IEnumerator Acilis()
        {
            var hero = L.hero;
            hero.transform.rotation = Quaternion.Euler(0f, 0f, 90f); // yerde yatıyor
            Level.Breathe(hero.transform, false, 0f);
            while (Game.I.Current != Game.State.Playing) yield return null;
            Playing = true;
            bitir = () => { Birak(); Masaya(); };
            yield return null; // başlatan tuş ilk yazıyı geçmesin
            line = "Harput Kalesi, zindan. Gece yarısı.";
            for (float t = 0f; t < 1.8f; t += Time.deltaTime) { fade = 1f - t / 1.8f; yield return null; }
            fade = 0f;
            yield return Bekle(0.8f);
            for (float t = 0f; t < 0.5f; t += Time.deltaTime) { hero.transform.rotation = Quaternion.Euler(0f, 0f, 90f * (1f - t / 0.5f)); yield return null; }
            hero.transform.rotation = Quaternion.identity;
            yield return Konus("Joscelin", "Ah, başım... Hâlâ bu hücredeyim.");

            Vector2 giris = nokta["giris"], onu = nokta["hucreonu"];
            oyuncu = Level.Draw("Ara sahne gardiyani", Cizim("gardiyan_0", Art.Guard(0, 0)), giris, 0, L.transform);
            yiyor = true;
            speaker = "Gardiyan";
            line = "Nam nam nam...";
            yield return Yuru(onu);
            yield return Konus("Gardiyan", "Ooo, uyandın mı Kont? Nam nam... Orcik bu, cevizli. İster misin?");
            yield return Konus("Gardiyan", "Şaka şaka, vermem! Nam nam nam. Oh, ne güzelmiş.");
            yield return Konus("Gardiyan", "Dün şatodaydın, bugün farelerle kalıyorsun. Yakıştı sana!");
            yield return Konus("Gardiyan", "Belek Gazi'nin atlıları yolda. Dönünce seninle kendisi ilgilenecek.");

            for (bool first = true; ; first = false)
            {
                shout = "TANGIR!";
                yiyor = false;
                if (!Ses.Cal("tangir")) global::Noise.Play(Surface.Kind.Pottery, giris, 0.7f);
                yield return Bekle(0.7f);
                shout = "";
                oyuncu.flipX = false; // sese, koridora döner
                speaker = "Gardiyan";
                line = first ? "O ses de ne? Kim var orada?" : "Yine mi? Kim var orada?";
                Konusma.Basla(speaker, line);
                yield return Bekle(0.5f);
                StealTime = true;
                bool stolen = false;
                for (stealLeft = calmaSuresi; stealLeft > 0f && !stolen; stealLeft -= Time.deltaTime)
                {
                    var k = Keyboard.current;
                    stolen = k != null && k.eKey.wasPressedThisFrame;
                    if (!stolen) yield return null;
                }
                StealTime = false;
                if (stolen) break;
                oyuncu.flipX = true;
                yiyor = true;
                yield return Konus("Gardiyan", "Ne bakıyorsun öyle? Otur yerine!");
            }
            HasCellKey = true;
            Ses.Cal("anahtar_al");
            yield return Konus("Joscelin", "(Anahtar bende. Sırada o orcik var...)");
            yield return Konus("Gardiyan", "Fareler yine... Karnım doydu, gözlerim kapanıyor. Nam nam...");
            yiyor = true;
            // Gardiyan uzaklaşınca kontrol oyuncuya geçer, o masasına kadar yürür
            Vector2 son = uyuyan.patrol[0];
            float brakX = Mathf.Lerp(onu.x, giris.x, 0.7f);
            while (Adim(son)) { if (Playing && oyuncu.transform.position.x > brakX) Birak(); yield return null; }
            Masaya();
        }

        IEnumerator Bekle(float s) { for (float t = 0f; t < s; t += Time.deltaTime) yield return null; }

        IEnumerator Konus(string kim, string soz)
        {
            speaker = kim; line = soz; next = false;
            Konusma.Basla(kim, soz);
            for (float t = 0f; !Konusma.Bitti; t += Time.deltaTime)
            {
                if (next && t > 0.15f) { next = false; Konusma.Tamamla(); } // ilk basış yazıyı tamamlar, ikincisi geçer
                yield return null;
            }
            float sure = 1.3f + soz.Length * 0.018f;
            for (float t = 0f; t < sure && !next; t += Time.deltaTime) yield return null;
            Ses.Cal("konusma_gec");
            speaker = line = "";
            next = false;
        }

        IEnumerator Yuru(Vector2 to) { while (Adim(to)) yield return null; }

        bool Adim(Vector2 to)
        {
            Vector2 p = oyuncu.transform.position;
            bool gidiyor = (to - p).sqrMagnitude > 0.0004f;
            // Önce yatay, sonra dikey yürür
            Vector2 hedef = Mathf.Abs(to.x - p.x) > 0.01f ? new Vector2(to.x, p.y) : to;
            if (gidiyor) p = Vector2.MoveTowards(p, hedef, gardiyanHizi * Time.deltaTime);
            oyuncu.transform.position = p;
            oyuncu.sortingOrder = Level.Order(p.y - 0.1f);
            if (gidiyor && Mathf.Abs(to.x - p.x) > 0.01f) oyuncu.flipX = to.x < p.x;
            yuruyor = gidiyor;
            if (!gidiyor) return false;
            int f = (int)(Time.time * 7f) % 2;
            bool yukari = Mathf.Abs(to.x - p.x) <= 0.01f && to.y > p.y; // yukarı yürürken sırtı görünür
            oyuncu.sprite = yukari ? Cizim("gardiyan_arka_" + (f + 1), Art.Guard(1, f + 1)) : Cizim("gardiyan_yeyuru" + f, Art.Guard(0, f + 1));
            return gidiyor;
        }

        // Kontrolü oyuncuya verir.
        void Birak()
        {
            Playing = StealTime = false;
            HasCellKey = true;
            fade = 0f;
            speaker = line = shout = "";
            L.hero.transform.rotation = Quaternion.identity;
            L.hero.external = false;
            L.hero.baslangic = Level.Cell(nokta["hucreonu"]); // yakalanınca hücreye değil, kapının önüne döner
            goal = "Hücrenin kapısını aç";
            Game.I.Say("Anahtar sende. Kapıya yaklaş ve E'ye bas.");
        }

        // --- Salon girişi: anahtar el değiştirir ---
        IEnumerator Teslim()
        {
            Playing = teslimEdildi = true;
            bitir = TeslimBitti;
            L.hero.external = true;
            L.hero.move = Vector2.zero;
            CameraRig.Look((devriye.sahneYeri + bileyici.sahneYeri) * 0.5f + new Vector2(-0.5f, 0.5f), 60f);
            yield return null;
            yield return Konus("Devriye", "Avlu kapısının anahtarını al, sende dursun. Ben salonda devriyedeyim.");
            Vector2 a = devriye.sahneYeri + new Vector2(0.4f, 0.8f), b = bileyici.sahneYeri + new Vector2(-0.4f, 0.8f);
            verilen = Level.Draw("Verilen anahtar", Art.IronKey, a, 5003, L.transform);
            for (float t = 0f; t < 0.9f; t += Time.deltaTime)
            {
                verilen.transform.position = Vector2.Lerp(a, b, t / 0.9f) + Vector2.up * Mathf.Sin(t / 0.9f * Mathf.PI) * 0.5f;
                yield return null;
            }
            yield return Konus("Bileyici", "Tamam, bende. Kılıcımı bileyip dibek kahvemi içeceğim, bir yere gitmem.");
            Destroy(verilen.gameObject);
            bileyici.sahnede = false; // odasına yürür
            yield return Bekle(1.2f);
            yield return Konus("Joscelin", "(Demek kapının anahtarı onda. Belki bayıltmanın bir yolunu bulabilirim...)");
            TeslimBitti();
        }

        void TeslimBitti()
        {
            if (verilen != null) Destroy(verilen.gameObject);
            devriye.sahnede = bileyici.sahnede = false;
            Playing = false;
            speaker = line = shout = "";
            L.hero.external = false;
            CameraRig.Look(L.hero.Pos, 0f);
            if (!HasPoison && !Poisoned) goal = konusuldu ? "Kilerden uyku otunu al" : "Bileyiciyi bayıltacak bir şey bul";
            Game.I.Say("Devriye daire çiziyor. Masanın yanında E'ye bas, altına saklan.");
        }

        // --- Masa altı ---
        public void MasayaGir(SaklanmaMasasi m)
        {
            foreach (var g in L.guards)
                if (g.Current == Guard.State.Chase || g.Current == Guard.State.Noticed || g.CanSee()) { Game.I.Say("Seni görüyorlar, şimdi saklanamazsın!"); return; }
            var h = L.hero;
            masaGirisi = Level.Cell(h.Pos);
            h.external = true;
            h.move = Vector2.zero;
            AltinaGec(m);
        }

        void AltinaGec(SaklanmaMasasi m)
        {
            if (masa != null) masa.Goster(false);
            masa = m;
            Ses.Cal("masa_gir");
            L.hero.Teleport(m.cell);
            L.hero.view.enabled = false;
            m.Goster(true);
        }

        /// yon sıfırsa girdiği yerden çıkar. O taraf doluysa boş olan bir yandan.
        public void MasadanCik(Vector2Int yon)
        {
            var c = masa.cell;
            var hedef = yon == Vector2Int.zero ? masaGirisi : c + yon;
            if (yon != Vector2Int.zero && L.At(hedef) is SaklanmaMasasi) { AltinaGec((SaklanmaMasasi)L.At(hedef)); return; }
            if (L.Solid(hedef))
            {
                if (yon != Vector2Int.zero) return;
                foreach (var d in new[] { Vector2Int.down, Vector2Int.up, Vector2Int.left, Vector2Int.right }) if (!L.Solid(c + d)) { hedef = c + d; break; }
            }
            masa.Goster(false);
            masa = null;
            Ses.Cal("masa_gir");
            L.hero.view.enabled = true;
            L.hero.Teleport(hedef);
            L.hero.external = false;
        }

        void MasaTuslari(Keyboard k)
        {
            if (k.eKey.wasPressedThisFrame) { L.hero.PressUse(); return; }
            if (k.wKey.wasPressedThisFrame || k.upArrowKey.wasPressedThisFrame) MasadanCik(Vector2Int.up);
            else if (k.sKey.wasPressedThisFrame || k.downArrowKey.wasPressedThisFrame) MasadanCik(Vector2Int.down);
            else if (k.aKey.wasPressedThisFrame || k.leftArrowKey.wasPressedThisFrame) MasadanCik(Vector2Int.left);
            else if (k.dKey.wasPressedThisFrame || k.rightArrowKey.wasPressedThisFrame) MasadanCik(Vector2Int.right);
        }

        bool Kovalayan() { foreach (var g in L.guards) if (g.Current != Guard.State.Patrol) return true; return false; }

        void Masaya()
        {
            if (oyuncu != null) Destroy(oyuncu.gameObject);
            oyuncu = null;
            if (uyuyan != null) uyuyan.yok = false;
        }

        void Update()
        {
            // Gardiyan orcik yerken: konuşurken kısılır, uzaklaştıkça azalır
            bool ye = yiyor && oyuncu != null && Time.timeScale > 0f;
            Ses.Surekli("orcik_ye", ye ? (Konusma.Bitti ? 0.8f : 0.3f) * Mathf.Clamp01(1.3f - Vector2.Distance(oyuncu.transform.position, L.hero.Pos) / 9f) : 0f);
            if (Time.timeScale == 0f) return;
            var k = Keyboard.current;
            if (oyuncu != null && !yuruyor) oyuncu.sprite = Cizim("gardiyan_ye" + (yiyor ? (int)(Time.time * 4f) % 2 + 1 : 0), Art.Guard(0, 0));
            if (Playing && k != null)
            {
                if (k.spaceKey.wasPressedThisFrame) next = true;
                if (k.enterKey.wasPressedThisFrame) // ara sahneyi geç
                {
                    StopCoroutine(sahne);
                    Konusma.Sus();
                    Ses.Cal("konusma_gec");
                    bitir();
                }
            }
            else if (MasaAltinda && k != null) MasaTuslari(k);
            if (!Playing && !teslimEdildi && salon.Contains(Level.Cell(L.hero.Pos)) && !L.hero.Diving && !Kovalayan()) sahne = StartCoroutine(Teslim());
            if (!Playing && yasak.Contains(Level.Cell(L.hero.Pos)))
            {
                Game.I.Caught();
                Game.I.Say("Hücre korumaları seni anında yakaladı! Soldan geçiş yok.");
            }
            if (!Playing && !kilerGoruldu && kiler.Contains(Level.Cell(L.hero.Pos)))
            {
                kilerGoruldu = true;
                Game.I.Say("Adam işine dalmış. Samandan çıkmazsan kalkmaz.");
            }
            if (bileyi != null && bileyici != null)
            {
                Sprite s = Cizim(bileyici.Grinding ? "bileyi" + ((int)(Time.time * 9f) % 2 + 1) : "bileyi0");
                if (s != null) bileyi.sprite = s;
            }
        }

        // --- Hikâyenin ilerleyişi ---
        public void KapiAcildi() { goal = "Sağdan salona çık"; Game.I.Say("Kapı açıldı. Yandaki gardiyan top atsan uyanmaz. Orciği de elinde kalmış..."); }
        public void Konustu() { konusuldu = true; if (!HasPoison && !Poisoned) goal = "Kilerden uyku otunu al"; }
        public void ZehirAlindi() { HasPoison = true; goal = "Bileyicinin dibek kahvesine uyku otunu kat"; Game.I.Say("Uyku otu! Birinin içeceğine katılırsa derin uyutur."); }
        public void ZehirKatildi() { Ses.Cal("ot_katma"); HasPoison = false; Poisoned = true; goal = "Saklan ve gardiyanın içmesini bekle"; Game.I.Say("Uyku otu kahveye karıştı. Şimdi gözden kaybol."); }

        public void Bayildi(Vector2Int c, SpriteRenderer govde)
        {
            var g = new GameObject("Avlu anahtari");
            g.transform.SetParent(L.transform, false);
            g.transform.position = (Vector2)c;
            var t = g.AddComponent<BayginAnahtari>();
            t.cell = c;
            t.view = govde;
            L.things.Add(t);
            goal = "Bayılan gardiyandan anahtarı al";
            Game.I.Say("Gardiyan: Bu dibek kahvesinin tadı bir... Güm!");
            CameraRig.Look(c, 1.2f);
        }

        public void AnahtarAlindi() { goal = "Alttaki demir kapıdan avluya çık"; Game.I.Say("Avlunun anahtarı! Orta salonun altındaki kapıyı açar."); }

        // --- Arayüz ---
        static void Box(Rect r, Color c) { var o = GUI.color; GUI.color = c; GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = o; }

        void OnGUI()
        {
            if (Game.I.Current != Game.State.Playing) return;
            GUI.depth = -1;
            float u = Screen.height / 100f, w = Screen.width;
            var yazi = new GUIStyle(GUI.skin.label) { fontSize = (int)(3.2f * u), alignment = TextAnchor.MiddleCenter, wordWrap = true, richText = true };
            yazi.normal.textColor = Color.white;
            var buyuk = new GUIStyle(yazi) { fontSize = (int)(5.5f * u), fontStyle = FontStyle.Bold };

            if (fade > 0f) Box(new Rect(0, 0, w, Screen.height), new Color(0f, 0f, 0f, fade));
            if (!Playing)
            {
                if (goal != "")
                {
                    var r = new Rect(w * 0.5f - 34f * u, 2f * u, 68f * u, 6f * u);
                    Box(r, new Color(0f, 0f, 0f, 0.55f));
                    GUI.Label(r, "Hedef: " + goal, yazi);
                }
                var ot = HasPoison ? Cizim("uyku_otu") : null;
                if (ot != null) GUI.DrawTexture(new Rect(10f * u, ((AtliSayac.Aktif ? AtliSayac.Alt + 1.5f : 2f)) * u, 7f * u, 7f * u), ot.texture, ScaleMode.ScaleToFit);
                return;
            }

            if (yiyor && oyuncu != null && Camera.main != null)
            {
                var e = Camera.main.WorldToScreenPoint(oyuncu.transform.position + new Vector3(0f, 2.3f + 0.12f * Mathf.Sin(Time.time * 9f), 0f));
                var nam = new GUIStyle(yazi) { fontStyle = FontStyle.Bold };
                nam.normal.textColor = new Color(1f, 0.75f, 0.4f);
                GUI.Label(new Rect(e.x - 15f * u, Screen.height - e.y - 3f * u, 30f * u, 6f * u), (int)(Time.time * 2f) % 3 == 2 ? "hart!" : "nam nam", nam);
            }

            // Ara sahne: sinema bantları ve konuşma
            Box(new Rect(0, 78f * u, w, 22f * u), new Color(0f, 0f, 0f, 0.82f));
            if (shout != "")
            {
                buyuk.normal.textColor = new Color(1f, 0.8f, 0.35f);
                GUI.Label(new Rect(0, 26f * u, w, 10f * u), shout, buyuk);
            }
            if (StealTime)
            {
                buyuk.normal.textColor = new Color(1f, 0.85f, 0.35f);
                GUI.Label(new Rect(0, 80f * u, w, 9f * u), "E: Anahtarı çal!", buyuk);
                float len = 40f * u;
                Box(new Rect(w * 0.5f - len * 0.5f, 91f * u, len, 2f * u), new Color(1f, 1f, 1f, 0.2f));
                Box(new Rect(w * 0.5f - len * 0.5f, 91f * u, len * Mathf.Clamp01(stealLeft / calmaSuresi), 2f * u), new Color(1f, 0.7f, 0.2f));
                return;
            }
            if (speaker != "")
            {
                var isim = new GUIStyle(yazi) { fontStyle = FontStyle.Bold };
                isim.normal.textColor = speaker != "Joscelin" ? new Color(1f, 0.6f, 0.45f) : new Color(0.65f, 0.85f, 1f);
                GUI.Label(new Rect(0, 79f * u, w, 5f * u), speaker, isim);
            }
            GUI.Label(new Rect(w * 0.12f, 84f * u, w * 0.76f, 9f * u), Konusma.Goster(line), yazi);
            var kucuk = new GUIStyle(yazi) { fontSize = (int)(2.3f * u), alignment = TextAnchor.MiddleRight };
            kucuk.normal.textColor = new Color(1f, 1f, 1f, 0.55f);
            GUI.Label(new Rect(w * 0.5f, 94.5f * u, w * 0.48f, 4f * u), "Space: ilerle     Enter: sahneyi geç", kucuk);
        }
    }
}
