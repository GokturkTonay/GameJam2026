using UnityEngine;
using UnityEngine.SceneManagement;

namespace Ustten
{
    /// Süre göstergesi: sol üstte dörtnala gelen Belek Gazi. At yerinde koşar, arka plan akar,
    /// süre azaldıkça sağdaki kale büyür ve gökyüzü ağarır. Sahneye elle eklemek gerekmez.
    public class AtliSayac : MonoBehaviour
    {
        /// Gösterge çalışıyor mu? Game.cs eski yol çizgisini buna bakarak gizler.
        public static bool Aktif { get; private set; }
        /// Göstergenin alt kenarı, ekran yüksekliğinin yüzdesi olarak.
        public const float Alt = 2f + Boy;
        const float Boy = 17f;           // çerçevenin yüksekliği (ekranın yüzdesi)
        const int W = 128, H = 48, Kenar = 6; // iç alan ve çerçeve kalınlığı (piksel)
        const float YolHizi = 34f;       // piksel/saniye (ayakların yere basışıyla aynı hız)

        readonly Texture2D[] at = new Texture2D[8], kale = new Texture2D[6], toz = new Texture2D[4];
        Texture2D gece, safak, tepeler, yol, cerceve;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Basla()
        {
            SceneManager.sceneLoaded -= Yuklendi;
            SceneManager.sceneLoaded += Yuklendi;
            Ekle();
        }
        static void Yuklendi(Scene s, LoadSceneMode m) { Ekle(); }
        static void Ekle()
        {
            if (Game.I != null && Game.I.GetComponent<AtliSayac>() == null) Game.I.gameObject.AddComponent<AtliSayac>();
        }

        static Texture2D Yukle(string ad) { return Resources.Load<Texture2D>("Sayac/" + ad); }

        void Awake()
        {
            for (int i = 0; i < 8; i++) at[i] = Yukle("atli_kos_" + i);
            for (int i = 0; i < 6; i++) kale[i] = Yukle("kale_" + i);
            for (int i = 0; i < 4; i++) toz[i] = Yukle("toz_" + i);
            gece = Yukle("ufuk_gece"); safak = Yukle("ufuk_safak"); tepeler = Yukle("tepeler"); yol = Yukle("yol"); cerceve = Yukle("cerceve");
            Aktif = gece != null && safak != null && tepeler != null && yol != null && cerceve != null
                && System.Array.TrueForAll(at, t => t != null) && System.Array.TrueForAll(kale, t => t != null) && System.Array.TrueForAll(toz, t => t != null);
            if (!Aktif) { Debug.LogWarning("AtliSayac: Resources/Sayac çizimleri eksik, eski çizgi kullanılıyor."); enabled = false; }
        }
        void OnDestroy() { Aktif = false; }

        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            var g = Game.I;
            if (g == null || g.Current == Game.State.Title) return;
            GUI.depth = 1; // Game arayüzünün arkasında kalsın

            float u = Screen.height / 100f, s = Boy * u / (H + 2 * Kenar);
            float p = Mathf.Clamp01(g.Elapsed / g.timeLimit), t = g.Elapsed;
            bool son = g.timeLimit - g.Elapsed < 60f;
            if (son) t += (g.Elapsed - (g.timeLimit - 60f)) * 0.3f; // son dakikada at hızlanır
            Color eski = GUI.color;

            GUI.BeginGroup(new Rect(2f * u + Kenar * s, 2f * u + Kenar * s, W * s, H * s));
            Akan(gece, 0, t * 0.6f, s, 1f);
            Akan(safak, 0, t * 0.6f, s, Mathf.InverseLerp(0.45f, 1f, p));
            Akan(tepeler, 22, t * 5f, s, 1f);

            int k = Mathf.Min(5, (int)(p * 6f));
            var kl = kale[k];
            Ciz(kl, Mathf.Lerp(116f, 100f, p) - kl.width * 0.5f, 40f - kl.height, s, 1f);
            Akan(yol, 36, t * YolHizi, s, 1f);

            for (int i = 0; i < 3; i++)
            {
                float a = Mathf.Repeat(t * 1.2f + i / 3f, 1f);
                Ciz(toz[Mathf.Min(3, (int)(a * 4f))], 14f - a * 22f, 34f - a * 3f + i % 2, s, 1f);
            }
            Ciz(at[(int)(t * 9f) % 8], 12f, 2f, s, 1f);
            GUI.EndGroup();

            // Son bir dakikada çerçeve kızarıp söner
            if (son) GUI.color = Color.Lerp(Color.white, new Color(1f, 0.35f, 0.3f), 0.5f + 0.5f * Mathf.Sin(t * 3f));
            GUI.DrawTexture(new Rect(2f * u, 2f * u, cerceve.width * s, cerceve.height * s), cerceve);
            GUI.color = eski;
        }

        static void Ciz(Texture2D tx, float x, float y, float s, float a)
        {
            GUI.color = new Color(1f, 1f, 1f, a);
            GUI.DrawTexture(new Rect(Mathf.Round(x) * s, Mathf.Round(y) * s, tx.width * s, tx.height * s), tx);
        }

        /// Yatayda sonsuz akan katman. kayma: piksel
        static void Akan(Texture2D tx, float y, float kayma, float s, float a)
        {
            if (a <= 0f) return;
            GUI.color = new Color(1f, 1f, 1f, a);
            float x = Mathf.Repeat(Mathf.Floor(kayma), tx.width) / tx.width;
            GUI.DrawTextureWithTexCoords(new Rect(0f, y * s, W * s, tx.height * s), tx, new Rect(x, 0f, (float)W / tx.width, 1f));
        }
    }
}
