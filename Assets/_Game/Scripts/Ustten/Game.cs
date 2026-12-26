using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Ustten
{
    /// Oyun durumu, süre (yaklaşan atlılar) ve geçici arayüz.
    public class Game : MonoBehaviour
    {
        public enum State { Title, Story, Playing, Paused, Memory, Won, Lost, Leaving, Caught }
        public static Game I { get; private set; }
        [Tooltip("Atlıların kaleye varma süresi (saniye)")] public float timeLimit = 600f;

        [TextArea(3, 10), Tooltip("Boşsa zindanın açılış yazısı kullanılır")] public string titleText = "";

        /// Hikâyedeki Harput hatırası sayısı: zindanda 5, avluda 1, surlarda 1.
        const int HatiraSayisi = 7;

        public State Current { get; private set; }
        public float Elapsed { get; private set; }
        public int CaughtCount { get; private set; }
        /// Bu oyunda alınan bölge anahtarları ve kuledeki sandığın açılıp açılmadığı. Sahne değişince Tasinan ile taşınır.
        [System.NonSerialized] public Anahtar anahtarlar;
        [System.NonSerialized] public bool alarm;
        public bool Var(Anahtar a) { return (anahtarlar & a) != 0; }
        static Hero H { get { return Level.I != null ? Level.I.hero : null; } } // koşu sahnesinde harita olmayabilir

        static bool skipTitle, skipStory;
        Story story;
        float hintFrom, caughtAt = -9f, chase, dive;
        static float carriedTime; // önceki bölgelerde geçen süre
        static int carriedCaught, carriedMemories;
        string hint = "", hintKim = "", hintSoz = "", memoryTitle, memoryText;
        float hintUntil, flashUntil, leaving;
        const float YakalandiSuresi = 2.2f, KacamadinSuresi = 6f; // ekranların kendiliğinden kapandığı süre
        float ekranAt; // yakalandın veya kaçamadın ekranının açıldığı an
        bool HikayeBolumu { get { return Gecis.Hikayede && Level.I != null; } }

        void Start()
        {
            if (Level.I == null) return;
            if (Gecis.Hikayede)
            {
                Level.I.hero.memories = Tasinan.hatira;
                skipStory = false;
                return;
            }
            // Önceki bölgelerin anahtarları ve hatıraları sende
            var h = Level.I.hero;
            h.hasIronKey = Level.I.Region > 1;
            h.hasBronzeKey = Level.I.Region > 2;
            h.memories = carriedMemories;
            carriedMemories = 0;
            if (Current == State.Playing && !skipStory && Level.I.Region > 1) Tell(Level.I.Region, () => Set(State.Playing));
            skipStory = false;
            if (Level.I.intro != "") Say(Level.I.intro);
        }
        void Awake()
        {
            I = this;
            Elapsed = carriedTime; CaughtCount = carriedCaught; carriedTime = 0f; carriedCaught = 0;
            story = gameObject.AddComponent<Story>();
            Set(skipTitle ? State.Playing : State.Title);
            skipTitle = false;
            if (!Gecis.Hikayede) return;
            string sahne = Gecis.Simdiki;
            if (sahne == Gecis.Zindan) Tasinan.Sifirla();
            Elapsed = Tasinan.sure;
            CaughtCount = Tasinan.yakalanma;
            anahtarlar = Tasinan.anahtarlar;
            alarm = Tasinan.alarm;
            if (Tasinan.sureSiniri > 0f) timeLimit = Tasinan.sureSiniri; // ilk sahnedeki süre hepsinde geçerli
            Konusma.Sus();
            Ses.SurekliSus();
            Ses.Muzik(alarm || sahne == Gecis.Kacis ? "muzik_kacis" : sahne == Gecis.Avlu ? "muzik_avlu" : sahne == Gecis.Surlar ? "muzik_surlar" : sahne == Gecis.Kule ? "muzik_kule" : "muzik_gizlilik");
            Ses.Ortam(sahne == Gecis.Zindan ? "ortam_zindan" : sahne == Gecis.Avlu ? "ortam_kamp" : sahne == Gecis.Surlar ? "ortam_ruzgar" : null);
        }

        /// Ekranı karartır, bilgileri saklar ve sahneyi açar.
        public void SahneyeGit(string sahne) { if (Current == State.Playing) StartCoroutine(Ayril(sahne)); }

        System.Collections.IEnumerator Ayril(string sahne)
        {
            Set(State.Leaving);
            for (leaving = 0f; leaving < 1f; leaving += Time.unscaledDeltaTime / 0.4f) yield return null;
            Tasinan.sure = Elapsed;
            Tasinan.sureSiniri = timeLimit;
            Tasinan.yakalanma = CaughtCount;
            Tasinan.anahtarlar = anahtarlar;
            Tasinan.alarm = alarm;
            if (Level.I != null) Tasinan.hatira = Level.I.hero.memories;
            skipTitle = true;
            SceneManager.LoadScene(sahne);
        }

        // Duraklatınca bölüm, oyun bitince bütün hikâye baştan başlar.
        void Restart()
        {
            bool over = Current != State.Paused && (Gecis.Hikayede || (Current == State.Won && Last));
            if (Current == State.Lost) carriedTime = carriedCaught = carriedMemories = 0;
            skipTitle = skipStory = Gecis.Hikayede || !over;
            if (!over) SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            else SceneManager.LoadScene(Gecis.Zindan);
        }
        void OnDestroy() { Time.timeScale = 1f; }
        static bool Last { get { return Level.I == null || Level.I.nextScene == ""; } }
        /// Açılış sinematiği yalnız ilk bölümde oynar.
        static bool Opening { get { return Level.I != null && Level.I.Region == 1 && Bolum.I == null; } }
        void Set(State s) { Current = s; Time.timeScale = s == State.Playing ? 1f : 0f; }

        public void Begin() { if (Current == State.Title || Current == State.Memory || Current == State.Story) Set(State.Playing); }

        /// Sinematik veya konuşma oynatır, bitince devam eder.
        void Tell(int id, System.Action then) { Set(State.Story); story.Play(id, then); }
        public void Say(string text)
        {
            if (text != hint || Time.time > hintUntil)
            {
                hintFrom = Time.unscaledTime;
                if (Konusma.Ayir(text, out hintKim, out hintSoz)) Konusma.Basla(hintKim, hintSoz); else Konusma.Sus();
            }
            hint = text;
            hintUntil = Time.time + Mathf.Max(3.5f, text.Length * 0.075f);
        }
        public void Win()
        {
            if (Current != State.Playing) return;
            if (Gecis.Hikayede) { Ses.Muzik("muzik_bitis"); Ses.Ortam(null); }
            Fx.Play(Fx.Sound.Key, 0.6f, 0.75f);
            if (Last && H != null && !H.external) Tell(4, () => Set(State.Won)); else Set(State.Won);
        }
        public void Memory(string title, string text) { Fx.Play(Fx.Sound.Key, 0.5f, 1.2f); memoryTitle = title; memoryText = text; Set(State.Memory); }

        /// Koşu sahnesinde yakalandı: sayılır ama harita olmadığı için ışınlanma yoktur.
        public void KosudaYakalandi() { CaughtCount++; Ses.Cal("yakalandin", 0.5f); }

        public void Caught()
        {
            if (Current != State.Playing) return;
            CaughtCount++;
            flashUntil = Time.time + 0.3f;
            caughtAt = Time.unscaledTime;
            if (!Ses.Cal("yakalandin")) Fx.Play(Fx.Sound.Caught, 0.7f);
            CameraRig.Shake(0.5f);
            if (Level.I == null) return;
            var h = Level.I.hero;
            if (HikayeBolumu) h.checkpoint = h.baslangic; // hikâyede kayıt noktası yok, sahnenin başına döner
            h.Teleport(h.checkpoint);
            foreach (var g in Level.I.guards) g.ResetGuard();
            if (Level.I.boss != null) Level.I.boss.ResetBoss();
            if (!HikayeBolumu) { Say("*Yakalandın!* Atlılar yaklaşmaya devam ediyor."); return; }
            Say("Seni en başa götürdüler. Atlılar yaklaşıyor!");
            CameraRig.Atla();
            ekranAt = Time.unscaledTime;
            Set(State.Caught);
        }

        void Update()
        {
            var k = Keyboard.current;
            if (k != null)
            {
                bool go = k.enterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame;
                if (Current == State.Title && go) { if (Opening) Tell(1, () => Set(State.Playing)); else Set(State.Playing); }
                else if (Current == State.Memory && go) Begin();
                else if (Current == State.Caught && go && Time.unscaledTime - ekranAt > 0.5f) Devam();
                else if (Current == State.Lost && go && Time.unscaledTime - ekranAt > 0.8f) { Restart(); return; }
                else if (Current == State.Won && go && !Last) NextLevel();
                else if (k.escapeKey.wasPressedThisFrame && Current == State.Playing) Set(State.Paused);
                else if (k.escapeKey.wasPressedThisFrame && Current == State.Paused) Set(State.Playing);
                else if (k.rKey.wasPressedThisFrame && (Current == State.Paused || Current == State.Won || Current == State.Lost))
                    Restart();
            }
            if (Current == State.Caught && Time.unscaledTime - ekranAt > YakalandiSuresi) Devam();
            if (Current == State.Lost && Time.unscaledTime - ekranAt > KacamadinSuresi) { Restart(); return; }
            if (Current != State.Playing) return;
            bool hunted = false;
            if (Level.I != null) foreach (var guard in Level.I.guards) hunted |= guard.Current == Guard.State.Chase;
            if (Level.I != null && Level.I.boss != null) hunted |= Level.I.boss.Danger;
            chase = Mathf.MoveTowards(chase, hunted ? 1f : 0f, Time.deltaTime * 3f);
            dive = Mathf.MoveTowards(dive, H != null && H.Diving ? 1f : 0f, Time.deltaTime * 6f);
            Elapsed += Time.deltaTime;
            if (Elapsed >= timeLimit) Kaybet();
        }

        /// "Yakalandın" ekranından sonra sahnenin başından sürer.
        void Devam() { hint = ""; hintUntil = 0f; Set(State.Playing); }

        /// Atlılar kaleye vardı: oyun biter, her şey en baştan başlar.
        void Kaybet()
        {
            Konusma.Sus();
            Ses.SurekliSus();
            Ses.Cal("yakalandin");
            ekranAt = Time.unscaledTime;
            Set(State.Lost);
        }

        /// Sonraki bölgeye geçer. Atlıların süresi sıfırlanmaz, kaldığı yerden sürer.
        public void NextLevel()
        {
            carriedTime = Elapsed;
            carriedCaught = CaughtCount;
            carriedMemories = Level.I.hero.memories;
            skipTitle = true;
            SceneManager.LoadScene(Level.I.nextScene);
        }

        // --- Geçici arayüz ---
        static void Box(Rect r, Color c) { var o = GUI.color; GUI.color = c; GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = o; }
        static void Icon(Rect r, Sprite s, Color c) { var o = GUI.color; GUI.color = c; 
            var t = s.textureRect;
            float scale = Mathf.Min(r.width / t.width, r.height / t.height), w = t.width * scale, h = t.height * scale;
            GUI.DrawTextureWithTexCoords(new Rect(r.center.x - w * 0.5f, r.center.y - h * 0.5f, w, h), s.texture, new Rect(t.x / s.texture.width, t.y / s.texture.height, t.width / s.texture.width, t.height / s.texture.height));
            GUI.color = o;
        }

        // Ekranın kenarlarını renklendirir: gölgede mor, kovalanırken kırmızı.
        static Texture2D edge;
        static void Edges(float power, Color c)
        {
            if (power <= 0.01f) return;
            if (edge == null)
            {
                edge = new Texture2D(48, 27, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                for (int x = 0; x < 48; x++) for (int y = 0; y < 27; y++) { float a = (x - 23.5f) / 24f, b = (y - 13f) / 13.5f; edge.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01((a * a + b * b - 0.55f) * 0.9f))); }
                edge.Apply();
            }
            c.a *= power;
            var o = GUI.color; GUI.color = c; GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), edge); GUI.color = o;
        }

        // Nöbetçilerin başının üstünde kısa sözler
        static void Barks(float u)
        {
            var cam = Camera.main;
            var b = Level.I.boss;
            if (b != null && b.Bark != "") Bubble(cam, u, b.Pos + new Vector2(0f, b.kind == 3 ? 6.4f : 4.2f), b.Bark, 3.4f, Time.time - b.BarkFrom);
            foreach (var g in Level.I.guards)
            {
                if (g.bark == "" || Time.time > g.barkUntil) continue;
                Vector2 p = cam.WorldToScreenPoint(g.Pos + new Vector2(0f, 2.9f));
                if (p.x < -10f * u || p.x > Screen.width + 10f * u) continue;
                TextFx.Draw(g.bark, new Rect(p.x - 25f * u, Screen.height - p.y - 3f * u, 50f * u, 5f * u), 2.7f * u, (Time.time - g.barkFrom) * 40f);
            }
        }

        static void Bubble(Camera cam, float u, Vector2 at, string text, float size, float age)
        {
            Vector2 p = cam.WorldToScreenPoint(at);
            float x = Mathf.Clamp(p.x, 30f * u, Screen.width - 30f * u), y = Mathf.Clamp(Screen.height - p.y, 20f * u, 80f * u);
            TextFx.Draw(text, new Rect(x - 35f * u, y - 3f * u, 70f * u, 6f * u), size * u, age * 34f);
        }

        // Boss: ad kartı ve kalan can
        static void BossBar(float u, float w)
        {
            var b = Level.I.boss;
            if (b == null || !b.Fighting) return;
            float age = Time.time - b.StartedAt;
            if (age < 3f)
            {
                float a = Mathf.Clamp01(age * 4f) * Mathf.Clamp01((3f - age) * 2f);
                Box(new Rect(0f, 30f * u, w, 19f * u), new Color(0.02f, 0.01f, 0.05f, 0.75f * a));
                TextFx.Draw("*" + b.Name + "*", new Rect(0f, 31.5f * u, w, 12f * u), 8f * u, 9999f, true, a);
                TextFx.Draw(b.kind == 3 ? "~Efsanedeki zırhlı dev, yılda bir uyanır~" : b.kind == 2 ? "Kürsübaşı odasının bekçisi" : "Demir anahtarın sahibi", new Rect(0f, 43f * u, w, 5f * u), 3f * u, age * 40f, true, a);
            }
            TextFx.Draw(b.Name, new Rect(w * 0.5f - 40f * u, 3f * u, 80f * u, 5f * u), 3f * u);
            for (int i = 0; i < Boss.Lives; i++)
                Box(new Rect(w * 0.5f + (i - 1.5f) * 9f * u + 0.5f * u, 7.6f * u, 8f * u, 1.5f * u), i < Boss.Lives - b.Hits ? new Color(0.72f, 0.45f, 1f) : new Color(1f, 1f, 1f, 0.18f));
        }

        void OnGUI()
        {
            if (Current == State.Story && story.FullScreen) return;
            float u = Screen.height / 100f, w = Screen.width;
            Edges(dive, new Color(0.3f, 0.12f, 0.75f, 0.5f));
            Edges(chase * (0.7f + 0.3f * Mathf.Sin(Time.time * 9f)), new Color(0.85f, 0.08f, 0.05f, 0.55f));
            if (Current == State.Playing && Level.I != null) { Barks(u); BossBar(u, w); }
            var small = new GUIStyle(GUI.skin.label) { richText = true, fontSize = (int)(3f * u), alignment = TextAnchor.MiddleCenter, wordWrap = true };
            var big = new GUIStyle(small) { fontSize = (int)(6.5f * u), fontStyle = FontStyle.Bold };
            small.normal.textColor = big.normal.textColor = Color.white;
            var hero = Level.I != null ? Level.I.hero : null; // koşu sahnesinde harita olmayabilir

            if (Time.time < flashUntil) Box(new Rect(0, 0, w, Screen.height), new Color(1f, 0f, 0f, 0.35f));

            // Yol çizgisi: atlılar soldan sağdaki kaleye ilerler
            float left = w * 0.3f, len = w * 0.4f, y = 5f * u, p = Mathf.Clamp01(Elapsed / timeLimit);
            Color riders = timeLimit - Elapsed < 60f ? new Color(1f, 0.25f, 0.2f) : new Color(1f, 0.7f, 0.2f);
            if (!AtliSayac.Aktif) // çizimli gösterge (AtliSayac) varsa eski çizgi gizlenir
            {
            Box(new Rect(left, y, len, 0.5f * u), new Color(1f, 1f, 1f, 0.35f));
            Box(new Rect(left, y, len * p, 0.5f * u), riders);
            for (int i = 0; i < 3; i++)
                Box(new Rect(left + len * p - (1f + i * 2f) * u, y - (1.6f + 0.4f * Mathf.Abs(Mathf.Sin(Time.time * 8f + i))) * u, 1.4f * u, 1.8f * u), riders);
            Box(new Rect(left + len, y - 3f * u, 4f * u, 3.5f * u), new Color(0.6f, 0.6f, 0.7f));
            for (int i = 0; i < 3; i++) Box(new Rect(left + len + i * 1.5f * u, y - 4f * u, u, u), new Color(0.6f, 0.6f, 0.7f));
            }

            // Çanta: alınmayan eşya koyu durur
            Color none = new Color(0f, 0f, 0f, 0.5f);
            float esyaY = (AtliSayac.Aktif ? AtliSayac.Alt + 1.5f : 2f) * u;
            Icon(new Rect(2f * u, esyaY, 7f * u, 7f * u), Art.IronKey, Var(Anahtar.Avlu) || (hero != null && hero.hasIronKey) ? Color.white : none);
            Icon(new Rect(9.5f * u, esyaY, 7f * u, 7f * u), Art.BronzeKey, Var(Anahtar.Kule) || (hero != null && hero.hasBronzeKey) ? Color.white : none);
            Icon(new Rect(17f * u, esyaY, 7f * u, 7f * u), Art.SilverKey, Var(Anahtar.Sandik) || (hero != null && hero.hasSilverKey) ? Color.white : none);
            if (hero != null && hero.hasClapper) Icon(new Rect(25f * u, esyaY, 7f * u, 7f * u), Art.Clapper, Color.white);
            if (hero != null && hero.hasHandle) Icon(new Rect(25f * u, esyaY, 7f * u, 7f * u), Art.Handle, Color.white);

            // Defter: bulunan duvar ipuçları, çentik sayısına göre
            for (int i = 0; hero != null && i < 4; i++)
            {
                float x = w - (27f - i * 6.5f) * u;
                if (hero.clues[i] == 0) continue;
                Box(new Rect(x, 2f * u, 6f * u, 8f * u), new Color(0f, 0f, 0f, 0.5f));
                Icon(new Rect(x + u, 2.6f * u, 4f * u, 4f * u), Art.Symbol(hero.clues[i] - 1), new Color(0.75f, 1f, 1f));
                for (int n = 0; n <= i; n++) Box(new Rect(x + (3f + (n - i * 0.5f) * 1.1f - 0.25f) * u, 7.4f * u, 0.5f * u, 1.8f * u), new Color(0.75f, 1f, 1f));
            }

            if (Current == State.Playing)
            {
                string prompt = hero == null ? "" : hero.Target is Crate ? "E basılı tut: kutuyu çek" : hero.Target != null && hero.Target.Prompt != null ? "E: " + hero.Target.Prompt : Bolum.I != null && !Bolum.I.Sahnede && Bolum.I.Siperde(hero.Pos) ? "Siperdesin, görünmüyorsun" : "";
                if (prompt != "") TextFx.Draw(prompt.Replace("E:", "_E_:"), new Rect(w * 0.2f, 80f * u, w * 0.6f, 6f * u), 3f * u);
                if (Time.time < hintUntil)
                {
                    Box(new Rect(w * 0.18f, 87f * u, w * 0.64f, 9f * u), new Color(0f, 0f, 0f, 0.7f));
                    TextFx.Draw(hint, new Rect(w * 0.19f, (hint.Length > 78 ? 87.4f : 89.5f) * u, w * 0.62f, 9f * u), 2.9f * u, hintKim == "" ? (Time.unscaledTime - hintFrom) * 55f : hintKim.Length + 2 + Konusma.Yazilan);
                }
                return;
            }
            if (Current == State.Leaving) { GUI.depth = -2; Box(new Rect(0, 0, w, Screen.height), new Color(0f, 0f, 0f, leaving)); return; }
            if (Current == State.Story) return;
            if (Current == State.Title && Opening) { story.Backdrop(); Box(new Rect(0, 0, w, Screen.height), new Color(0.03f, 0.02f, 0.08f, 0.62f)); }
            else Box(new Rect(0, 0, w, Screen.height), new Color(0.03f, 0.02f, 0.08f, 0.85f));
            string hatira = (hero != null ? hero.memories : Tasinan.hatira) + "/" + HatiraSayisi;
            string title = "", body = "";
            switch (Current)
            {
                case State.Title:
                    title = "Harput Kalesi'nden Kaçış";
                    body = "Yıl 1122. Urfa Kontu Joscelin, Harput Kalesi'nin zindanında.\nBelek Gazi'nin atlıları dönüş yolunda. Onlar varmadan üç anahtarı bul ve kaç.\n\n~Işıkta insansın, karanlıkta gölge.~\n\nYürü: WASD     Kullan: E\nQ: koyu gölgenin içine dal veya çık\nKutu: üstüne yürü, it     E basılı tut, geri çek\n\nBaşla: Space veya Enter";
                    if (!string.IsNullOrEmpty(titleText)) body = titleText;
                    break;
                case State.Memory: title = memoryTitle; body = memoryText + "\n\nHarput hatırası " + hatira + "\n\nDevam: Space"; break;
                case State.Paused: title = "Durakladı"; body = "Devam: Esc     " + (Gecis.Hikayede ? "Bölümü baştan başlat: R" : "Baştan başla: R"); break;
                case State.Won:
                    title = Gecis.Hikayede ? "Harput'tan kaçtın!" : Level.I.winTitle;
                    string stats = "Süre: " + Mathf.FloorToInt(Elapsed / 60f) + ":" + (Mathf.FloorToInt(Elapsed) % 60).ToString("00") + "     Yakalanma: " + CaughtCount + "     Hatıra: " + hatira + "\n\n";
                    if (Gecis.Hikayede)
                    {
                        body = "Süre: " + Mathf.FloorToInt(Elapsed / 60f) + " dk " + Mathf.FloorToInt(Elapsed % 60f) + " sn     Yakalanma: " + CaughtCount + "     Harput hatırası: " + hatira
                            + "\n\nRivayete göre Joscelin, Fırat'ı şişirilmiş tulumlara tutunarak geçti.\nBu oyun gerçek olaylardan esinlenen bir kurgudur. Kaçış 1123'te yaşandı.\n\nTekrar oyna: R";
                        break;
                    }
                    body = Last ? "Joscelin kaleden kaçtı ve yardım aramaya gitti.\nBelek Gazi geri dönüp Harput'u yeniden aldı.\n\n" + stats + "Baştan oyna: R" : stats + "Sıradaki bölge: " + Level.I.nextTitle + "\n\nDevam: Space     Tekrar oyna: R";
                    break;
                case State.Caught: title = "Yakalandın!"; body = hint + "\n\nDevam: Space"; break;
                case State.Lost: title = "Kaçamadın!"; body = "Belek Gazi'nin atlıları kaleye vardı, bütün kapılar kapandı.\n\nEn baştan başla: Space"; break;
            }
            TextFx.Draw(Current == State.Lost || Current == State.Caught ? "*" + title + "*" : Current == State.Memory ? "^" + title + "^" : "_" + title + "_", new Rect(0, 15f * u, w, 12f * u), 7f * u);
            TextFx.Draw(body, new Rect(w * 0.08f, 31f * u, w * 0.84f, 60f * u), 3.1f * u);
        }
    }
}
