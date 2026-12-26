using UnityEngine;

namespace Ustten
{
    /// Ay ve bulut döngüsü. Ay açıkken gökyüzü altındaki bütün kareler aydınlıktır, bulut gelince karanlık olur.
    public class Bulut : MonoBehaviour
    {
        public static Bulut I { get; private set; }
        [Tooltip("Ayın açık kaldığı süre (saniye)")] public float acikSure = 8f;
        [Tooltip("Bulutun kaldığı süre (saniye)")] public float bulutSure = 7f;
        [Tooltip("Bulut gelmeden ve gitmeden önceki uyarı (saniye)")] public float uyari = 1.5f;

        /// Döngü durur, ay hep açık kalır (alarm sahnesi).
        [System.NonSerialized] public bool dur;
        public bool Acik { get { return dur || t < acikSure; } }
        /// Şimdiki halin bitmesine kalan süre.
        public float Kalan { get { return Acik ? acikSure - t : acikSure + bulutSure - t; } }
        public bool Uyari { get { return !dur && Kalan < uyari; } }
        /// Kaçıncı bulut (ilk bulutta 1).
        public int Sayi { get; private set; }

        float t;
        bool ilk = true, uyarildi;
        Transform kamera;

        void Awake() { I = this; }
        void OnDestroy() { if (I == this) I = null; }

        void Update()
        {
            if (dur || Time.timeScale == 0f || (Bolum.I != null && Bolum.I.Sahnede)) return;
            bool once = Acik;
            t += Time.deltaTime;
            if (t >= acikSure + bulutSure) { t = 0f; ilk = false; }
            if (once != Acik) { uyarildi = false; if (!Acik) Sayi++; }
            if (Uyari && !uyarildi) { uyarildi = true; Ses.Cal(Acik ? "bulut_geliyor" : "bulut_gidiyor"); }
        }

        /// Haritanın x sütununda ay ne kadar parlak (0-1)? Yalnız görüntü içindir: gölgenin kenarı uyarı boyunca
        /// ekranı sağdan sola geçer. Aydınlık sayılıp sayılmadığını Acik söyler.
        public float Parlaklik(float x)
        {
            if (dur) return 1f;
            float gecen = Acik ? t : t - acikSure;
            float taban = Acik ? (ilk ? 1f : Mathf.Lerp(0.55f, 1f, gecen / 0.3f)) : Mathf.Lerp(0.35f, 0f, gecen / 0.4f);
            if (!Uyari) return taban;
            if (kamera == null) kamera = Camera.main.transform;
            float kenar = kamera.position.x + Mathf.Lerp(-15f, 15f, Kalan / uyari);
            return Mathf.Lerp(taban, Acik ? 0.35f : 0.55f, Mathf.Clamp01((x - kenar) / 4f + 0.5f));
        }

        // --- Gökyüzü: sağ üstteki ay ve önünden geçen bulut. Süreyi bulutun yeri gösterir. ---
        const int R = 12; // ayın yarıçapı (piksel)
        Texture2D ay, bulut;

        /// Bulutun ön kenarı aya uyarı başlarken değer, ortasını geçince karanlık başlar. Arka kenarı ortayı geçince ay çıkar.
        public void Ciz(float u, float w)
        {
            if (Event.current.type != EventType.Repaint) return;
            float hiz = R / uyari;
            if (ay == null) { ay = AyCiz(); bulut = BulutCiz(Mathf.RoundToInt(hiz * bulutSure)); }
            float s = 0.5f * u, ox = w - 21f * u, oy = 10f * u;
            var eski = GUI.color;
            float k = Acik ? 1f : 0.55f;
            GUI.color = new Color(k, k, Mathf.Lerp(k, 1f, 0.3f), 1f);
            GUI.DrawTexture(new Rect(ox - ay.width * 0.5f * s, oy - ay.height * 0.5f * s, ay.width * s, ay.height * s), ay);
            if (!dur)
            {
                float on = (acikSure - t) * hiz;
                Suzul(on, ox, oy, s);
                if (!ilk) Suzul(on - (acikSure + bulutSure) * hiz, ox, oy, s); // az önce geçen bulut
            }
            GUI.color = eski;
        }

        // Bulutu dilim dilim çizer: iki yana doğru gökyüzünde silinir.
        void Suzul(float on, float ox, float oy, float s)
        {
            const int dilim = 2;
            on = Mathf.Round(on);
            for (int x = 0; x < bulut.width; x += dilim)
            {
                float px = on + x, a = Mathf.Clamp01((50f + px) / 16f) * Mathf.Clamp01((40f - px) / 12f);
                if (a <= 0f) continue;
                GUI.color = new Color(1f, 1f, 1f, a);
                GUI.DrawTextureWithTexCoords(new Rect(ox + px * s, oy - bulut.height * 0.5f * s, dilim * s, bulut.height * s), bulut, new Rect((float)x / bulut.width, 0f, (float)dilim / bulut.width, 1f));
            }
        }

        static Texture2D Yeni(int w, int h) { return new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp }; }

        static Texture2D AyCiz()
        {
            const int n = R * 2 + 12;
            var tx = Yeni(n, n);
            var krater = new[] { new Vector3(-4f, 3f, 3.2f), new Vector3(4f, -3f, 2.6f), new Vector3(3f, 6f, 1.7f), new Vector3(-3f, -6f, 1.8f) };
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    var p = new Vector2(x + 0.5f - n * 0.5f, y + 0.5f - n * 0.5f);
                    float d = p.magnitude;
                    Color c = d > R ? new Color(0.75f, 0.85f, 1f, d < R + 2.5f ? 0.28f : d < R + 5f ? 0.12f : 0f) // hale
                        : (p - new Vector2(-2f, 2f)).magnitude > R - 0.5f ? new Color(0.78f, 0.8f, 0.86f) : new Color(0.97f, 0.96f, 0.88f);
                    if (d < R - 1f) foreach (var kr in krater) if ((p - (Vector2)kr).magnitude < kr.z) c = new Color(0.84f, 0.84f, 0.83f);
                    tx.SetPixel(x, y, c);
                }
            tx.Apply();
            return tx;
        }

        static Texture2D BulutCiz(int en)
        {
            const int boy = 40;
            var tx = Yeni(en, boy);
            float[] buyuk = { 9f, 14f, 12f, 17f, 13f, 16f, 11f };
            int n = Mathf.Max(3, Mathf.RoundToInt(en / 9f));
            for (int y = 0; y < boy; y++)
                for (int x = 0; x < en; x++)
                {
                    // Yan yana kabarık toplar, altı düz. Işık yukarıdan gelir: her topun üstü açık renk.
                    float isik = -9f;
                    for (int i = 0; i < n; i++)
                    {
                        float r = i == 0 || i == n - 1 ? 9f : buyuk[i % buyuk.Length];
                        var p = new Vector2(x + 0.5f - Mathf.Lerp(r, en - r, i / (n - 1f)), y + 0.5f - (6f + r));
                        if (p.magnitude < r) isik = Mathf.Max(isik, (p.y - p.x * 0.35f) / r);
                    }
                    tx.SetPixel(x, y, isik < -5f ? Color.clear : isik > 0.55f ? new Color(0.62f, 0.66f, 0.82f) : isik > 0.05f ? new Color(0.45f, 0.48f, 0.66f) : new Color(0.32f, 0.34f, 0.52f));
                }
            tx.Apply();
            return tx;
        }
    }
}
