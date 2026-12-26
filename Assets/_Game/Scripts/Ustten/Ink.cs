using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Ustten
{
    /// Gölgeye dalma. Gölgeler yerde mor göl gibi görünür, Q ile içine dalınır, is kesesiyle ışıklı yere
    /// geçici gölge boyanır. Sahneye konmasına gerek yok, Level kendisi ekler. Işık hesabı LevelLight.cs içinde.
    public class Ink : MonoBehaviour
    {
        public static Ink I { get; private set; }

        [Header("Yüzme")]
        public float swimSpeed = 8.5f;
        [Tooltip("Gölgenin içinde kalınabilen süre (saniye)")] public float breathTime = 2f;
        [Tooltip("Dışarıda nefesin baştan sona dolma süresi (saniye)")] public float breathRefill = 1.4f;
        [Tooltip("Yeniden dalmak için gereken en az nefes (saniye)")] public float minBreath = 0.5f;
        [Header("İs kesesi")]
        public bool hasSoot;
        public int maxSoot = 3;
        public float throwRange = 5f, splatRadius = 1.35f;
        [Tooltip("İs lekesinin ışıkta kaldığı süre (saniye)")] public float splatLife = 6f;
        [Tooltip("Gerçek gölgede yüzerken bir is bu kadar sürede dolar")] public float refillTime = 0.8f;

        public int Soot { get; private set; }
        /// Kalan nefes (saniye).
        public float Breath { get; private set; }
        public Sprite SwimSprite { get; private set; }

        const int Res = Level.Fine;
        int w, h;
        float[] sootUntil;
        Color32[] pixels;
        Texture2D tex;
        float nextDraw, refill;
        Sprite ball;
        SpriteRenderer barBack, barFill;
        readonly List<Vector2Int> hintCells = new List<Vector2Int>();
        readonly List<string> hintTexts = new List<string>();
        Level L { get { return Level.I; } }

        void Awake() { I = this; }
        void OnDestroy() { if (I == this) I = null; }

        void Start()
        {
            w = L.W * Res; h = L.H * Res;
            sootUntil = new float[w * h]; pixels = new Color32[w * h];
            Soot = maxSoot;
            Breath = breathTime;
            barBack = Level.Draw("Nefes arka", Art.White, Vector2.zero, 5003, transform);
            barFill = Level.Draw("Nefes", Art.White, Vector2.zero, 5004, transform);
            SwimSprite = Blob(16, 10, true);
            ball = Blob(8, 8, false);
            ReadMap();
            tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            Level.Draw("Golge golu", Sprite.Create(tex, new Rect(0, 0, w, h), Vector2.zero, Res), new Vector2(-0.5f, -0.5f), -65, transform);
            Paint();
        }

        // Haritadaki "//ipucu sütun yazı" satırları.
        void ReadMap()
        {
            foreach (var raw in L.map.text.Replace("\r", "").Split('\n'))
            {
                if (raw.StartsWith("//ipucu "))
                {
                    var p = raw.Substring(8).Split(new[] { ' ' }, 2);
                    hintCells.Add(new Vector2Int(int.Parse(p[0]), 0));
                    hintTexts.Add(p[1]);
                }
            }
        }

        // --- Gölge sorguları ---
        /// Bu noktada içine dalınabilecek gölge var mı? Ekranda görünen gölgeyle birebir aynıdır.
        public bool Dark(Vector2 p) { int i = L.FineIndex(p); return i >= 0 && Dark(i); }
        bool Dark(int i) { return L.FloorAt(i) && (!L.LitAt(i) || (sootUntil[i] > Time.time && !L.MoonAt(i))); }

        static readonly Color32 none = new Color32(0, 0, 0, 0), deep = new Color32(38, 20, 84, 225), wave = new Color32(66, 38, 134, 232), rim = new Color32(168, 128, 255, 255);

        void Paint()
        {
            float t = Time.time;
            var r = Level.Visible(Res, w, h);
            for (int y = r.yMin; y < r.yMax; y++)
                for (int x = r.xMin; x < r.xMax; x++)
                {
                    int i = y * w + x;
                    if (!Dark(i)) { pixels[i] = none; continue; }
                    // Işıkla sınırı parlak çizgi: nereye kadar yüzülebildiği uzaktan belli olsun
                    bool edge = Lit(x - 1, y) || Lit(x + 1, y) || Lit(x, y - 1) || Lit(x, y + 1);
                    pixels[i] = edge ? rim : Mathf.Sin(x * 0.35f + t * 1.6f) + Mathf.Sin(y * 0.55f + x * 0.12f - t * 1.1f) > 1.45f ? wave : deep;
                }
            tex.SetPixels32(pixels);
            tex.Apply(false);
        }

        bool Lit(int x, int y) { int i = y * w + x; return x >= 0 && y >= 0 && x < w && y < h && L.FloorAt(i) && !Dark(i); }

        // --- İs atma ---
        /// Hedefe doğru is atar. Duvara gelince önünde durur.
        public bool Throw(Vector2 target)
        {
            var hero = L.hero;
            if (!hasSoot || hero.Diving) return false;
            if (Soot <= 0) { Game.I.Say("İs bitti. Gerçek gölgede yüzersen dolar."); return false; }
            Soot--;
            Fx.Play(Fx.Sound.Throw, 0.4f);
            Vector2 from = hero.Pos, d = Vector2.ClampMagnitude(target - from, throwRange), at = from;
            int n = Mathf.CeilToInt(d.magnitude / 0.1f);
            for (int i = 1; i <= n; i++)
            {
                var p = from + d * i / n;
                if (L.Opaque(Level.Cell(p))) break;
                at = p;
            }
            var b = Level.Draw("Is", ball, from, 4990, transform).gameObject.AddComponent<SootBall>();
            b.from = from; b.to = at;
            return true;
        }

        public void Splat(Vector2 at)
        {
            foreach (var t in L.things)
            {
                var torch = t as Torch;
                if (torch != null && torch.On && !torch.big && Vector2.Distance(torch.LightPoint, at) < 1f) torch.Set(false);
            }
            if (L.boss != null) L.boss.Soot(at);
            int cx = (int)((at.x + 0.5f) * Res), cy = (int)((at.y + 0.5f) * Res), r = Mathf.CeilToInt(splatRadius * 1.2f * Res);
            Fx.Burst(at, 26, new Color(0.35f, 0.2f, 0.75f), 3.6f, 0.26f, 0.5f, 0.5f);
            Fx.Play(Fx.Sound.Splat, 0.55f);
            CameraRig.Shake(0.06f);
            float seed = Random.value * 9f;
            bool onMoon = false, onWater = false;
            for (int y = Mathf.Max(0, cy - r); y <= Mathf.Min(h - 1, cy + r); y++)
                for (int x = Mathf.Max(0, cx - r); x <= Mathf.Min(w - 1, cx + r); x++)
                {
                    int i = y * w + x;
                    var p = new Vector2((x + 0.5f) / Res - 0.5f, (y + 0.5f) / Res - 0.5f);
                    Vector2 d = p - at;
                    float a = Mathf.Atan2(d.y, d.x), k = d.magnitude / (splatRadius * (1f + 0.1f * Mathf.Sin(a * 5f + seed) + 0.06f * Mathf.Sin(a * 9f - seed)));
                    if (k > 1f || !L.FloorAt(i) || !L.Clear(at, p)) continue;
                    if (L.Ground(Level.Cell(p)) == '~') { onWater = true; continue; } // su isi alıp götürür
                    if (L.MoonAt(i)) { onMoon = true; continue; } // ay ışığı isi siler
                    sootUntil[i] = Mathf.Max(sootUntil[i], Time.time + splatLife - 2f * k); // kenardan içe doğru erir
                }
            if (onWater) Game.I.Say("Su isi tutmaz. Buradaki ışığı başka yoldan kes.");
            else if (onMoon) Game.I.Say("Ay ışığı isi siler. Orada gölgeyi bir eşya düşürmeli.");
            nextDraw = 0f;
        }

        void Update()
        {
            if (Time.timeScale == 0f) return;
            var hero = L.hero;
            if (!hero.external)
            {
                var m = Mouse.current; var k = Keyboard.current;
                if (m != null && m.leftButton.wasPressedThisFrame) Throw(Camera.main.ScreenToWorldPoint(m.position.ReadValue()));
                if (k != null && k.fKey.wasPressedThisFrame) Throw(hero.Pos + (Vector2)hero.Facing * 3f);
            }
            Breath = Mathf.Clamp(Breath + Time.deltaTime * (hero.Diving ? -1f : breathTime / breathRefill), 0f, breathTime);
            int at = L.FineIndex(hero.Pos);
            refill = hero.Diving && at >= 0 && !L.LitAt(at) && Soot < maxSoot ? refill + Time.deltaTime : 0f;
            if (refill >= refillTime) { refill = 0f; Soot++; }
            for (int i = 0; i < hintCells.Count; i++)
                if (hero.Pos.x >= hintCells[i].x) { Game.I.Say(hintTexts[i]); hintCells.RemoveAt(i); hintTexts.RemoveAt(i); break; }
        }

        // Joscelin'in üstündeki nefes çubuğu: dolu değilken görünür, azalınca kırmızı yanıp söner.
        void ShowBreath()
        {
            bool show = Breath < breathTime - 0.01f;
            barBack.enabled = barFill.enabled = show;
            if (!show) return;
            float k = Breath / breathTime;
            Vector2 p = L.hero.Pos + new Vector2(0f, L.hero.Diving ? 0.65f : 1.35f);
            barBack.transform.position = p;
            barBack.transform.localScale = new Vector3(1.1f, 0.2f, 1f);
            barBack.color = new Color(0.05f, 0.03f, 0.1f, 0.9f);
            barFill.transform.position = p - new Vector2(0.5f * (1f - k), 0f);
            barFill.transform.localScale = new Vector3(k, 0.1f, 1f);
            bool low = Breath < 0.8f && L.hero.Diving;
            barFill.color = low ? Color.Lerp(new Color(1f, 0.25f, 0.2f), Color.white, Mathf.PingPong(Time.time * 6f, 1f)) : new Color(0.72f, 0.55f, 1f);
        }

        void LateUpdate()
        {
            ShowBreath();
            if (Time.time < nextDraw) return;
            nextDraw = Time.time + 0.08f;
            Paint();
        }

        void OnGUI()
        {
            if (Game.I.Current != Game.State.Playing) return;
            float u = Screen.height / 100f;
            string dive = L.hero.Diving ? "Q: Gölgeden çık" : Dark(L.hero.Pos) ? "Q: Gölgeye dal" : "";
            TextFx.Draw(dive.Replace("Q:", "~Q~:"), new Rect(3f * u, 91f * u, 40f * u, 6f * u), 3f * u, 9999f, false);
            if (!hasSoot) return;
            TextFx.Draw("İs", new Rect(3f * u, 83f * u, 10f * u, 6f * u), 3f * u, 9999f, false);
            var old = GUI.color;
            for (int i = 0; i < maxSoot; i++)
            {
                GUI.color = i < Soot ? Color.white : new Color(1f, 1f, 1f, 0.2f);
                GUI.DrawTexture(new Rect((8f + i * 6f) * u, 82.5f * u, 5f * u, 5f * u), ball.texture);
            }
            GUI.color = old;
        }

        // Yüzen Joscelin (gözleri görünür) ve is topu çizimi
        static Sprite Blob(int bw, int bh, bool eyes)
        {
            var t = new Texture2D(bw, bh, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            for (int y = 0; y < bh; y++)
                for (int x = 0; x < bw; x++)
                {
                    float a = (x + 0.5f - bw * 0.5f) / (bw * 0.5f), b = (y + 0.5f - bh * 0.5f) / (bh * 0.5f), d = a * a + b * b;
                    Color c = d > 1f ? Color.clear : d > 0.62f ? new Color(0.78f, 0.65f, 1f) : new Color(0.08f, 0.04f, 0.18f);
                    if (eyes && y >= 4 && y <= 6 && (x == 5 || x == 6 || x == 9 || x == 10)) c = new Color(1f, 0.95f, 0.6f);
                    t.SetPixel(x, y, c);
                }
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, bw, bh), new Vector2(0.5f, 0.5f), 16f);
        }
    }

    /// Havadaki is.
    public class SootBall : MonoBehaviour
    {
        public Vector2 from, to;
        float t;
        void Update()
        {
            t += Time.deltaTime / 0.22f;
            transform.position = Vector2.Lerp(from, to, t) + Vector2.up * Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI) * 0.7f;
            if (t < 1f) return;
            Ink.I.Splat(to);
            Destroy(gameObject);
        }
    }
}
