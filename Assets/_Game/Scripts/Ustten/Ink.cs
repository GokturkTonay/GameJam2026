using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Ustten
{
    /// Gölgeye dalma. Sahnede bu bileşen varsa gölgeler yerde mor göl gibi görünür, Q ile içine dalınır,
    /// is kesesiyle ışıklı yere geçici gölge boyanır. Sahnede yoksa oyun eski halinde çalışır.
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

        const int Res = 8;
        int w, h;
        bool[] floor, moon, natural;
        float[] sootUntil;
        Color32[] pixels;
        Texture2D tex;
        int lightState = -1;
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
            floor = new bool[w * h]; moon = new bool[w * h]; natural = new bool[w * h];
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
            BakeShadows();
            Paint();
        }

        // Haritadaki ek işaretler: '*' ay ışığı, 's' is kesesi, "//ipucu sütun yazı" satırları.
        void ReadMap()
        {
            var rows = new List<string>();
            foreach (var raw in L.map.text.Replace("\r", "").Split('\n'))
            {
                if (raw.StartsWith("//ipucu "))
                {
                    var p = raw.Substring(8).Split(new[] { ' ' }, 2);
                    hintCells.Add(new Vector2Int(int.Parse(p[0]), 0));
                    hintTexts.Add(p[1]);
                }
                else if (raw.Length > 0 && !raw.StartsWith("//") && !raw.StartsWith("nobetci")) rows.Add(raw);
            }
            for (int cy = 0; cy < L.H; cy++)
                for (int cx = 0; cx < L.W; cx++)
                {
                    char ch = cx < rows[L.H - 1 - cy].Length ? rows[L.H - 1 - cy][cx] : '#';
                    var c = new Vector2Int(cx, cy);
                    for (int i = 0; i < Res * Res; i++)
                    {
                        int k = (cy * Res + i / Res) * w + cx * Res + i % Res;
                        floor[k] = !L.IsWall(c);
                        moon[k] = L.Moonlit(c);
                    }
                    if (ch != 's') continue;
                    var r = Level.Draw("Is kesesi", ball, c, Level.Order(cy), transform);
                    var pouch = r.gameObject.AddComponent<SootPouch>();
                    pouch.cell = c; pouch.view = r;
                    L.things.Add(pouch);
                }
        }

        // --- Gölge sorguları ---
        int Index(Vector2 p)
        {
            int x = Mathf.FloorToInt((p.x + 0.5f) * Res), y = Mathf.FloorToInt((p.y + 0.5f) * Res);
            return x < 0 || y < 0 || x >= w || y >= h ? -1 : y * w + x;
        }

        /// Bu noktada içine dalınabilecek gölge var mı? Ekranda görünen gölgeyle birebir aynıdır.
        public bool Dark(Vector2 p) { int i = Index(p); return i >= 0 && Dark(i); }
        bool Dark(int i) { return natural[i] || (floor[i] && sootUntil[i] > Time.time); }

        // Meşale sönünce, yanınca veya kutu yer değiştirince gölgeler yeniden hesaplanır.
        int LightState()
        {
            int s = L.MoonOn ? 17 : 18;
            foreach (var t in L.things)
            {
                var torch = t as Torch;
                if (torch != null) s = s * 31 + (torch.On ? 1 : 2);
                else if (t.BlocksSight) s = s * 31 + t.cell.x * 1000 + t.cell.y;
            }
            return s;
        }

        void BakeShadows()
        {
            lightState = LightState();
            for (int i = 0; i < natural.Length; i++) natural[i] = floor[i] && !(moon[i] && L.MoonOn);
            float r = L.torchRadius;
            foreach (var t in L.things)
            {
                var torch = t as Torch;
                if (torch == null || !torch.On) continue;
                Vector2 o = torch.LightPoint;
                int x0 = Mathf.Max(0, (int)((o.x + 0.5f - r) * Res)), x1 = Mathf.Min(w - 1, (int)((o.x + 0.5f + r) * Res));
                int y0 = Mathf.Max(0, (int)((o.y + 0.5f - r) * Res)), y1 = Mathf.Min(h - 1, (int)((o.y + 0.5f + r) * Res));
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++)
                    {
                        int i = y * w + x;
                        if (!natural[i]) continue;
                        var p = new Vector2((x + 0.5f) / Res - 0.5f, (y + 0.5f) / Res - 0.5f);
                        if ((p - o).sqrMagnitude < r * r && L.Clear(o, p)) natural[i] = false;
                    }
            }
        }

        static readonly Color32 none = new Color32(0, 0, 0, 0), deep = new Color32(38, 20, 84, 225), wave = new Color32(66, 38, 134, 232), rim = new Color32(168, 128, 255, 255),
            cloud = new Color32(38, 20, 84, 95), cloudWave = new Color32(66, 38, 134, 120); // bulutun gölgesi: altındaki zemin seçilsin

        void Paint()
        {
            float t = Time.time;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x;
                    if (!Dark(i)) { pixels[i] = none; continue; }
                    // Işıkla sınırı parlak çizgi: nereye kadar yüzülebildiği uzaktan belli olsun
                    bool edge = Lit(x - 1, y) || Lit(x + 1, y) || Lit(x, y - 1) || Lit(x, y + 1);
                    bool crest = Mathf.Sin(x * 0.35f + t * 1.6f) + Mathf.Sin(y * 0.55f + x * 0.12f - t * 1.1f) > 1.45f;
                    pixels[i] = edge ? rim : moon[i] ? (crest ? cloudWave : cloud) : crest ? wave : deep;
                }
            tex.SetPixels32(pixels);
            tex.Apply(false);
        }

        bool Lit(int x, int y) { int i = y * w + x; return x >= 0 && y >= 0 && x < w && y < h && floor[i] && !Dark(i); }

        // --- İs atma ---
        /// Hedefe doğru is atar. Duvara gelince önünde durur.
        public bool Throw(Vector2 target)
        {
            var hero = L.hero;
            if (!hasSoot || hero.Diving) return false;
            if (Soot <= 0) { Game.I.Say("İs bitti. Gerçek gölgede yüzersen dolar."); return false; }
            Soot--;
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
                if (torch != null && torch.On && Vector2.Distance(torch.LightPoint, at) < 1f) torch.Set(false);
            }
            int cx = (int)((at.x + 0.5f) * Res), cy = (int)((at.y + 0.5f) * Res), r = Mathf.CeilToInt(splatRadius * 1.2f * Res);
            float seed = Random.value * 9f;
            bool onMoon = false;
            for (int y = Mathf.Max(0, cy - r); y <= Mathf.Min(h - 1, cy + r); y++)
                for (int x = Mathf.Max(0, cx - r); x <= Mathf.Min(w - 1, cx + r); x++)
                {
                    int i = y * w + x;
                    var p = new Vector2((x + 0.5f) / Res - 0.5f, (y + 0.5f) / Res - 0.5f);
                    Vector2 d = p - at;
                    float a = Mathf.Atan2(d.y, d.x), k = d.magnitude / (splatRadius * (1f + 0.1f * Mathf.Sin(a * 5f + seed) + 0.06f * Mathf.Sin(a * 9f - seed)));
                    if (k > 1f || !floor[i] || !L.Clear(at, p)) continue;
                    if (moon[i] && L.MoonOn) { onMoon = true; continue; } // ay ışığı isi siler
                    sootUntil[i] = Mathf.Max(sootUntil[i], Time.time + splatLife - 2f * k); // kenardan içe doğru erir
                }
            if (onMoon) Game.I.Say("Ay ışığı isi siler. Orayı yürüyerek geç.");
            nextDraw = 0f;
        }

        void Update()
        {
            if (Time.timeScale == 0f) return;
            if (LightState() != lightState) { BakeShadows(); nextDraw = 0f; }
            var hero = L.hero;
            if (!hero.external)
            {
                var m = Mouse.current; var k = Keyboard.current;
                if (m != null && m.leftButton.wasPressedThisFrame) Throw(Camera.main.ScreenToWorldPoint(m.position.ReadValue()));
                if (k != null && k.fKey.wasPressedThisFrame) Throw(hero.Pos + (Vector2)hero.Facing * 3f);
            }
            Breath = Mathf.Clamp(Breath + Time.deltaTime * (hero.Diving ? -1f : breathTime / breathRefill), 0f, breathTime);
            int at = Index(hero.Pos);
            refill = hero.Diving && at >= 0 && natural[at] && Soot < maxSoot ? refill + Time.deltaTime : 0f;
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
            var style = new GUIStyle(GUI.skin.label) { fontSize = (int)(3f * u), alignment = TextAnchor.MiddleLeft };
            style.normal.textColor = Color.white;
            string dive = L.hero.Diving ? "Q: Gölgeden çık" : Dark(L.hero.Pos) ? "Q: Gölgeye dal" : "";
            GUI.Label(new Rect(3f * u, 90f * u, 40f * u, 6f * u), dive, style);
            if (!hasSoot) return;
            GUI.Label(new Rect(3f * u, 82f * u, 10f * u, 6f * u), "İs", style);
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

    /// Yerden alınan is kesesi: boyamayı açar.
    public class SootPouch : Thing
    {
        void Update()
        {
            transform.position = new Vector2(cell.x, cell.y + 0.15f + 0.07f * Mathf.Sin(Time.time * 3f));
            if (L.hero.Diving || Vector2.Distance(L.hero.Pos, cell) > 0.8f) return;
            Ink.I.hasSoot = true;
            L.hero.checkpoint = cell;
            Game.I.Say("İs kesesi! Fareyle tıkla (veya F): ışıklı yere gölge boya. Meşaleye atarsan söner.");
            L.things.Remove(this);
            Destroy(gameObject);
        }
    }
}
