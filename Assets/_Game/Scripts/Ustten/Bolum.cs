using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Ustten
{
    /// Avlu, Surlar ve Kule sahnelerinin ortak yanı: haritadaki "//" satırlarını okur, hedefi, konuşmaları ve ara sahneleri gösterir.
    /// Satırların listesi Levels/OKUBENI.md dosyasında.
    [DefaultExecutionOrder(-50)]
    public abstract class Bolum : MonoBehaviour
    {
        public static Bolum I { get; private set; }

        [Tooltip("Haritada adıyla kullanılan çizimler. Menü doldurur: Oyun > Avlu, surlar ve kule sahnelerini kur")]
        public Sprite[] cizimler;

        /// Ara sahne sürüyor: kontrol oyuncuda değil, askerler bekler.
        public bool Sahnede { get; private set; }

        protected readonly Dictionary<string, Vector2> nokta = new Dictionary<string, Vector2>();
        readonly Dictionary<string, Sprite> adla = new Dictionary<string, Sprite>();
        readonly List<RectInt> siper = new List<RectInt>(), kapali = new List<RectInt>();
        readonly List<KeyValuePair<RectInt, string>> yasak = new List<KeyValuePair<RectInt, string>>();
        protected string hedef = "", bagiris = "";
        string konusan = "", soz = "";
        protected float karart = 1f;
        bool ileri;
        Coroutine sahne;
        System.Action bitir;
        protected Level L { get { return Level.I; } }

        protected virtual void Awake()
        {
            I = this;
            foreach (var s in cizimler) if (s != null) adla[s.name] = s;
        }
        protected virtual void OnDestroy() { if (I == this) I = null; }

        /// Çizimi adıyla bulur: önce sahnedeki liste, sonra Resources/Hikaye.
        public Sprite Cizim(string ad, Sprite yedek = null)
        {
            Sprite s;
            if (!adla.TryGetValue(ad, out s)) adla[ad] = s = Resources.Load<Sprite>("Hikaye/" + ad);
            return s != null ? s : yedek;
        }

        public bool Siperde(Vector2 p) { return Icinde(siper, Level.Cell(p)); }
        static bool Icinde(List<RectInt> l, Vector2Int c) { foreach (var r in l) if (r.Contains(c)) return true; return false; }

        void Start()
        {
            Oku();
            L.Refresh();
            Basla();
        }

        // --- Bölümlerin değiştirdiği yerler ---
        protected abstract void Basla();
        /// "E" karesine varıldı.
        public virtual void CikisaVardi() { }
        public virtual void AnahtarAlindi(Anahtar a) { }
        /// "//nesne tür yer" satırı.
        protected virtual void Nesne(string tur, Vector2 at) { }
        protected virtual bool AskerlerVar { get { return true; } }

        // --- Harita satırları ---
        static float F(string s) { return float.Parse(s, CultureInfo.InvariantCulture); }
        /// Dosyada satırlar yukarıdan aşağı sayılır, oyunda y yukarı doğru artar.
        Vector2 P(string s) { var a = s.Split(','); return new Vector2(F(a[0]), L.H - 1 - F(a[1])); }
        RectInt Alan(string[] p, int i) { Vector2 a = P(p[i]), b = P(p[i + 1]); return new RectInt((int)a.x, (int)b.y, (int)(b.x - a.x) + 1, (int)(a.y - b.y) + 1); }
        static Vector2 Yon(string s) { return s == "sag" ? Vector2.right : s == "sol" ? Vector2.left : s == "yukari" ? Vector2.up : Vector2.down; }

        /// Duvara konan çizim, duvarın en alt karesine göre sıralanır: önünde duran karakter hep önde kalır.
        protected int Sira(Vector2 at, int ust = 1)
        {
            var c = Level.Cell(at);
            if (!L.In(c) || !L.IsWall(c)) return Level.Order(at.y);
            while (c.y > 0 && L.IsWall(c + Vector2Int.down)) c.y--;
            return Level.Order(c.y - 0.5f) + 5 + ust;
        }

        /// Ayakta duran çizim. Kamera zemini bastığı için aynı oranda uzatılır (Level.Stand).
        protected SpriteRenderer Dik(string ad, Sprite s, Vector2 at, int ust = 1)
        {
            var r = Level.Draw(ad, s, at, Sira(at, ust), L.transform);
            Level.Stand(r.transform);
            return r;
        }

        void Esya(string ad, Vector2 at)
        {
            var s = Cizim(ad);
            Dik(ad, s, at);
            if (s != null && !L.IsWall(Level.Cell(at))) Level.Contact(L.transform, at + new Vector2(0f, -0.1f), s.rect.width / 16f * 0.75f);
        }

        // Bu duvar karesinden o yöne kaç karede zemine varılır? Kare duvar değilse 0, harita bitiyorsa -1.
        int Zemine(Vector2 at, Vector2Int yon)
        {
            var c = Level.Cell(at);
            int n = 0;
            for (; L.In(c); c += yon, n++) if (!L.IsWall(c)) return n;
            return -1;
        }

        /// Yan yana dizilen duvar, korkuluk ve ufuk çizimleri.
        void SiraDiz(string ad, Vector2 at, float son)
        {
            var s = Cizim(ad);
            float en = s.rect.width / 16f;
            for (; at.x <= son; at.x += en)
            {
                // Çizimin kapladığı sütunlarda duvarın altında zemin var mı, kaç kare aşağıda veya yukarıda?
                int y = Level.Cell(at).y, alt = -1, ust = -1;
                for (float x = at.x - en * 0.5f + 0.5f; x < at.x + en * 0.5f; x++)
                {
                    int d = Zemine(new Vector2(x, y), Vector2Int.down), e = Zemine(new Vector2(x, y), Vector2Int.up);
                    if (d > 0 && (alt < 0 || d < alt)) alt = d;
                    if (e > 0 && (ust < 0 || e < ust)) ust = e;
                }
                if (alt < 0 && ust < 0) { Dik(ad, s, at); continue; }
                bool guney = alt < 0, arka = alt > 1; // arka: duvarın gerisinde kalan ufuk
                var r = Dik(ad, s, arka ? at + Vector2.down * 1.4f : at);
                r.sortingOrder = guney ? Level.Order(-0.5f) + 5 : Level.Order(y - alt + 0.5f) + (arka ? 1 : 5);
                if (!arka) L.DuvarGizle(at.x - en * 0.5f - 0.1f, at.x + en * 0.5f + 0.1f, y - 0.6f, y + (guney ? ust - 0.4f : 3.6f));
            }
        }

        protected T Ekle<T>(string ad, Sprite s, Vector2 at) where T : Thing
        {
            var r = Dik(ad, s, at);
            var t = r.gameObject.AddComponent<T>();
            t.cell = Level.Cell(at);
            t.view = r;
            L.things.Add(t);
            return t;
        }

        void Engeller(string[] p, int i) { for (; i < p.Length; i++) Ekle<Engel>("Engel", null, P(p[i])); }

        void Oku()
        {
            string gok = null;
            foreach (var raw in L.map.text.Replace("\r", "").Split('\n'))
            {
                if (!raw.StartsWith("//")) continue;
                var p = raw.Substring(2).Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
                if (p.Length == 0) continue;
                try { if (p[0] == "hatira") HarputHatirasi.Ekle(raw); else Satir(p, ref gok); }
                catch (System.Exception e) { Debug.LogError(L.map.name + ": '" + raw + "' satırı okunamadı: " + e.Message); }
            }
            L.YuksekDuvar();
            if (gok == null) return;
            L.AcikHava(c => !Icinde(kapali, c) && !Icinde(siper, c));
            if (gok == "bulut" && GetComponent<Bulut>() == null) gameObject.AddComponent<Bulut>();
        }

        void Satir(string[] p, ref string gok)
        {
            switch (p[0])
            {
                case "nokta": nokta[p[1]] = P(p[2]); break;
                case "gok": gok = p[1]; break;
                case "kapali": kapali.Add(Alan(p, 1)); break;
                case "siper": siper.Add(Alan(p, 1)); break;
                case "yasak": yasak.Add(new KeyValuePair<RectInt, string>(Alan(p, 1), string.Join(" ", p, 3, p.Length - 3))); break;
                case "zemin": Zemin(p[1], p.Length > 3 ? Alan(p, 2) : new RectInt(0, 0, L.W, L.H)); break;
                case "esya": Esya(p[1], P(p[2])); Engeller(p, 3); break;
                case "yerde": Level.Draw(p[1], Cizim(p[1]), P(p[2]), -70, L.transform); break;
                case "sira": SiraDiz(p[1], P(p[2]), F(p[3])); break;
                case "canli":
                    var k = new List<Sprite>();
                    for (Sprite kare; (kare = Cizim(p[1] + "_" + k.Count)) != null;) k.Add(kare);
                    Dik(p[1], k[0], P(p[2])).gameObject.AddComponent<Canli>().kareler = k.ToArray();
                    Engeller(p, 3);
                    break;
                case "isik": Ekle<Ates>("Isik", null, P(p[1])); break;
                case "ates":
                    var a = Ekle<Ates>("Ates", null, P(p[1]));
                    a.ad = "kamp_atesi";
                    YakinSes.Ekle(a.gameObject, "ates", 7f);
                    break;
                case "nesne": Nesne(p[1], P(p[2])); break;
                case "asker": if (AskerlerVar) AskerEkle(p); break;
                case "sus": if (AskerlerVar) SusEkle(p); break;
            }
        }

        // 8x8 karelik zemini döşer (yalnız duvar olmayan kareler). Parçaların adı: ad_satır_sütun, satırlar yukarıdan sayılır.
        void Zemin(string ad, RectInt alan)
        {
            foreach (var c in alan.allPositionsWithin)
                if (!L.IsWall(c)) Level.Draw("Zemin", Cizim(ad + "_" + (7 - c.y % 8) + "_" + c.x % 8), c, zeminSirasi, L.transform);
            zeminSirasi++; // sonra yazılan üste gelir
        }
        int zeminSirasi = -99;

        void AskerEkle(string[] p) // //asker Nobet yer yön    //asker Gezen yer yer...
        {
            var r = Level.Draw("Asker " + p[1], Art.Guard(0, 0), P(p[2]), 0, L.transform);
            var g = r.gameObject.AddComponent<Asker>();
            g.view = r;
            if (p[1] == "Gezen")
            {
                g.patrol = new Vector2Int[p.Length - 2];
                for (int i = 2; i < p.Length; i++) g.patrol[i - 2] = Level.Cell(P(p[i]));
            }
            else { g.patrol = new[] { Level.Cell(P(p[2])) }; g.bak = Yon(p[3]); YakinSes.Ekle(r.gameObject, "asker_konusma", 5f); }
            L.guards.Add(g);
        }

        void SusEkle(string[] p) // //sus Otur yer yön    //sus Dur yer yön    //sus Gezen yer yer...
        {
            var a = SusAsker.Ekle(P(p[2]), L.transform);
            if (p[1] != "Gezen") { a.oturan = p[1] == "Otur"; a.bak = Yon(p[3]); return; }
            a.yol = new Vector2[p.Length - 2];
            for (int i = 2; i < p.Length; i++) a.yol[i - 2] = P(p[i]);
        }

        // --- Ara sahne ---
        /// son: sahne bitince veya Enter ile geçilince çalışır, her şeyi son haline getirir.
        protected void SahneBaslat(IEnumerator s, System.Action son)
        {
            Sahnede = true;
            L.hero.external = true;
            L.hero.move = Vector2.zero;
            bitir = son;
            sahne = StartCoroutine(Oynat(s));
        }

        IEnumerator Oynat(IEnumerator s) { yield return null; yield return s; SahneBitti(); }

        void SahneBitti()
        {
            Sahnede = false;
            konusan = soz = bagiris = "";
            karart = 0f;
            L.hero.external = false;
            L.hero.move = Vector2.zero;
            CameraRig.Look(L.hero.Pos, 0f);
            bitir();
        }

        protected IEnumerator Bekle(float s) { for (float t = 0f; t < s; t += Time.deltaTime) yield return null; }
        protected IEnumerator Ac(float s) { for (float t = 0f; t < s; t += Time.deltaTime) { karart = 1f - t / s; yield return null; } karart = 0f; }
        protected IEnumerator Konus(string kim, string ne)
        {
            konusan = kim; soz = ne; ileri = false;
            Konusma.Basla(kim, ne);
            for (float t = 0f; !Konusma.Bitti; t += Time.deltaTime)
            {
                if (ileri && t > 0.15f) { ileri = false; Konusma.Tamamla(); } // ilk basış yazıyı tamamlar, ikincisi geçer
                yield return null;
            }
            float sure = 1.3f + ne.Length * 0.018f;
            for (float t = 0f; t < sure && !ileri; t += Time.deltaTime) yield return null;
            Ses.Cal("konusma_gec");
            konusan = soz = "";
        }
        /// Space'e basılana kadar bekler.
        protected IEnumerator Tus() { ileri = false; yield return null; while (!ileri) yield return null; }
        /// Test için: Space'e basılmış gibi yapar.
        public void Ilerlet() { ileri = true; }

        protected virtual void Update()
        {
            if (Time.timeScale == 0f) return;
            var k = Keyboard.current;
            if (Sahnede)
            {
                if (k != null && (k.spaceKey.wasPressedThisFrame || k.eKey.wasPressedThisFrame)) ileri = true;
                if (k != null && k.enterKey.wasPressedThisFrame) { StopCoroutine(sahne); Konusma.Sus(); Ses.Cal("konusma_gec"); SahneBitti(); }
                return;
            }
            var c = Level.Cell(L.hero.Pos);
            foreach (var y in yasak)
                if (y.Key.Contains(c)) { Game.I.Caught(); Game.I.Say(y.Value); break; }
            if (Icinde(siper, c) && !L.Solid(c) && !Kovalayan()) L.hero.checkpoint = c;
        }

        bool Kovalayan() { foreach (var g in L.guards) if (g.Current == Guard.State.Chase || g.Current == Guard.State.Noticed) return true; return false; }

        // --- Arayüz ---
        protected static void Kutu(Rect r, Color c) { var o = GUI.color; GUI.color = c; GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = o; }
        /// Konuşma bandının altında kalan ekran (kaçış haritası).
        protected virtual void Ekran(float u, float w, GUIStyle yazi) { }

        void OnGUI()
        {
            if (Game.I.Current != Game.State.Playing) return;
            GUI.depth = -1;
            float u = Screen.height / 100f, w = Screen.width;
            var yazi = new GUIStyle(GUI.skin.label) { fontSize = (int)(3.2f * u), alignment = TextAnchor.MiddleCenter, wordWrap = true, richText = true };
            yazi.normal.textColor = Color.white;

            if (Bulut.I != null) Bulut.I.Ciz(u, w);
            if (karart > 0f) Kutu(new Rect(0, 0, w, Screen.height), new Color(0f, 0f, 0f, karart));
            if (!Sahnede)
            {
                if (hedef != "")
                {
                    var r = new Rect(w * 0.5f - 34f * u, 2f * u, 68f * u, 6f * u);
                    Kutu(r, new Color(0f, 0f, 0f, 0.55f));
                    GUI.Label(r, "Hedef: " + hedef, yazi);
                }
                return;
            }

            Ekran(u, w, yazi);
            Kutu(new Rect(0, 78f * u, w, 22f * u), new Color(0f, 0f, 0f, 0.82f));
            if (bagiris != "")
            {
                var buyuk = new GUIStyle(yazi) { fontSize = (int)(6f * u), fontStyle = FontStyle.Bold };
                buyuk.normal.textColor = new Color(1f, 0.45f, 0.3f);
                GUI.Label(new Rect(Random.Range(-0.4f, 0.4f) * u, 24f * u, w, 14f * u), bagiris, buyuk);
            }
            if (konusan != "")
            {
                var isim = new GUIStyle(yazi) { fontStyle = FontStyle.Bold };
                isim.normal.textColor = konusan != "Joscelin" ? new Color(1f, 0.6f, 0.45f) : new Color(0.65f, 0.85f, 1f);
                GUI.Label(new Rect(0, 79f * u, w, 5f * u), konusan, isim);
            }
            GUI.Label(new Rect(w * 0.12f, 84f * u, w * 0.76f, 9f * u), Konusma.Goster(soz), yazi);
            var kucuk = new GUIStyle(yazi) { fontSize = (int)(2.3f * u), alignment = TextAnchor.MiddleRight };
            kucuk.normal.textColor = new Color(1f, 1f, 1f, 0.55f);
            GUI.Label(new Rect(w * 0.5f, 94.5f * u, w * 0.48f, 4f * u), "Space: ilerle     Enter: sahneyi geç", kucuk);
        }
    }
}
