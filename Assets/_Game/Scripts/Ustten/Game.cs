using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Ustten
{
    /// Oyun durumu, süre (yaklaşan atlılar) ve geçici arayüz.
    public class Game : MonoBehaviour
    {
        public enum State { Title, Playing, Paused, Memory, Won, Lost, Leaving }
        public static Game I { get; private set; }
        [Tooltip("Atlıların kaleye varma süresi (saniye)")] public float timeLimit = 480f;

        [TextArea(3, 10), Tooltip("Boşsa zindanın açılış yazısı kullanılır")] public string titleText = "";

        /// Hikâyedeki Harput hatırası sayısı: zindanda 4, avluda 1, surlarda 1. Eski zindanda 2.
        static int HatiraSayisi { get { return Gecis.Hikayede ? 6 : 2; } }

        public State Current { get; private set; }
        public float Elapsed { get; private set; }
        public int CaughtCount { get; private set; }
        /// Bu oyunda alınan bölge anahtarları ve kuledeki sandığın açılıp açılmadığı. Sahne değişince Tasinan ile taşınır.
        [System.NonSerialized] public Anahtar anahtarlar;
        [System.NonSerialized] public bool alarm;
        public bool Var(Anahtar a) { return (anahtarlar & a) != 0; }

        static bool skipTitle;
        string hint = "", hintKim = "", hintSoz = "", memoryTitle, memoryText;
        float hintUntil, flashUntil, leaving;

        void Awake()
        {
            I = this;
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

        void Start() { if (Gecis.Hikayede && Level.I != null) Level.I.hero.memories = Tasinan.hatira; }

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
            skipTitle = true;
            SceneManager.LoadScene(Gecis.Hikayede && Current != State.Paused ? Gecis.Zindan : SceneManager.GetActiveScene().name);
        }
        void OnDestroy() { Time.timeScale = 1f; }
        void Set(State s) { Current = s; Time.timeScale = s == State.Playing ? 1f : 0f; }

        public void Begin() { if (Current == State.Title || Current == State.Memory) Set(State.Playing); }
        public void Say(string text)
        {
            hint = text;
            hintUntil = Time.time + 4f;
            if (Konusma.Ayir(text, out hintKim, out hintSoz)) { Konusma.Basla(hintKim, hintSoz); hintUntil += hintSoz.Length * 0.03f; }
            else Konusma.Sus();
        }
        public void Win() { if (Current != State.Playing) return; Set(State.Won); if (Gecis.Hikayede) { Ses.Muzik("muzik_bitis"); Ses.Ortam(null); } }
        public void Memory(string title, string text) { memoryTitle = title; memoryText = text; Set(State.Memory); }

        /// Koşu sahnesinde yakalandı: sayılır ama harita olmadığı için ışınlanma yoktur.
        public void KosudaYakalandi() { CaughtCount++; Ses.Cal("yakalandin", 0.5f); }

        public void Caught()
        {
            if (Current != State.Playing) return;
            CaughtCount++;
            flashUntil = Time.time + 0.3f;
            Ses.Cal("yakalandin");
            Level.I.hero.Teleport(Level.I.hero.checkpoint);
            foreach (var g in Level.I.guards) g.ResetGuard();
            Say("Yakalandın! Atlılar yaklaşmaya devam ediyor.");
        }

        void Update()
        {
            var k = Keyboard.current;
            if (k != null)
            {
                bool go = k.enterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame;
                if ((Current == State.Title || Current == State.Memory) && go) Begin();
                else if (k.escapeKey.wasPressedThisFrame && Current == State.Playing) Set(State.Paused);
                else if (k.escapeKey.wasPressedThisFrame && Current == State.Paused) Set(State.Playing);
                else if (k.rKey.wasPressedThisFrame && (Current == State.Paused || Current == State.Won || Current == State.Lost))
                    Restart();
            }
            if (Current != State.Playing) return;
            Elapsed += Time.deltaTime;
            if (Elapsed >= timeLimit) Set(State.Lost);
        }

        // --- Geçici arayüz ---
        static void Box(Rect r, Color c) { var o = GUI.color; GUI.color = c; GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = o; }
        static void Icon(Rect r, Sprite s, Color c) { var o = GUI.color; GUI.color = c; GUI.DrawTexture(r, s.texture, ScaleMode.ScaleToFit); GUI.color = o; }

        void OnGUI()
        {
            float u = Screen.height / 100f, w = Screen.width;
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
            Color none = new Color(0f, 0f, 0f, 0.45f);
            float esyaY = (AtliSayac.Aktif ? AtliSayac.Alt + 1.5f : 2f) * u;
            if (Gecis.Hikayede && Gecis.Simdiki != Gecis.Zindan) // üç bölgenin üç anahtarı
                for (int i = 0; i < 3; i++) Icon(new Rect((2f + i * 6f) * u, esyaY, 7f * u, 7f * u), Art.IronKey, Var((Anahtar)(1 << i)) ? Color.white : none);
            else if (hero != null) Icon(new Rect(2f * u, esyaY, 7f * u, 7f * u), Art.IronKey, hero.hasIronKey ? Color.white : none);
            if (hero != null && hero.hasHandle) Icon(new Rect(10f * u, esyaY, 7f * u, 7f * u), Art.Handle, Color.white);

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
                string prompt = hero == null ? "" : hero.Target is Crate ? "E basılı tut: kutuyu çek" : hero.Target != null ? "E: " + hero.Target.Prompt : hero.Hidden ? "Gölgedesin, görünmüyorsun" : Bolum.I != null && !Bolum.I.Sahnede && Bolum.I.Siperde(hero.Pos) ? "Siperdesin, görünmüyorsun" : "";
                if (prompt != "") GUI.Label(new Rect(w * 0.2f, 80f * u, w * 0.6f, 6f * u), prompt, small);
                if (Time.time < hintUntil)
                {
                    Box(new Rect(w * 0.18f, 87f * u, w * 0.64f, 9f * u), new Color(0f, 0f, 0f, 0.7f));
                    GUI.Label(new Rect(w * 0.19f, 87f * u, w * 0.62f, 9f * u), hintKim == "" ? hint : hintKim + ": " + Konusma.Goster(hintSoz), small);
                }
                return;
            }
            if (Current == State.Leaving) { GUI.depth = -2; Box(new Rect(0, 0, w, Screen.height), new Color(0f, 0f, 0f, leaving)); return; }
            Box(new Rect(0, 0, w, Screen.height), new Color(0.03f, 0.04f, 0.1f, 0.85f));
            string hatira = (hero != null ? hero.memories : Tasinan.hatira) + "/" + HatiraSayisi;
            string title = "", body = "";
            switch (Current)
            {
                case State.Title:
                    title = "Harput Kalesi'nden Kaçış";
                    body = "Yıl 1122. Joscelin, kalenin eski su sarnıcındaki zindanda.\nBelek Gazi'nin atlıları dönüş yolunda. Onlar varmadan kaç.\n\nYürü: WASD veya oklar     Sessiz yürü: Shift\nKutu: üstüne yürü, it     E basılı tut, geri çek\nE: meşale söndür/yak, çark çevir, kapı aç\n\nKaranlıkta hareketsiz dur: görünmez olursun.\nAy ışığı sönmez, kutunun arkasına saklan.\n\nBaşla: Space veya Enter";
                    if (!string.IsNullOrEmpty(titleText)) body = titleText;
                    break;
                case State.Memory: title = memoryTitle; body = memoryText + "\n\nHarput hatırası " + hatira + "\n\nDevam: Space"; break;
                case State.Paused: title = "Durakladı"; body = "Devam: Esc     " + (Gecis.Hikayede ? "Bölümü baştan başlat: R" : "Baştan başla: R"); break;
                case State.Won:
                    title = Gecis.Hikayede ? "Harput'tan kaçtın!" : "Zindandan çıktın!";
                    body = "Süre: " + Mathf.FloorToInt(Elapsed / 60f) + " dk " + Mathf.FloorToInt(Elapsed % 60f) + " sn     Yakalanma: " + CaughtCount + "     Harput hatırası: " + hatira;
                    if (Gecis.Hikayede) body += "\n\nRivayete göre Joscelin, Fırat'ı şişirilmiş tulumlara tutunarak geçti.\nBu oyun gerçek olaylardan esinlenen bir kurgudur. Kaçış 1123'te yaşandı.";
                    body += "\n\nTekrar oyna: R";
                    break;
                case State.Lost: title = "Belek Gazi kaleye döndü"; body = "Kaçış yolu kapandı.\n\nTekrar dene: R"; break;
            }
            GUI.Label(new Rect(0, 14f * u, w, 12f * u), title, big);
            GUI.Label(new Rect(w * 0.08f, 28f * u, w * 0.84f, 60f * u), body, small);
        }
    }
}
