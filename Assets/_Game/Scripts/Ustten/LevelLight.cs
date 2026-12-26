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
        readonly Dictionary<int, int> yanDuvar = new Dictionary<int, int>(); // önünde zemin olmayan duvar -> ışığını aldığı komşu
        float[] moonWall; // açık havadaki duvarların ay ışığı, önündeki gölgeden etkilenmez
        bool openAir;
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
            moonWall = new float[tw * th];
            for (int i = 0; i < moonWall.Length; i++)
            {
                var c = new Vector2Int(i % tw / Res, i / tw / Res);
                var on = c; // duvarın önündeki zemin çatılı bir odadaysa duvar ay ışığı almaz
                while (on.y > 0 && c.y - on.y < 8 && IsWall(on)) on.y--;
                if (IsWall(c) && acik(c) && (IsWall(on) || acik(on))) moonWall[i] = 0.6f;
            }
            foreach (var y in yanDuvar) moonWall[y.Key] = moonWall[y.Value];
            openAir = true;
            moonHash = -1;
        }

        /// Yüksek duvar çizimleri ışığı önlerindeki zeminden alır.
        public void YuksekDuvar()
        {
            var bos = new List<int>();
            for (int y = 0; y < th; y++)
                for (int x = 0; x < tw; x++)
                {
                    if (ground[x / Res, y / Res] != '#') continue;
                    int from = -1;
                    for (int d = 1; d <= 8 * Res && y - d >= 0 && from < 0; d++) if (ground[x / Res, (y - d) / Res] != '#') from = (y - d) * tw + x;
                    for (int d = 1; d <= 3 * Res && y + d < th && from < 0; d++) if (ground[x / Res, (y + d) / Res] != '#') from = (y + d) * tw + x;
                    if (from >= 0) lightFrom[y * tw + x] = from; else bos.Add(y * tw + x);
                }
            // Önünde zemin olmayan duvar sütunu (yan duvarların altı) ışığı en yakın komşu sütundan alır.
            var yok = new HashSet<int>(bos);
            foreach (int i in bos)
                for (int d = 1; d <= 4 * Res; d++)
                {
                    int x = i % tw;
                    if (x >= d && !yok.Contains(i - d) && ground[(x - d) / Res, i / tw / Res] == '#') { lightFrom[i] = lightFrom[i - d]; yanDuvar[i] = i - d; break; }
                    if (x + d < tw && !yok.Contains(i + d) && ground[(x + d) / Res, i / tw / Res] == '#') { lightFrom[i] = lightFrom[i + d]; yanDuvar[i] = i + d; break; }
                }
        }

        bool[] floorFine, moonFine, lampFine;
        byte[] torchFine;
        readonly List<int> lampCells = new List<int>();
        Texture2D lightTex, moonTex;
        readonly List<SpriteRenderer> beams = new List<SpriteRenderer>();
        static Color BeamColor(float level) { return new Color(0.35f, 0.6f, 1f, 0.09f * level); }
        SpriteRenderer moonView;
        float[] glow, moonGlow, lampGlow;
        float[] near, wallGlow; // ateşe yakınlık (gölgeyi ısıtır), meşalenin duvardaki ışığı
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
        /// Ay ışığında duran karakterin gölgesi nereye düşer, ne kadar koyu (0 = ay yok).
        public float MoonShadow(Vector2 at, out Vector2 dir)
        {
            dir = Vector2.zero;
            int i = FineIndex(at);
            if (i < 0 || !moonFine[i]) return 0f;
            var c = Cell(at);
            dir = moon[c.x, c.y] == Beam ? new Vector2(0.05f, -0.7f) : -toMoon * 0.85f;
            return MoonLevel * 0.95f;
        }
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
            glow = new float[tw * th]; moonGlow = new float[tw * th]; lampGlow = new float[tw * th]; near = new float[tw * th]; wallGlow = new float[tw * th];
            pixels = new Color32[tw * th];
            lightFrom = new int[tw * th];
            for (int i = 0; i < lightFrom.Length; i++) lightFrom[i] = i;
            // Duvarın üstü ışık almaz, yalnız zemine bakan kenar taşları en yakın zeminin ışığını alır
            for (int y = 0; y < th; y++)
                for (int x = 0; x < tw; x++)
                {
                    int px = x / Res, py = y / Res;
                    if (ground[px, py] != '#') continue;
                    int best = 99, from = -1;
                    for (int dx = -1; dx <= 1; dx++)
                        for (int dy = 0; dy <= 1; dy++)
                        {
                            if (IsWall(new Vector2Int(px + dx, py + dy))) continue;
                            int fx = Mathf.Clamp(x, (px + dx) * Res, (px + dx) * Res + Res - 1), fy = Mathf.Clamp(y, (py + dy) * Res, (py + dy) * Res + Res - 1), d = Mathf.Max(Mathf.Abs(fx - x), Mathf.Abs(fy - y));
                            if (d <= (dy == 1 ? 3 : 2) && d < best) { best = d; from = fy * tw + fx; }
                        }
                    lightFrom[y * tw + x] = from;
                }
            for (int cx = 0; cx < W; cx++)
                for (int cy = 1; cy < H; cy++)
                {
                    if (faceTop[cx, cy] <= 0f) continue;
                    int top = Mathf.Min(th, Mathf.RoundToInt((faceTop[cx, cy] + 0.5f + CapH) * Res)), floor = cy * Res - 1;
                    for (int y = cy * Res; y < top; y++)
                        for (int x = Mathf.Max(0, cx * Res - 2); x < Mathf.Min(tw, (cx + 1) * Res + 2); x++)
                        {
                            // Yüzün iki yanındaki kapatma taşları da aynı ışığı alır
                            if (x / Res != cx && (faceTop[x / Res, cy] > 0f || !IsWall(new Vector2Int(x / Res, cy)))) continue;
                            lightFrom[y * tw + x] = floor * tw + Mathf.Clamp(x, cx * Res, (cx + 1) * Res - 1);
                        }
                }
            lightTex = new Texture2D(tw, th, TextureFormat.RGBA32, false, true) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            Shader.SetGlobalTexture("_IsikTex", lightTex);
            Shader.SetGlobalVector("_IsikBoy", new Vector4(W, H, 1f / W, 1f / H));
            moonTex = NewTexture(FineW, FineH, FilterMode.Point);
            moonView = Draw("Ay isigi", Sprite.Create(moonTex, new Rect(0, 0, FineW, FineH), Vector2.zero, Fine), new Vector2(-0.5f, -0.5f), -80, transform);
            moonView.sharedMaterial = Art.Plain;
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
            System.Array.Clear(near, 0, near.Length); System.Array.Clear(wallGlow, 0, wallGlow.Length);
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
                Spread(torch);
            }
            BakeMoon();
        }

        // Yalnız görünüş: ateşin çevresini ısıtması ve duvarda bıraktığı ışık yuvarlağı.
        void Spread(Torch torch)
        {
            float r = torchRadius * 1.45f;
            Vector2 at = torch.LightPoint, flame = new Vector2(torch.cell.x, torch.cell.y + 0.6f);
            int x0 = Mathf.Max(0, (int)((at.x - r) * Res)), x1 = Mathf.Min(tw - 1, (int)((at.x + r + 1f) * Res)), y0 = Mathf.Max(0, (int)((at.y - r) * Res)), y1 = Mathf.Min(th - 1, (int)((at.y + r + 1f) * Res));
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    int i = y * tw + x;
                    var p = new Vector2((x + 0.5f) / Res - 0.5f, (y + 0.5f) / Res - 0.5f);
                    near[i] = Mathf.Min(1f, near[i] + Mathf.Pow(Mathf.Clamp01(1f - Vector2.Distance(p, at) / r), 1.2f));
                    if (torch.big || lightFrom[i] < 0 || lightFrom[i] == i) continue;
                    wallGlow[i] = Mathf.Max(wallGlow[i], Mathf.Pow(Mathf.Clamp01(1f - new Vector2(p.x - flame.x, (p.y - flame.y) * Tilt).magnitude / 4.2f), 1.15f) * 1.15f);
                }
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
                    m.power.Add(0.32f + 0.72f * Mathf.Pow(1f - d / r, 1.15f));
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
                    byte kind = openAir ? Wavy(FinePos(x, y)) : moon[x / Fine, y / Fine];
                    moonFine[i] = kind != 0 && floorFine[i] && (kind == Beam ? BeamReaches(new Vector2Int(x / Fine, y / Fine)) : kind == Open || SkyReaches(FinePos(x, y)));
                    if (!moonFine[i]) continue;
                    moonGlow[(y / 2) * tw + x / 2] = kind == Beam ? 0.9f : 0.72f;
                    c[i] = new Color32(166, 217, 255, (byte)(kind == Beam ? 34 : 8));
                }
            moonTex.SetPixels32(c);
            moonTex.Apply(false);
        }

        // Açık havadaki gölgelerin kenarı dalgalıdır, kare kare görünmez.
        byte Wavy(Vector2 p)
        {
            Vector2Int own = Cell(p), c = Cell(p + new Vector2(Mathf.PerlinNoise(p.x * 0.8f + 7f, p.y * 1.7f) - 0.5f, Mathf.PerlinNoise(p.x * 1.7f, p.y * 0.8f + 31f) - 0.5f) * 0.95f);
            return IsWall(c) ? moon[own.x, own.y] : moon[c.x, c.y];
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
                    lampGlow[(y / 2) * tw + x / 2] = Mathf.Lerp(0.95f, 0.5f, d / r);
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
            foreach (var b in beams) b.color = BeamColor(MoonLevel);
            ShadeMoonlit();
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
            float flicker = 1f + 0.05f * (Mathf.PerlinNoise(Time.time * 6f, 0.3f) - 0.5f), dim = Mathf.Lerp(0.62f, 0.27f, darkness);
            Color32 none = new Color32((byte)(dim * Scale), (byte)(dim * Scale), (byte)(dim * 1.2f * Scale), 0);
            var r = Visible(Res, tw, th);
            if (Bulut.I != null)
            {
                moonColumn = moonColumn ?? new float[tw];
                for (int x = r.xMin; x < r.xMax; x++) moonColumn[x] = Bulut.I.Parlaklik((float)x / Res);
            }
            for (int y = r.yMin; y < r.yMax; y++)
                for (int x = r.xMin; x < r.xMax; x++)
                {
                    int i = y * tw + x, from = lightFrom[i];
                    float dx = (x + 0.5f) / Res - 0.5f - h.x, dy = (y + 0.5f) / Res - 0.5f - h.y, dd = dx * dx + dy * dy;
                    float own = dd < darkView * darkView ? 0.24f * (1f - Mathf.Sqrt(dd) / darkView) : 0f; // Joscelin'in çevresi hep biraz seçilir
                    if (from < 0) { pixels[i] = none; continue; }
                    float fire = Mathf.Max(glow[from], lampGlow[from]);
                    if (from != i) fire = Mathf.Max(fire * 0.62f, wallGlow[i]);
                    fire *= 1.3f * flicker;
                    float cool = (from != i && moonWall != null ? moonWall[i] : moonGlow[from]) * (moonColumn != null ? moonColumn[x] : MoonLevel) * 1.25f, warm = near[from] * 0.16f;
                    float red = dim * 1.02f + own + fire + cool * 0.52f + warm, green = dim + own + fire * 0.80f + cool * 0.70f + warm * 0.80f, blue = dim * 1.28f + own + fire * 0.56f + cool + warm * 0.56f;
                    pixels[i] = new Color32((byte)Mathf.Min(255f, red * Scale), (byte)Mathf.Min(255f, green * Scale), (byte)Mathf.Min(255f, blue * Scale), (byte)(255f * near[i]));
                }
            lightTex.SetPixels32(pixels);
            lightTex.Apply(false);
            Shader.SetGlobalVector("_Joscelin", h);
        }
        const float Scale = 255f / 2.4f; // Isikli.shader aynı sayıyla geri açar
    }
}
