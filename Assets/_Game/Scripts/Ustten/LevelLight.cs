using System.Collections.Generic;
using UnityEngine;

namespace Ustten
{
    /// Işık ve gölge. Gölgeye dalma, nöbetçinin görüşü ve ekrandaki karanlık hep bu hesabı kullanır:
    /// ekranda ışıklı görünen yer kurallarda da ışıklıdır.
    public partial class Level
    {
        /// Gölge hesabının inceliği: bir karede 8x8 nokta.
        public const int Fine = 8;
        const int Res = 4; // karanlık örtüsünün inceliği
        const byte Beam = 1, Sky = 2, Open = 3; // Open: eşyaların gölge düşürmediği açık hava (Avlu ve Surlar sahneleri)

        [Header("Ay ve bulut")]
        [Tooltip("Açık gökyüzünde eşyanın gölge boyu (kare)")] public float skyShadow = 2.6f;
        public float moonOpenTime = 5f, moonCloudTime = 4.5f;
        static readonly Vector2 toMoon = new Vector2(-0.7f, 0.714f);

        public int FineW { get; private set; }
        public int FineH { get; private set; }
        /// 1: ay açık, 0: bulut kapatmış.
        public float MoonLevel { get; private set; } = 1f;
        public bool Cloudy { get; private set; }
        public bool MoonOn { get { return Bulut.I != null ? Bulut.I.Acik : MoonLevel > 0.5f; } }
        float[] moonColumn; // Bulut sahnelerinde gölge ekranı baştan başa geçer: her sütunun parlaklığı ayrı

        /// Avlu ve surlar: acik'in true döndüğü her kare gökyüzünün altındadır. Saklanılacak yerler haritada yazar, eşyalar gölge düşürmez.
        public void AcikHava(System.Func<Vector2Int, bool> acik)
        {
            for (int x = 0; x < W; x++)
                for (int y = 0; y < H; y++)
                {
                    var c = new Vector2Int(x, y);
                    moon[x, y] = !IsWall(c) && acik(c) ? Open : (byte)0;
                }
            moonHash = -1;
        }

        /// Yüksek duvar çizimleri ışığı önlerindeki zeminden alır.
        public void YuksekDuvar()
        {
            for (int y = 0; y < th; y++)
                for (int x = 0; x < tw; x++)
                {
                    if (ground[x / Res, y / Res] != '#') continue;
                    int from = -1;
                    for (int d = 1; d <= 8 * Res && y - d >= 0 && from < 0; d++) if (ground[x / Res, (y - d) / Res] != '#') from = (y - d) * tw + x;
                    for (int d = 1; d <= 3 * Res && y + d < th && from < 0; d++) if (ground[x / Res, (y + d) / Res] != '#') from = (y + d) * tw + x;
                    if (from >= 0) lightFrom[y * tw + x] = from;
                }
        }

        bool[] floorFine, moonFine, lampFine;
        byte[] torchFine;
        readonly List<int> lampCells = new List<int>();
        Texture2D veil, moonTex;
        SpriteRenderer moonView;
        float[] glow, moonGlow, lampGlow;
        float[,] faceTop;      // önden görünen duvar yüzünün üst kenarı (0: yüz yok)
        int[] lightFrom;       // duvar yüzü ışığını hemen önündeki zeminden alır
        Color32[] pixels;
        int tw, th, moonHash;
        float nextLamp, nextMote;

        /// Bir ışığın aydınlattığı noktalar. Çevresindeki engeller değişmedikçe yeniden hesaplanmaz.
        public class Mask { public int hash; public readonly List<int> cells = new List<int>(); public readonly List<float> power = new List<float>(); }

        // --- Sorgular ---
        public int FineIndex(Vector2 p)
        {
            int x = Mathf.FloorToInt((p.x + 0.5f) * Fine), y = Mathf.FloorToInt((p.y + 0.5f) * Fine);
            return x < 0 || y < 0 || x >= FineW || y >= FineH ? -1 : y * FineW + x;
        }
        public bool FloorAt(int i) { return floorFine[i]; }
        /// Ay ışığı vuruyor: is burada tutmaz.
        public bool MoonAt(int i) { return moonFine[i] && MoonOn; }
        public bool LampAt(int i) { return lampFine[i]; }
        public bool LitAt(int i) { return torchFine[i] > 0 || MoonAt(i) || lampFine[i]; }
        public bool IsLit(Vector2 p) { int i = FineIndex(p); return i >= 0 && LitAt(i); }

        Vector2 FinePos(int x, int y) { return new Vector2((x + 0.5f) / Fine - 0.5f, (y + 0.5f) / Fine - 0.5f); }

        void BuildLight()
        {
            FineW = W * Fine; FineH = H * Fine;
            int n = FineW * FineH;
            floorFine = new bool[n]; moonFine = new bool[n]; lampFine = new bool[n]; torchFine = new byte[n];
            for (int y = 0; y < FineH; y++) for (int x = 0; x < FineW; x++) floorFine[y * FineW + x] = ground[x / Fine, y / Fine] != '#';

            tw = W * Res; th = H * Res;
            glow = new float[tw * th]; moonGlow = new float[tw * th]; lampGlow = new float[tw * th];
            pixels = new Color32[tw * th];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(6, 6, 20, (byte)(255f * darkness));
            lightFrom = new int[tw * th];
            for (int i = 0; i < lightFrom.Length; i++) lightFrom[i] = i;
            // Duvarın üstü ışık almaz, yalnız zemine bakan kenarı aydınlanır
            for (int y = 0; y < th; y++)
                for (int x = 0; x < tw; x++)
                {
                    int px = x / Res, py = y / Res, ix = x % Res, iy = y % Res;
                    if (ground[px, py] != '#') continue;
                    bool edge = ix == 0 && !IsWall(new Vector2Int(px - 1, py)) || ix == Res - 1 && !IsWall(new Vector2Int(px + 1, py)) || iy == Res - 1 && !IsWall(new Vector2Int(px, py + 1));
                    if (!edge) lightFrom[y * tw + x] = -1;
                }
            for (int cx = 0; cx < W; cx++)
                for (int cy = 1; cy < H; cy++)
                {
                    if (faceTop[cx, cy] <= 0f) continue;
                    int top = Mathf.Min(th, Mathf.RoundToInt((faceTop[cx, cy] + 0.65f) * Res)), floor = cy * Res - 1;
                    for (int y = cy * Res; y < top; y++)
                        for (int x = cx * Res; x < (cx + 1) * Res; x++) lightFrom[y * tw + x] = floor * tw + x;
                }
            veil = NewTexture(tw, th, FilterMode.Bilinear);
            Draw("Karanlik", Sprite.Create(veil, new Rect(0, 0, tw, th), Vector2.zero, Res), new Vector2(-0.5f, -0.5f), 5000, transform);
            moonTex = NewTexture(FineW, FineH, FilterMode.Point);
            moonView = Draw("Ay isigi", Sprite.Create(moonTex, new Rect(0, 0, FineW, FineH), Vector2.zero, Fine), new Vector2(-0.5f, -0.5f), -80, transform);
            moonHash = -1;
        }

        static Texture2D NewTexture(int w, int h, FilterMode f) { return new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = f, wrapMode = TextureWrapMode.Clamp }; }

        // --- Hesaplama ---
        /// Eşya yer değiştirince, meşale sönünce veya yanınca çağrılır (Refresh içinden).
        void BakeLight()
        {
            if (glow == null) return;
            System.Array.Clear(glow, 0, glow.Length);
            System.Array.Clear(torchFine, 0, torchFine.Length);
            foreach (var t in things)
            {
                var torch = t as Torch;
                if (torch == null || !torch.On) continue;
                int hash = Obstacles(torch.LightPoint, torchRadius);
                if (torch.mask == null || torch.mask.hash != hash)
                {
                    torch.mask = torch.mask ?? new Mask();
                    torch.mask.hash = hash;
                    Cast(torch.mask, torch.LightPoint, torchRadius);
                }
                for (int k = 0; k < torch.mask.cells.Count; k++)
                {
                    int i = torch.mask.cells[k], g = (i / FineW / 2) * tw + i % FineW / 2;
                    torchFine[i] = 1;
                    if (torch.mask.power[k] > glow[g]) glow[g] = torch.mask.power[k];
                }
            }
            BakeMoon();
        }

        int Obstacles(Vector2 at, float r)
        {
            int hash = 17, n = Mathf.CeilToInt(r);
            var c = Cell(at);
            for (int y = c.y - n; y <= c.y + n; y++) for (int x = c.x - n; x <= c.x + n; x++) hash = hash * 31 + (Opaque(new Vector2Int(x, y)) ? 1 : 0);
            return hash;
        }

        void Cast(Mask m, Vector2 o, float r)
        {
            m.cells.Clear(); m.power.Clear();
            int x0 = Mathf.Max(0, (int)((o.x + 0.5f - r) * Fine)), x1 = Mathf.Min(FineW - 1, (int)((o.x + 0.5f + r) * Fine));
            int y0 = Mathf.Max(0, (int)((o.y + 0.5f - r) * Fine)), y1 = Mathf.Min(FineH - 1, (int)((o.y + 0.5f + r) * Fine));
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    int i = y * FineW + x;
                    if (!floorFine[i]) continue;
                    var p = FinePos(x, y);
                    float d = Vector2.Distance(o, p);
                    if (d >= r || !Clear(o, p)) continue;
                    m.cells.Add(i);
                    m.power.Add(Mathf.Lerp(1f, 0.6f, d / r));
                }
        }

        void BakeMoon()
        {
            int hash = 17;
            foreach (var t in things) if (t.BlocksSight) hash = hash * 31 + t.cell.x * 1000 + t.cell.y;
            if (hash == moonHash) return;
            moonHash = hash;
            System.Array.Clear(moonGlow, 0, moonGlow.Length);
            var c = new Color32[FineW * FineH];
            for (int y = 0; y < FineH; y++)
                for (int x = 0; x < FineW; x++)
                {
                    int i = y * FineW + x;
                    byte kind = moon[x / Fine, y / Fine];
                    moonFine[i] = kind != 0 && floorFine[i] && (kind == Beam ? BeamReaches(new Vector2Int(x / Fine, y / Fine)) : kind == Open || SkyReaches(FinePos(x, y)));
                    if (!moonFine[i]) continue;
                    moonGlow[(y / 2) * tw + x / 2] = kind == Beam ? 0.9f : 0.72f;
                    c[i] = new Color32(166, 217, 255, (byte)(kind == Beam ? 62 : 26));
                }
            moonTex.SetPixels32(c);
            moonTex.Apply(false);
        }

        // Pencereden inen huzme yukarıdan gelir. Önüne kutu girerse altındaki bütün kareler karanlık kalır.
        bool BeamReaches(Vector2Int c)
        {
            for (; In(c) && moon[c.x, c.y] == Beam; c.y++) if (Opaque(c) && !IsWall(c)) return false;
            return true;
        }

        // Açık gökyüzünde ay sol üsttedir: duvar ve eşyalar sağ altlarına gölge düşürür.
        bool SkyReaches(Vector2 p)
        {
            var own = Cell(p);
            for (float d = 0.15f; d <= skyShadow; d += 0.15f)
            {
                var c = Cell(p + toMoon * d);
                if (c != own && Opaque(c)) return false;
            }
            return true;
        }

        // Fenerli nöbetçiler yürüdükçe önlerindeki gölgeyi siler.
        void CastLamps()
        {
            foreach (int i in lampCells) { lampFine[i] = false; lampGlow[(i / FineW / 2) * tw + i % FineW / 2] = 0f; }
            lampCells.Clear();
            foreach (var g in guards)
                if (g.lantern && g.Current != Guard.State.Sleep && (g.Pos - hero.Pos).sqrMagnitude < 400f) CastLamp(g.Pos, g.LookDir, g.viewDistance, Mathf.Cos(g.halfAngle * Mathf.Deg2Rad));
            if (boss == null) return;
            if (boss.Glow > 0f) CastLamp(boss.Pos, Vector2.up, boss.Glow, -2f);
            foreach (var f in boss.fires) CastLamp(f, Vector2.up, Boss.FireRadius, -2f);
        }

        // cos: huzmenin yarı açısı. -2 ise ışık her yana gider.
        void CastLamp(Vector2 o, Vector2 look, float r, float cos)
        {
            int x0 = Mathf.Max(0, (int)((o.x + 0.5f - r) * Fine)), x1 = Mathf.Min(FineW - 1, (int)((o.x + 0.5f + r) * Fine));
            int y0 = Mathf.Max(0, (int)((o.y + 0.5f - r) * Fine)), y1 = Mathf.Min(FineH - 1, (int)((o.y + 0.5f + r) * Fine));
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    int i = y * FineW + x;
                    if (!floorFine[i] || lampFine[i]) continue;
                    Vector2 to = FinePos(x, y) - o;
                    float d = to.magnitude;
                    // Ayağının dibi de aydınlık
                    if (d > r || (d > 0.9f && Vector2.Dot(to, look) < cos * d) || !Clear(o, o + to)) continue;
                    lampFine[i] = true;
                    lampCells.Add(i);
                    lampGlow[(y / 2) * tw + x / 2] = Mathf.Lerp(1f, 0.65f, d / r);
                }
        }

        void Update()
        {
            if (Time.timeScale == 0f) return;
            if (Time.time >= nextLamp) { nextLamp = Time.time + 0.07f; CastLamps(); }
            // Ay huzmesinde süzülen toz
            if (Time.time >= nextMote)
            {
                nextMote = Time.time + 0.06f;
                var at = hero.Pos + new Vector2(Random.Range(-11f, 11f), Random.Range(-7f, 7f));
                int f = FineIndex(at);
                if (f >= 0 && MoonAt(f)) Fx.Add(at, new Vector2(Random.Range(-0.2f, 0.25f), Random.Range(-0.35f, -0.05f)), new Color(0.8f, 0.92f, 1f, 0.55f), 0.07f, 2.2f);
            }
            if (Bulut.I != null)
            {
                MoonLevel = Bulut.I.Parlaklik(hero.Pos.x);
                moonView.color = new Color(1f, 1f, 1f, MoonLevel);
                return;
            }
            if (!clouds) return;
            Cloudy = Mathf.Repeat(Time.timeSinceLevelLoad, moonOpenTime + moonCloudTime) > moonOpenTime;
            MoonLevel = Mathf.MoveTowards(MoonLevel, Cloudy ? 0f : 1f, Time.deltaTime / 1.1f);
            moonView.color = new Color(1f, 1f, 1f, MoonLevel);
        }

        /// Kameranın gördüğü kareler. Dokular yalnız burada boyanır.
        public static RectInt Visible(int res, int w, int h)
        {
            var cam = Camera.main;
            Vector2 c = cam.transform.position;
            float hh = cam.orthographicSize / Tilt + 1.5f, hw = cam.orthographicSize * cam.aspect + 1.5f;
            int x0 = Mathf.Clamp((int)((c.x - hw + 0.5f) * res), 0, w), x1 = Mathf.Clamp((int)((c.x + hw + 0.5f) * res), 0, w);
            int y0 = Mathf.Clamp((int)((c.y - hh + 0.5f) * res), 0, h), y1 = Mathf.Clamp((int)((c.y + hh + 0.5f) * res), 0, h);
            return new RectInt(x0, y0, x1 - x0, y1 - y0);
        }

        void LateUpdate()
        {
            Vector2 h = hero.Pos + new Vector2(0f, 0.4f);
            var r = Visible(Res, tw, th);
            if (Bulut.I != null)
            {
                moonColumn = moonColumn ?? new float[tw];
                for (int x = r.xMin; x < r.xMax; x++) moonColumn[x] = Bulut.I.Parlaklik((float)x / Res);
            }
            for (int y = r.yMin; y < r.yMax; y++)
                for (int x = r.xMin; x < r.xMax; x++)
                {
                    int from = lightFrom[y * tw + x];
                    float fire = 0f, v = 0f;
                    if (from >= 0) { fire = Mathf.Max(glow[from], lampGlow[from]); v = Mathf.Max(fire, moonGlow[from] * (moonColumn != null ? moonColumn[x] : MoonLevel)); }
                    float dx = (x + 0.5f) / Res - 0.5f - h.x, dy = ((from < 0 ? y : from / tw) + 0.5f) / Res - 0.5f - h.y, dd = dx * dx + dy * dy;
                    if (dd < darkView * darkView) v = Mathf.Max(v, 0.75f * (1f - Mathf.Sqrt(dd) / darkView));
                    // Karanlığın üstüne ateş ışığının sıcak rengi biner
                    float dark = darkness * (1f - Mathf.Clamp01(v * 1.15f)), warm = 0.11f * fire * (1f - dark), a = dark + warm;
                    if (a < 0.004f) { pixels[y * tw + x] = new Color32(0, 0, 0, 0); continue; }
                    float k = warm / a;
                    pixels[y * tw + x] = new Color32((byte)(6f + 249f * k), (byte)(6f + 144f * k), (byte)(20f + 30f * k), (byte)(255f * a));
                }
            veil.SetPixels32(pixels);
            veil.Apply(false);
        }
    }
}
