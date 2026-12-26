using System.Collections.Generic;
using UnityEngine;

namespace Ustten
{
    /// Haritayı metin dosyasından kurar (Levels/zindan.txt). Duvar, zemin, ışık, görüş ve yol bulma buradan sorulur.
    /// Harf listesi Levels/OKUBENI.md dosyasında.
    public class Level : MonoBehaviour
    {
        public static Level I { get; private set; }
        public TextAsset map;
        [Range(0f, 1f), Tooltip("Karanlık yerlerin koyuluğu")] public float darkness = 0.8f;
        [Tooltip("Meşalenin aydınlattığı uzaklık (kare)")] public float torchRadius = 5.2f;
        [Tooltip("Karanlıkta Joscelin'in çevresinde görülen uzaklık")] public float darkView = 4f;

        public int W { get; private set; }
        public int H { get; private set; }
        public readonly List<Thing> things = new List<Thing>();
        public readonly List<Guard> guards = new List<Guard>();
        public Hero hero;

        char[,] ground;            // '#' duvar, '.' taş, ',' saman, '~' su, ';' çömlek
        bool[,] moon, sky, solid, opaque; // moon: ay ışığı düşen kare. sky: ayla birlikte aydınlanan görüntü (duvarlar da)
        float moonMin, moonMax = 0.85f;     // bulutta ve ay açıkken görüntünün aydınlığı
        readonly HashSet<Vector2Int> checkpoints = new HashSet<Vector2Int>();

        void Awake() { I = this; Build(); }

        public static Vector2Int Cell(Vector2 p) { return new Vector2Int(Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y)); }
        public bool In(Vector2Int c) { return c.x >= 0 && c.y >= 0 && c.x < W && c.y < H; }
        public bool IsWall(Vector2Int c) { return !In(c) || ground[c.x, c.y] == '#'; }
        public char Ground(Vector2Int c) { return In(c) ? ground[c.x, c.y] : '#'; }
        public bool Solid(Vector2Int c) { return !In(c) || solid[c.x, c.y]; }
        public bool Opaque(Vector2Int c) { return !In(c) || opaque[c.x, c.y]; }
        /// Bu kareye ay ışığı düşebilir mi? Bulut varken de true döner, o an aydınlık mı diye MoonOn'a bakılır.
        public bool Moonlit(Vector2Int c) { return In(c) && moon[c.x, c.y]; }
        public bool MoonOn { get { return Bulut.I == null || Bulut.I.Acik; } }

        /// Avlu ve surlar: acik'in true döndüğü her kare gökyüzünün altındadır.
        public void AcikHava(System.Func<Vector2Int, bool> acik)
        {
            moonMin = 0.2f; moonMax = 0.62f;
            for (int x = 0; x < W; x++)
                for (int y = 0; y < H; y++)
                {
                    var c = new Vector2Int(x, y);
                    sky[x, y] = acik(c);
                    moon[x, y] = sky[x, y] && !IsWall(c);
                }
        }

        public bool IsCheckpoint(Vector2Int c) { return checkpoints.Contains(c); }
        public Thing At(Vector2Int c) { foreach (var t in things) if (t.cell == c) return t; return null; }
        public T Find<T>() where T : Thing { foreach (var t in things) if (t is T) return (T)t; return null; }

        /// Aynı satır veya sütunda durdukça sprite'lar ayak hizasına göre sıralanır: aşağıdaki öndedir.
        public static int Order(float y) { return Mathf.RoundToInt(-y * 20f) + 2000; }

        public static SpriteRenderer Draw(string name, Sprite s, Vector2 pos, int order, Transform parent)
        {
            var g = new GameObject(name);
            g.transform.SetParent(parent, false);
            g.transform.position = pos;
            var r = g.AddComponent<SpriteRenderer>();
            r.sprite = s;
            r.sortingOrder = order;
            return r;
        }

        T Add<T>(string name, Sprite s, Vector2Int c, int order) where T : Thing
        {
            var r = Draw(name, s, c, order, transform);
            var t = r.gameObject.AddComponent<T>();
            t.cell = c;
            t.view = r;
            things.Add(t);
            return t;
        }

        void Build()
        {
            var rows = new List<string>();
            var patrols = new List<string>();
            foreach (var raw in map.text.Replace("\r", "").Split('\n'))
            {
                if (raw.StartsWith("nobetci")) patrols.Add(raw.Substring(7).Trim());
                else if (raw.Length > 0 && !raw.StartsWith("//")) rows.Add(raw);
            }
            H = rows.Count;
            foreach (var r in rows) W = Mathf.Max(W, r.Length);
            ground = new char[W, H]; moon = new bool[W, H]; sky = new bool[W, H]; solid = new bool[W, H]; opaque = new bool[W, H];

            const string onWall = "#Tqrvy";
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    char ch = x < rows[H - 1 - y].Length ? rows[H - 1 - y][x] : '#';
                    ground[x, y] = onWall.IndexOf(ch) >= 0 ? '#' : ch == ',' || ch == '~' || ch == ';' ? ch : '.';
                }
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    char ch = x < rows[H - 1 - y].Length ? rows[H - 1 - y][x] : '#';
                    var c = new Vector2Int(x, y);
                    // Eşyanın altındaki zemin, solundaki zeminle aynı olsun
                    if ("Kma".IndexOf(ch) >= 0 && x > 0 && ground[x - 1, y] != '#') ground[x, y] = ground[x - 1, y];
                    if (ground[x, y] == '#') DrawWall(c); else Draw("Zemin", Art.Floor(ground[x, y], x * 7 + y * 3), c, -100, transform);
                    Place(ch, c);
                }
            foreach (var p in patrols) AddGuard(p);
            BuildLight();
            Refresh();
        }

        void DrawWall(Vector2Int c)
        {
            bool front = c.y > 0 && ground[c.x, c.y - 1] != '#';
            Draw("Duvar", front ? Art.WallFace(c.x * 5 + c.y) : Art.WallTop, c, front ? -90 : Order(c.y - 0.5f), transform);
        }

        void Place(char ch, Vector2Int c)
        {
            int obj = Order(c.y);
            switch (ch)
            {
                case '*':
                    moon[c.x, c.y] = sky[c.x, c.y] = true;
                    Draw("Ay isigi", Art.White, c, -80, transform).color = new Color(0.65f, 0.85f, 1f, 0.16f);
                    break;
                case 'J':
                    var hr = Draw("Joscelin", Art.Hero(0, 0), c, obj, transform);
                    hero = hr.gameObject.AddComponent<Hero>();
                    hero.view = hr;
                    break;
                case 'K': Add<Crate>("Kutu", Art.Crate, c, obj); break;
                case 'T': Add<Torch>("Mesale", Art.Torch(true, 0), c, -70); break;
                case 'P': Add<Plate>("Plaka", Art.Plate(false), c, -75); break;
                case 'g': AddGate(c, 0, false); break;
                case '1': AddGate(c, 1, true); break;
                case '2': AddGate(c, 2, false); break;
                case '3': AddGate(c, 3, true); break;
                case 'x': AddGate(c, 4, false); break;
                case 'A': AddWheel(c, 1 | 2, true); break;
                case 'B': AddWheel(c, 2 | 4, true); break;
                case 'C': AddWheel(c, 1 | 2 | 4, false); break;
                case 'D': Add<IronDoor>("Demir kapi", Art.DoorClosed, c, obj); break;
                case 'a': AddPickup(c, Pickup.Kind.Handle, Art.Handle); break;
                case 'i': AddPickup(c, Pickup.Kind.IronKey, Art.IronKey); break;
                case 't': AddPickup(c, Pickup.Kind.Jug, Art.Jug); break;
                case 'm': AddPickup(c, Pickup.Kind.Seal, Art.Seal); break;
                case '0': AddSymbolPlate(c, 0); break;
                case '5': AddSymbolPlate(c, 1); break;
                case '6': AddSymbolPlate(c, 2); break;
                case '7': AddSymbolPlate(c, 3); break;
                case 'q': AddClue(c, 2, 1, true); break;
                case 'r': AddClue(c, 0, 2, false); break;
                case 'v': AddClue(c, 3, 3, true); break;
                case 'y': AddClue(c, 1, 4, false); break;
                case 'c': checkpoints.Add(c); break;
                case 'E': Draw("Basamak", Art.Stairs, c, -85, transform); Add<Exit>("Cikis", null, c, -84); break;
            }
        }

        void AddGate(Vector2Int c, int group, bool open) { var g = Add<Gate>("Parmaklik " + group, Art.Bars(open), c, Order(c.y)); g.group = group; g.SetNow(open); }
        void AddWheel(Vector2Int c, int gates, bool handle) { var w = Add<Wheel>("Cark", Art.Wheel(handle, gates), c, Order(c.y)); w.gates = gates; w.hasHandle = handle; }
        void AddPickup(Vector2Int c, Pickup.Kind k, Sprite s) { Add<Pickup>("Esya " + k, s, c, Order(c.y)).kind = k; }
        void AddSymbolPlate(Vector2Int c, int k) { var p = Add<SymbolPlate>("Sembol plakasi", Art.Plate(false), c, -75); p.symbol = k; p.icon = Draw("Sembol", Art.Symbol(k), c, -74, p.transform); }

        void AddClue(Vector2Int c, int symbol, int notches, bool onlyDark)
        {
            var clue = Add<Clue>("Ipucu", Art.Symbol(symbol), c, -70);
            clue.transform.position = new Vector2(c.x, c.y + 0.12f);
            clue.symbol = symbol; clue.notches = notches; clue.onlyDark = onlyDark;
            for (int i = 0; i < notches; i++)
            {
                var n = Draw("Centik", Art.White, new Vector2(c.x + (i - (notches - 1) * 0.5f) * 0.19f, c.y - 0.34f), -70, clue.transform);
                n.transform.localScale = new Vector3(0.08f, 0.2f, 1f);
                clue.marks.Add(n);
            }
        }

        void AddGuard(string text)
        {
            var pts = new List<Vector2Int>();
            foreach (var p in text.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries))
            {
                var a = p.Split(',');
                pts.Add(new Vector2Int(int.Parse(a[0]), H - 1 - int.Parse(a[1]))); // dosyada satırlar yukarıdan sayılır
            }
            var r = Draw("Nobetci", Art.Guard(0, 0), pts[0], Order(pts[0].y), transform);
            var g = r.gameObject.AddComponent<Guard>();
            g.view = r;
            g.patrol = pts.ToArray();
            guards.Add(g);
        }

        // --- Engeller ve görüş ---
        /// Bir eşya yer veya durum değiştirince çağrılır.
        public void Refresh()
        {
            for (int x = 0; x < W; x++) for (int y = 0; y < H; y++) solid[x, y] = opaque[x, y] = ground[x, y] == '#';
            foreach (var t in things)
            {
                if (t.Blocks) solid[t.cell.x, t.cell.y] = true;
                if (t.BlocksSight) opaque[t.cell.x, t.cell.y] = true;
            }
            BakeLight();
        }

        /// İki nokta arasında duvar, kapalı kapı veya kutu yok mu? Son karenin kendisi engel sayılmaz.
        public bool Clear(Vector2 a, Vector2 b)
        {
            Vector2Int from = Cell(a), to = Cell(b);
            float d = Vector2.Distance(a, b);
            int n = Mathf.CeilToInt(d / 0.15f);
            for (int i = 1; i < n; i++)
            {
                var c = Cell(Vector2.Lerp(a, b, (float)i / n));
                if (c != from && c != to && Opaque(c)) return false;
            }
            return true;
        }

        public bool IsLit(Vector2 p)
        {
            var c = Cell(p);
            if (Moonlit(c) && MoonOn) return true;
            foreach (var t in things)
            {
                var torch = t as Torch;
                if (torch == null || !torch.On) continue;
                if (Vector2.Distance(torch.LightPoint, p) < torchRadius && Clear(torch.LightPoint, p)) return true;
            }
            return false;
        }

        // --- Yol bulma (nöbetçiler) ---
        static readonly Vector2Int[] dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

        /// Hedefe giden kareler. Hedefe ulaşılamıyorsa ona en yakın kareye gider.
        public List<Vector2Int> Path(Vector2Int from, Vector2Int to)
        {
            var came = new Dictionary<Vector2Int, Vector2Int> { { from, from } };
            var q = new Queue<Vector2Int>();
            q.Enqueue(from);
            var best = from;
            while (q.Count > 0)
            {
                var c = q.Dequeue();
                if ((c - to).sqrMagnitude < (best - to).sqrMagnitude) best = c;
                if (c == to) break;
                foreach (var d in dirs)
                {
                    var n = c + d;
                    if (came.ContainsKey(n) || Solid(n)) continue;
                    came[n] = c;
                    q.Enqueue(n);
                }
            }
            var path = new List<Vector2Int>();
            for (var c = best; c != from; c = came[c]) path.Add(c);
            path.Reverse();
            return path;
        }

        // --- Işık haritası: karanlık yerler tek bir örtüyle koyulaştırılır ---
        const int Res = 4;
        Texture2D veil;
        float[] glow, moonAt;
        Color32[] pixels;
        int tw, th;

        void BuildLight()
        {
            tw = W * Res; th = H * Res;
            glow = new float[tw * th];
            moonAt = new float[tw];
            pixels = new Color32[tw * th];
            veil = new Texture2D(tw, th, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            Draw("Karanlik", Sprite.Create(veil, new Rect(0, 0, tw, th), Vector2.zero, Res), new Vector2(-0.5f, -0.5f), 5000, transform);
        }

        Vector2 TexelPos(int x, int y) { return new Vector2((x + 0.5f) / Res - 0.5f, (y + 0.5f) / Res - 0.5f); }

        void BakeLight()
        {
            if (glow == null) return;
            System.Array.Clear(glow, 0, glow.Length);
            foreach (var t in things)
            {
                var torch = t as Torch;
                if (torch == null || !torch.On) continue;
                Vector2 o = torch.LightPoint;
                int r = Mathf.CeilToInt(torchRadius * Res), cx = Mathf.RoundToInt((o.x + 0.5f) * Res), cy = Mathf.RoundToInt((o.y + 0.5f) * Res);
                for (int y = Mathf.Max(0, cy - r); y < Mathf.Min(th, cy + r); y++)
                    for (int x = Mathf.Max(0, cx - r); x < Mathf.Min(tw, cx + r); x++)
                    {
                        Vector2 p = TexelPos(x, y);
                        float d = Vector2.Distance(o, p);
                        if (d >= torchRadius || !Clear(o, p)) continue;
                        float v = Mathf.Lerp(1f, 0.55f, d / torchRadius);
                        if (v > glow[y * tw + x]) glow[y * tw + x] = v;
                    }
            }
        }

        void LateUpdate()
        {
            Vector2 h = hero.Pos + new Vector2(0f, 0.4f);
            for (int x = 0; x < tw; x++) moonAt[x] = Mathf.Lerp(moonMin, moonMax, Bulut.I != null ? Bulut.I.Parlaklik((float)x / Res) : 1f);
            for (int y = 0; y < th; y++)
                for (int x = 0; x < tw; x++)
                {
                    float v = glow[y * tw + x];
                    if (sky[x / Res, y / Res] && moonAt[x] > v) v = moonAt[x];
                    float dx = (x + 0.5f) / Res - 0.5f - h.x, dy = (y + 0.5f) / Res - 0.5f - h.y, dd = dx * dx + dy * dy;
                    if (dd < darkView * darkView) v = Mathf.Max(v, 0.75f * (1f - Mathf.Sqrt(dd) / darkView));
                    pixels[y * tw + x] = new Color32(6, 6, 20, (byte)(255f * darkness * (1f - Mathf.Clamp01(v * 1.15f))));
                }
            veil.SetPixels32(pixels);
            veil.Apply(false);
        }
    }
}
