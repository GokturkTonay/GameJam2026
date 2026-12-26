using System.Collections.Generic;
using UnityEngine;

namespace Ustten
{
    /// Haritayı metin dosyasından kurar (Levels klasörü). Duvar, zemin, görüş ve yol bulma buradan sorulur. Işık LevelLight.cs içinde.
    /// Harf listesi Levels/OKUBENI.md dosyasında.
    public partial class Level : MonoBehaviour
    {
        public static Level I { get; private set; }
        public TextAsset map;
        [Tooltip("Bölge başlayınca çıkan yazı")] public string intro = "";
        [Tooltip("Bitiş ekranı")] public string winTitle = "Zindandan çıktın!";
        [Tooltip("Boşsa oyun burada biter")] public string nextScene = "";
        public string nextTitle = "Kale içi";

        /// Zeminin dikey basıklığı. Dik duran her şey 1/Tilt kadar uzatılır (Stand).
        public const float Tilt = 0.8f;
        public static void Stand(Transform t) { t.localScale = new Vector3(t.localScale.x, 1f / Tilt, 1f); }
        [Range(0f, 1f), Tooltip("Karanlık yerlerin koyuluğu")] public float darkness = 0.8f;
        [Tooltip("Meşalenin aydınlattığı uzaklık (kare)")] public float torchRadius = 5.2f;
        [Tooltip("Karanlıkta Joscelin'in çevresinde görülen uzaklık")] public float darkView = 4f;

        public int W { get; private set; }
        public int H { get; private set; }
        public readonly List<Thing> things = new List<Thing>();
        public readonly List<Guard> guards = new List<Guard>();
        public Hero hero;

        char[,] ground;            // '#' duvar, '.' taş, ',' saman, '~' su, ';' çömlek
        bool[,] solid, opaque;
        byte[,] moon;              // 0 yok, Beam pencere huzmesi, Sky açık gökyüzü
        bool clouds;
        /// 1 zindan, 2 kale içi, 3 surlar
        public int Region { get; private set; } = 1;
        /// Haritanın yalnız kare satırları, yukarıdan aşağı.
        public readonly List<string> rows = new List<string>();
        class Note { public Vector2 at; public float r; public string text; }
        readonly List<Note> notes = new List<Note>();
        char[,] floorArt;          // 't' toprak, 'k' karışık, 's' saman, 'm' mavi taş: yalnız görünüş, ses taş gibidir
        readonly HashSet<Vector2Int> checkpoints = new HashSet<Vector2Int>();

        void Awake()
        {
            I = this;
            Build();
            if (FindFirstObjectByType<Ink>() == null) gameObject.AddComponent<Ink>().hasSoot = Region > 1; // is kesesi zindanda bulunur
        }

        public static Vector2Int Cell(Vector2 p) { return new Vector2Int(Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y)); }
        public bool In(Vector2Int c) { return c.x >= 0 && c.y >= 0 && c.x < W && c.y < H; }
        public bool IsWall(Vector2Int c) { return !In(c) || ground[c.x, c.y] == '#'; }
        public char Ground(Vector2Int c) { return In(c) ? ground[c.x, c.y] : '#'; }
        public bool Solid(Vector2Int c) { return !In(c) || solid[c.x, c.y]; }
        public bool Opaque(Vector2Int c) { return !In(c) || opaque[c.x, c.y]; }
        /// Bu kareye ay ışığı düşebilir mi? Bulut varken de true döner, o an aydınlık mı diye MoonOn'a bakılır.
        public bool Moonlit(Vector2Int c) { return In(c) && moon[c.x, c.y] != 0; }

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
            var orders = new List<string>();
            foreach (var raw in map.text.Replace("\r", "").Split('\n'))
                if (raw.StartsWith("#")) rows.Add(raw);
                else if (raw.Trim().Length > 0 && !raw.StartsWith("//")) orders.Add(raw.Trim());
            H = rows.Count;
            foreach (var r in rows) W = Mathf.Max(W, r.Length);
            faceTop = new float[W, H]; ground = new char[W, H]; moon = new byte[W, H]; solid = new bool[W, H]; opaque = new bool[W, H]; floorArt = new char[W, H];
            foreach (var o in orders) Before(o.Split(' '));

            const string onWall = "#Tqrvyw";
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    char ch = x < rows[H - 1 - y].Length ? rows[H - 1 - y][x] : '#';
                    ground[x, y] = onWall.IndexOf(ch) >= 0 ? '#' : floorArt[x, y] == '~' ? '~' : ch == ',' || ch == '~' || ch == ';' ? ch : '.';
                }
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    char ch = x < rows[H - 1 - y].Length ? rows[H - 1 - y][x] : '#';
                    var c = new Vector2Int(x, y);
                    // Eşyanın altındaki zemin, solundaki zeminle aynı olsun
                    if ("KmaboYuZ".IndexOf(ch) >= 0 && x > 0 && ground[x - 1, y] != '#') ground[x, y] = ground[x - 1, y];
                    if (ground[x, y] == '#') DrawWall(c); else if (ground[x, y] == ';') Draw("Zemin alti", Art.GroundAt(floorArt[x, y], c) ?? Art.Floor('.', x * 7 + y * 3), c, -103, transform);
                    if (ground[x, y] != '#') Draw("Zemin", (ground[x, y] == '.' ? Art.GroundAt(floorArt[x, y], c) : null) ?? Art.Floor(ground[x, y], x * 7 + y * 3), c, ground[x, y] == ';' ? -100 : -103, transform);
                    Place(ch, c);
                }
            foreach (var o in orders) After(o.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries), o);
            Scatter();
            BuildLight();
            Refresh();
        }

        // --- Haritanın altındaki emir satırları (OKUBENI.md) ---
        Vector2Int Pt(string s) { var a = s.Split(','); return new Vector2Int(int.Parse(a[0]), H - 1 - int.Parse(a[1])); }

        void Fill(string from, string to, System.Action<int, int> f)
        {
            Vector2Int a = Pt(from), b = Pt(to);
            for (int x = Mathf.Min(a.x, b.x); x <= Mathf.Max(a.x, b.x); x++) for (int y = Mathf.Min(a.y, b.y); y <= Mathf.Max(a.y, b.y); y++) if (In(new Vector2Int(x, y))) f(x, y);
        }

        // Zemin çizilmeden önce bilinmesi gerekenler
        void Before(string[] w)
        {
            switch (w[0])
            {
                case "bolge": Region = int.Parse(w[1]); break;
                case "bulut": clouds = true; break;
                case "ay": Fill(w[1], w[2], (x, y) => moon[x, y] = Beam); break;
                case "gok": Fill(w[1], w[2], (x, y) => moon[x, y] = Sky); break;
                case "su": Fill(w[1], w[2], (x, y) => floorArt[x, y] = '~'); break;
                case "zemin": Fill(w[2], w[3], (x, y) => floorArt[x, y] = w[1][0]); break;
            }
        }

        void After(string[] w, string line)
        {
            switch (w[0])
            {
                case "nobetci": AddGuard(line.Substring(7), false, false); break;
                case "fenerli": AddGuard(line.Substring(7), false, true); break;
                case "uyuyan": AddGuard(line.Substring(6), true, false); break;
                case "boss": AddBoss(int.Parse(w[1]), Pt(w[2]), Pt(w[3]), Pt(w[4])); break;
                case "engel": AddProp(w[1], Pt(w[2]), w.Length > 3 ? w[3] : "1x1"); break;
                case "hali": Draw(w[1], Art.Named(w[1]), Pt(w[2]), -102, transform); break;
                case "sus": AddDecor(w[1], Pt(w[2])); break;
                case "sonkapi": AddFinalDoor(Pt(w[1])); break;
                case "yazi": notes.Add(new Note { at = Pt(w[1]), r = float.Parse(w[2], System.Globalization.CultureInfo.InvariantCulture), text = string.Join(" ", w, 3, w.Length - 3) }); break;
            }
        }

        /// Yolu, ışığı ve görüşü kesen büyük eşya. Verilen köşeden sağa ve aşağı genişler.
        void AddProp(string art, Vector2Int c, string size)
        {
            var s = size.Split('x');
            int w = int.Parse(s[0]), h = int.Parse(s[1]);
            for (int x = 0; x < w; x++) for (int y = 0; y < h; y++) Add<Load>("Engel", null, new Vector2Int(c.x + x, c.y - y), 0);
            int bottom = c.y - h + 1;
            var v = Draw(art, Art.Named(art), new Vector2(c.x + (w - 1) * 0.5f, (c.y + bottom) * 0.5f), Order(bottom), transform);
            Stand(v.transform);
        }

        SpriteRenderer AddDecor(string art, Vector2Int c)
        {
            bool wall = IsWall(c);
            var v = Draw(art, Art.Named(art), new Vector2(c.x, c.y + (wall ? 0f : -0.4f)), wall ? Order(c.y - 0.5f) + 1 : -70, transform);
            Stand(v.transform);
            return v;
        }

        [System.NonSerialized] public Boss boss;
        void AddBoss(int kind, Vector2Int c, Vector2Int a, Vector2Int b)
        {
            var r = Draw("Boss", Art.Guard(0, 0), c, Order(c.y), transform);
            boss = r.gameObject.AddComponent<Boss>();
            boss.kind = kind; boss.home = c; boss.view = r;
            boss.arena = new RectInt(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Abs(a.x - b.x) + 1, Mathf.Abs(a.y - b.y) + 1);
        }

        void AddFinalDoor(Vector2Int c)
        {
            var v = Draw("Son kapi", Art.Named("son_kapi_kilitli") ?? Art.Named("kale_kapi_0"), new Vector2(c.x + 0.5f, c.y - 0.5f), Order(c.y - 0.5f) + 3, transform);
            Stand(v.transform);
            for (int i = 0; i < 2; i++) Add<FinalDoor>("Son kapi", null, c + new Vector2Int(i, 0), 0).gate = v;
        }

        // Boş duran duvar ve köşelere küçük ayrıntılar. Aynı harita hep aynı görünür.
        void Scatter()
        {
            string[] low = { "kemik", "moloz", "kafatasi", "moloz" }, high = { "yosun_1", "yosun_2", "catlak_1", "catlak_2", "islak_iz", "zincir", "kok", "kelepce" };
            for (int x = 1; x < W - 1; x++)
                for (int y = 1; y < H - 1; y++)
                {
                    var c = new Vector2Int(x, y);
                    float r = Mathf.Repeat(Mathf.Sin(x * 127.1f + y * 311.7f) * 43758.55f, 1f), pick = Mathf.Repeat(r * 977f, 1f);
                    if (At(c) != null || moon[x, y] == Sky || floorArt[x, y] == 'm' || floorArt[x, y - 1] == 'm') continue;
                    if (IsWall(c)) { if (faceTop[x, y] > 0f && r < 0.17f && !IsWall(c + Vector2Int.down)) AddDecor(high[(int)(pick * high.Length)], c).color = new Color(0.8f, 0.8f, 0.8f); continue; }
                    bool corner = IsWall(c + Vector2Int.left) || IsWall(c + Vector2Int.right);
                    if (corner && ground[x, y] == '.' && r < 0.1f && Region < 3) AddDecor(low[(int)(pick * low.Length)], c).color = new Color(0.62f, 0.6f, 0.62f);
                }
        }

        void DrawWall(Vector2Int c)
        {
            int order = Order(c.y - 0.5f);
            Draw("Duvar ustu", Art.WallTop, c, order - 1, transform);
            if (c.y == 0 || ground[c.x, c.y - 1] == '#') { Rim(c, order); return; }

            // Önden görünen yüz: arkasında yer varsa iki kare yüksek, ince duvarda bir kare.
            bool tall = c.y + 1 < H && ground[c.x, c.y + 1] == '#';
            bool inner = tall && floorArt[c.x, c.y - 1] == 'm' && c.y + 3 < H && ground[c.x, c.y + 2] == '#' && ground[c.x, c.y + 3] == '#';
            int high = inner ? 3 : tall ? 2 : 1;
            float bottom = c.y - 0.5f, unit = 1f / Tilt, height = high * unit;
            faceTop[c.x, c.y] = bottom + height;
            for (int i = 0; i < high; i++)
            {
                var face = Draw("Duvar", (inner ? Art.InnerWall(c.x, i) : Art.WallAt(c.x, 1 - i)) ?? Art.WallFace(c.x * 5 + c.y), new Vector2(c.x, bottom + (i + 0.5f) * unit), order, transform);
                Stand(face.transform);
            }
            Strip(new Vector2(c.x, bottom + height + 0.06f), new Vector2(1f, 0.16f), order);
        }

        // Duvar üstünün zemine bakan kenarları: açılı bakışta kalınlığı belli eder.
        void Rim(Vector2Int c, int order)
        {
            if (!IsWall(c + Vector2Int.left)) Strip(new Vector2(c.x - 0.44f, c.y), new Vector2(0.12f, 1f), order);
            if (!IsWall(c + Vector2Int.right)) Strip(new Vector2(c.x + 0.44f, c.y), new Vector2(0.12f, 1f), order);
            if (!IsWall(c + Vector2Int.up)) Strip(new Vector2(c.x, c.y + 0.44f), new Vector2(1f, 0.12f), order);
        }

        void Strip(Vector2 pos, Vector2 size, int order)
        {
            var s = Draw("Kenar", Art.White, pos, order + 1, transform);
            s.color = new Color(0.62f, 0.46f, 0.2f);
            s.transform.localScale = new Vector3(size.x, size.y, 1f);
        }

        void Place(char ch, Vector2Int c)
        {
            int obj = Order(c.y);
            switch (ch)
            {
                case '*':
                    moon[c.x, c.y] = Beam;
                    break;
                case 'J':
                    var hr = Draw("Joscelin", Art.Hero(0, 0), c, obj, transform);
                    hero = hr.gameObject.AddComponent<Hero>();
                    hero.view = hr;
                    break;
                case 'M': var fire = Add<Torch>("Mangal", Art.Brazier, c, obj); fire.big = true; Stand(fire.transform); break;
                case 'S':
                    var col = Add<Pillar>("Sutun", Art.Named("sutun_ustten") ?? Art.Crate, c, obj);
                    col.transform.position = new Vector2(c.x, c.y - 0.45f);
                    Stand(col.transform);
                    break;
                case 'H': if (Hikaye.I == null) AddGate(c, 9, false); break; // hikâyeli zindanda H hücre kapısıdır, onu Hikaye ekler
                case 'X': AddGate(c, 8, true); break;
                case 's': AddPickup(c, Pickup.Kind.Soot, Art.Soot); break;
                case 'K': Stand(Add<Crate>("Kutu", Art.Crate, c, obj).transform); break;
                case 'T': Stand(Add<Torch>("Mesale", Art.Torch(true, 0), c, Order(c.y - 0.5f) + 2).transform); break;
                case 'P': Add<Plate>("Plaka", Art.Plate(false), c, -75); break;
                case 'g': AddGate(c, 0, false); break;
                case '1': AddGate(c, 1, true); break;
                case '2': AddGate(c, 2, false); break;
                case '3': AddGate(c, 3, true); break;
                case 'x': AddGate(c, 4, false); break;
                case 'A': AddWheel(c, 1 | 2, true); break;
                case 'B': AddWheel(c, 2 | 4, true); break;
                case 'C': AddWheel(c, 1 | 2 | 4, false); break;
                case 'D': Stand(Add<IronDoor>("Demir kapi", Art.DoorClosed, c, obj).transform); break;
                case 'R': var bronze = Add<IronDoor>("Bronz kapi", Art.DoorBronze, c, obj); bronze.bronze = true; Stand(bronze.transform); break;
                case 'Z': Stand(Add<Bell>("Can", Art.Bell(false), c, obj).transform); break;
                case 'Y':
                    var load = Add<Load>("Yuk", Art.Named((c.x + c.y) % 2 == 0 ? "sandik" : "fici") ?? Art.Crate, c, obj);
                    Stand(load.transform);
                    break;
                case 'w':
                    var window = Draw("Pencere", Art.Named("pencere_ayli_duvar") ?? Art.White, new Vector2(c.x, c.y + 0.3f), Order(c.y - 0.5f) + 2, transform);
                    Stand(window.transform);
                    break;
                case 'b': AddPickup(c, Pickup.Kind.Clapper, Art.Clapper); break;
                case 'o': AddPickup(c, Pickup.Kind.Candle, Art.CandlePlate); break;
                case 'u': AddPickup(c, Pickup.Kind.Kursu, Art.Kursu); break;
                case 'a': AddPickup(c, Pickup.Kind.Handle, Art.Handle); break;
                case 'i': AddPickup(c, Pickup.Kind.IronKey, Art.IronKey); break;
                case 't': AddPickup(c, Pickup.Kind.Jug, Art.Jug); break;
                case 'z': AddPickup(c, Pickup.Kind.Ice, Art.Ice); break;
                case 'k': AddPickup(c, Pickup.Kind.Relief, Art.Relief); break;
                case 'G': AddPickup(c, Pickup.Kind.SilverKey, Art.SilverKey); break;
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

        void AddGate(Vector2Int c, int group, bool open) { var g = Add<Gate>("Parmaklik " + group, Art.Bars(open), c, Order(c.y)); g.group = group; g.SetNow(open); Stand(g.transform); }
        void AddWheel(Vector2Int c, int gates, bool handle) { var w = Add<Wheel>("Cark", Art.Wheel(handle, gates), c, Order(c.y)); w.gates = gates; w.hasHandle = handle; }
        public void AddPickup(Vector2Int c, Pickup.Kind k, Sprite s) { Add<Pickup>("Esya " + k, s, c, Order(c.y)).kind = k; Stand(things[things.Count - 1].transform); }
        void AddSymbolPlate(Vector2Int c, int k) { var p = Add<SymbolPlate>("Sembol plakasi", Art.Plate(false), c, -75); p.symbol = k; p.icon = Draw("Sembol", Art.Symbol(k), c, -74, p.transform); }

        void AddClue(Vector2Int c, int symbol, int notches, bool onlyDark)
        {
            var clue = Add<Clue>("Ipucu", Art.Symbol(symbol), c, Order(c.y - 0.5f) + 2);
            clue.transform.position = new Vector2(c.x, c.y + 0.3f);
            clue.symbol = symbol; clue.notches = notches; clue.onlyDark = onlyDark;
            for (int i = 0; i < notches; i++)
            {
                var n = Draw("Centik", Art.White, new Vector2(c.x + (i - (notches - 1) * 0.5f) * 0.19f, c.y - 0.2f), Order(c.y - 0.5f) + 2, clue.transform);
                n.transform.localScale = new Vector3(0.08f, 0.2f, 1f);
                clue.marks.Add(n);
            }
            Stand(clue.transform);
        }

        /// Metin: gezdiği noktalar. Tek noktada duran nöbetçi için sona baktığı yön eklenir: < > ^ v
        void AddGuard(string text, bool sleeper, bool lantern)
        {
            var pts = new List<Vector2Int>();
            var face = Vector2Int.down;
            foreach (var p in text.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries))
            {
                int way = "<>^v".IndexOf(p);
                if (way >= 0) { face = way == 0 ? Vector2Int.left : way == 1 ? Vector2Int.right : way == 2 ? Vector2Int.up : Vector2Int.down; continue; }
                var a = p.Split(',');
                pts.Add(new Vector2Int(int.Parse(a[0]), H - 1 - int.Parse(a[1]))); // dosyada satırlar yukarıdan sayılır
            }
            var r = Draw("Nobetci", Art.Guard(0, 0), pts[0], Order(pts[0].y), transform);
            var g = r.gameObject.AddComponent<Guard>();
            g.view = r;
            g.patrol = pts.ToArray();
            g.startLook = face;
            g.sleeper = sleeper;
            g.lantern = lantern;
            Stand(g.transform);
            if (sleeper) Add<SleeperKey>("Gardiyandaki anahtar", null, pts[0], 0).guard = g;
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

        /// Yaklaşınca bir kez çıkan ipuçları ("yazi" satırları).
        void FixedUpdate()
        {
            for (int i = 0; i < notes.Count; i++)
                if (Vector2.Distance(hero.Pos, notes[i].at) < notes[i].r) { Game.I.Say(notes[i].text); notes.RemoveAt(i); return; }
        }
    }
}
