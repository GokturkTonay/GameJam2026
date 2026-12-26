using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ustten
{
    /// Geçici çizimler. Art/Resources/Ustten içine aynı adla konan PNG bunların yerine geçer.
    public static class Art
    {
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
        public static readonly Vector2 Mid = new Vector2(0.5f, 0.5f);

        static Dictionary<string, Sprite> set;

        /// Ekibin dilimlenmiş çizimlerinden (UsttenSet) adıyla sprite bulur. Yoksa null.
        public static Sprite Named(string name)
        {
            if (set == null)
            {
                set = new Dictionary<string, Sprite>();
                var list = Resources.Load<ArtSet>("UsttenSet");
                if (list != null) foreach (var s in list.sprites) if (s != null) set[s.name] = s;
            }
            Sprite found;
            return set.TryGetValue(name, out found) ? found : null;
        }

        /// Canlandırma karesi: ad_0, ad_1... time saniye, fps saniyedeki kare.
        public static Sprite Frame(string name, int count, float time, float fps) { return Named(name + "_" + (int)(time * fps) % count); }

        static int Mod(int a, int b) { return (a % b + b) % b; }
        public static Sprite StoneAt(Vector2Int c) { return Named("zemin_" + Mod(-c.y, 4) + "_" + Mod(c.x, 8)); }
        /// Zemin görünüşü: 't' toprak, 'k' toprak ve saman, 's' saman, 'm' mavi taş (iç mekân), 'b' burç taşı, boş ise taş.
        public static Sprite GroundAt(char look, Vector2Int c)
        {
            if (look == '\0') return StoneAt(c);
            if (look == 'm') return Named("zemin_mavi_tas_" + Mod(-c.y, 8) + "_" + Mod(c.x, 8)) ?? StoneAt(c);
            if (look == 'b') return Named("sur_zemin_" + Mod(-c.y, 8) + "_" + Mod(c.x, 8)) ?? StoneAt(c);
            return Named((look == 't' ? "zemin_toprak_" : look == 'k' ? "zemin_karisik_" : "zemin_saman_") + Mod(-c.y, 8) + "_" + Mod(c.x, 8)) ?? StoneAt(c);
        }
        /// Çizimden bir parça keser (piksel, sol alttan). Yoksa null.
        public static Sprite Piece(string name, int x, int y, int w, int h, Vector2 pivot)
        {
            string key = name + ":" + x + "," + y + ":" + w + "x" + h;
            Sprite s;
            if (cache.TryGetValue(key, out s) && s != null) return s;
            var from = Named(name);
            if (from == null) return null;
            s = Sprite.Create(from.texture, new Rect(from.rect.x + x, from.rect.y + y, w, h), pivot, 16f);
            cache[key] = s;
            return s;
        }
        /// Taş işlemeli iç duvar, üç kare yüksek. row: 0 alt.
        public static Sprite InnerWall(int x, int row) { return Piece("ic_duvar", Mod(x, 6) * 16, row * 16, 16, 16, Mid); }
        /// Mangalın sapsız alevi.
        public static Sprite Flame(float time)
        {
            string n = "mesale_yanan_" + (int)(time * 8f) % 6;
            var from = Named(n);
            if (from == null) return null;
            int h = Mathf.RoundToInt(from.rect.height), cut = Mathf.RoundToInt(h * 0.42f);
            return Piece(n, 0, cut, Mathf.RoundToInt(from.rect.width), h - cut, new Vector2(0.5f, 0f));
        }
        // --- Malzemeler ---
        static Material plain, floorMat, tallMat, bodyMat, itemMat, propMat, glowMat, shadeMat;
        static Material Lit(ref Material m, float floor, float min, float max, float relief)
        {
            if (m != null) return m;
            var s = Resources.Load<Shader>("Golgelendirici/Isikli");
            if (s == null || !s.isSupported) return Plain;
            m = new Material(s);
            m.SetFloat("_Zemin", floor); m.SetFloat("_EnAz", min); m.SetFloat("_EnCok", max); m.SetFloat("_Kabartma", relief);
            return m;
        }
        /// Işıktan etkilenmeyen sade çizim (alev, yazı, çubuk).
        public static Material Plain
        {
            get
            {
                if (plain != null) return plain;
                // Unity'nin sprite'lara kendiliğinden verdiği malzeme
                var g = new GameObject("Malzeme");
                plain = g.AddComponent<SpriteRenderer>().sharedMaterial;
                UnityEngine.Object.Destroy(g);
                return plain;
            }
        }
        /// Yere serili: üstüne gölge düşer.
        public static Material FloorMat { get { return Lit(ref floorMat, 1f, 0f, 9f, 1.1f); } }
        /// Dik duran: duvar ve eşya.
        public static Material TallMat { get { return Lit(ref tallMat, 0f, 0f, 1.45f, 1.2f); } }
        /// Karakterler karanlıkta da seçilir.
        public static Material BodyMat { get { return Lit(ref bodyMat, 0f, 0.72f, 1.02f, 0.4f); } }
        public static Material ItemMat { get { return Lit(ref itemMat, 0f, 0.95f, 1.1f, 0.4f); } }
        /// Eşya: duvardan daha az parlar, ahşap ateşin dibinde yanmış görünmez.
        public static Material PropMat { get { return Lit(ref propMat, 0f, 0.3f, 1.12f, 0.9f); } }
        /// Havadaki ışık (hale, huzme).
        public static Material GlowMat { get { if (glowMat == null) { var s = Resources.Load<Shader>("Golgelendirici/Parlak"); glowMat = s != null && s.isSupported ? new Material(s) : Plain; } return glowMat; } }

        /// Karakterlerin yere düşen gölgesi. Desteklenmezse boş döner, gölge çizilmez.
        public static Material ShadeMat { get { if (shadeMat == null) { var s = Resources.Load<Shader>("Golgelendirici/DusenGolge"); if (s != null && s.isSupported) shadeMat = new Material(s); } return shadeMat; } }

        /// Nöbetçinin görüş alanı. Her nöbetçinin rengi ve yönü ayrı olduğu için malzemesi de ayrıdır.
        public static Material NewSight()
        {
            var s = Resources.Load<Shader>("Golgelendirici/Gorus");
            return new Material(s != null && s.isSupported ? s : Shader.Find("Sprites/Default"));
        }

        /// Ateşin çevresindeki yumuşak ışık yuvarlağı.
        public static Sprite Halo { get { return Make("hale", 96, 96, Mid, (x, y) =>
        {
            float d = new Vector2(x - 47.5f, y - 47.5f).magnitude / 48f, a = Mathf.Pow(Mathf.Clamp01(1f - d), 1.7f) * 0.62f + Mathf.Pow(Mathf.Clamp01(1f - d * 3f), 1.5f) * 0.38f;
            return new Color(1f, 1f, 1f, a);
        }); } }
        /// Pencereden inen ay huzmesi: aşağı doğru genişler ve söner. Üstten asılır.
        public static Sprite Beam { get { return Make("huzme", 48, 64, new Vector2(0.5f, 1f), (x, y) =>
        {
            float t = 1f - y / 63f, half = 11f + 12f * t, dx = (x - 23.5f) / half;
            if (Mathf.Abs(dx) > 1f) return Color.clear;
            float bars = Mathf.Repeat(dx * 2f, 1f) < 0.16f ? 0.55f : 1f;
            return new Color(1f, 1f, 1f, Mathf.Clamp01((1f - Mathf.Abs(dx)) * 5f) * bars * Mathf.Lerp(1f, 0.35f, t));
        }); } }
        /// Duvarın üstündeki kapak taşı: duvar dokusunun orta sırası. width: 16 tam, 6 köşe parçası.
        public static Sprite WallCap(int x, int width = 16) { return Piece("duvar_1_0", Mod(x, 8) * 16, 11, width, 10, Mid); }
        /// Mavi odanın kapak ve kenar taşları.
        public static Sprite InnerCap(int x, int width = 16) { return Piece("ic_duvar", Mod(x, 6) * 16, 53, width, 10, Mid); }
        public static Sprite InnerSide(int x) { return Piece("ic_duvar", Mod(x, 6) * 16, 57, 16, 6, Mid); }
        /// Yan duvarın üst kenarı, 90 derece döndürülerek konur.
        public static Sprite WallSide(int x) { return Piece("duvar_1_0", Mod(x, 8) * 16, 13, 16, 6, Mid); }
        /// Yüksek duvarın bir karesi. row: 0 üst, 1 alt.
        public static Sprite WallAt(int x, int row) { return Named("duvar_" + row + "_" + Mod(x, 8)); }

        static Color C(int hex, float a = 1f) { return new Color((hex >> 16 & 255) / 255f, (hex >> 8 & 255) / 255f, (hex & 255) / 255f, a); }
        static float Rnd(int x, int y, int s) { float f = Mathf.Sin(x * 12.99f + y * 78.23f + s * 37.7f) * 43758.55f; return f - Mathf.Floor(f); }

        static Sprite Make(string key, int w, int h, Vector2 pivot, Func<int, int, Color> f)
        {
            Sprite s;
            if (cache.TryGetValue(key, out s) && s != null) return s;
            // Ekibin çizimi varsa o kullanılır: Art/Resources/Ustten/<ad>.png. Numarasız ad bütün numaraların yerine geçer.
            s = Resources.Load<Sprite>("Ustten/" + key);
            if (s == null) s = Resources.Load<Sprite>("Ustten/" + key.TrimEnd('0', '1', '2', '3'));
            if (s != null) { cache[key] = s; return s; }
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) t.SetPixel(x, y, f(x, y));
            t.Apply();
            s = Sprite.Create(t, new Rect(0, 0, w, h), pivot, 16f);
            cache[key] = s;
            return s;
        }

        static Sprite Rows(string key, Vector2 pivot, params string[] rows)
        {
            int h = rows.Length, w = rows[0].Length;
            return Make(key, w, h, pivot, (x, y) => Pal(rows[h - 1 - y][x]));
        }

        static Color Pal(char c)
        {
            switch (c)
            {
                case 'k': return C(0x17131f); case 's': return C(0xe0a878); case 'h': return C(0x6b3f24);
                case 'w': return C(0xf0e6cc); case 'c': return C(0xc9b48a); case 'r': return C(0xa8323a);
                case 'd': return C(0x6e1f2c); case 'g': return C(0x8b93a6); case 'l': return C(0xc6ccd8);
                case 'n': return C(0x4a5068); case 'b': return C(0x7a4e2a); case 'o': return C(0xb57a3e);
                case 'y': return C(0xffd45a); case 'f': return C(0xff8a2a); case 'm': return C(0xbfe8ff);
                case 'u': return C(0x5aa0d8); case 't': return C(0x2f7a6a); case 'e': return C(0x4fb59a);
                default: return Color.clear;
            }
        }

        public static Sprite White { get { return Make("white", 16, 16, Mid, (x, y) => Color.white); } }
        public static Sprite Shadow { get { return Make("shadow", 16, 8, Mid, (x, y) => { float a = (x - 7.5f) / 7f, b = (y - 3.5f) / 3f; return a * a + b * b < 1f ? new Color(0, 0, 0, 0.35f) : Color.clear; }); } }

        // --- Zeminler ---
        public static Sprite Floor(char kind, int v)
        {
            v &= 3;
            if (kind == ',') return Make("straw" + v, 16, 16, Mid, (x, y) =>
            {
                float n = Rnd(x / 3 + y, y, v);
                return n > 0.8f ? C(0xe8c766) : n > 0.45f ? C(0xcaa348) : n > 0.15f ? C(0xa98336) : C(0x7d5f2b);
            });
            if (kind == '~') return Make("water" + v, 16, 16, Mid, (x, y) =>
            {
                float n = Mathf.Sin((x + v * 5) * 0.8f + Mathf.Sin(y * 0.9f + v) * 2f + y * 0.5f);
                return n > 0.86f ? C(0x8fd0e6) : n > 0f ? C(0x2f6f95) : C(0x285f84);
            });
            if (kind == ';') return Make("pot" + v, 16, 16, Mid, (x, y) =>
            {
                float n = Rnd(x / 3, y / 2, v + 9);
                return n > 0.72f ? (Rnd(x, y, 1) > 0.5f ? C(0xd8794a) : C(0xb3552f)) : n > 0.66f ? C(0x6e2f1c) : Color.clear;
            });
            return Make("stone" + v, 16, 16, Mid, (x, y) => Stone(x, y, v));
        }

        static Color Stone(int x, int y, int v)
        {
            bool gap = y == 0 || y == 8 || (y < 8 ? x == 0 || x == 9 : x == 4 || x == 13);
            if (gap) return C(0x3b3a4a);
            float n = Rnd(x, y, v);
            return n > 0.93f ? C(0x6f6d80) : n < 0.06f ? C(0x4a485a) : C(v % 2 == 0 ? 0x5b596c : 0x57556a);
        }

        // --- Duvarlar: önden görünen yüz ve üst yüz ---
        public static Sprite WallFace(int v)
        {
            v &= 3;
            return Make("wall" + v, 16, 16, Mid, (x, y) =>
            {
                if (y >= 14) return C(0xa39a94);
                if (y == 13) return C(0x2a2633);
                int row = y / 4;
                bool mortar = y % 4 == 0 || (x + row % 2 * 4) % 8 == 0; // sütlü harç
                if (mortar) return C(0xb9b2a4);
                return Rnd(x / 2, row, v) > 0.75f ? C(0x837a80) : C(0x736b74);
            });
        }

        public static Sprite WallTop { get { return Make("walltop", 16, 16, Mid, (x, y) => Rnd(x, y, 4) > 0.94f ? C(0x282433) : C(0x201d2a)); } }

        // --- Karakterler (ayaklar altta) ---
        static readonly Vector2 Feet = new Vector2(0.5f, 0.06f);

        /// dir: 0 aşağı, 1 yukarı, 2 sağ. Sola bakış, sağın aynasıdır.
        public static Sprite Hero(int dir, int step)
        {
            string legs = step == 0 ? "...kbbk.kbbk..." : step == 1 ? "...kbbk..kk...." : "....kk..kbbk...";
            string foot = step == 0 ? "...kkkk.kkkk..." : step == 1 ? "...kkkk........" : "........kkkk...";
            if (dir == 1) return Rows("hero_up" + step, Feet,
                "....kkkkkkk....", "...khhhhhhhk...", "..khhhhhhhhhk..", "..khhhhhhhhhk..", "..khhhhhhhhhk..", "...khhhhhhhk...",
                "...kwwwwwwwk...", "..kwwwwwwwwwk..", ".kwwwwwwwwwwwk.", ".kwwwcwwwcwwwk.", ".kwwwcwwwcwwwk.", ".kwwwcwwwcwwwk.", "..kwwcwwwcwwk..", "..kccccccccck..", legs, foot);
            if (dir == 2) return Rows("hero_side" + step, Feet,
                "....kkkkkk.....", "...khhhhhhk....", "..khhhhhhhhk...", "..khhhhsssk....", "..khhhsskssk...", "...khhssssk....",
                "...kwwwkkk.....", "..kwwwwrrk.....", ".kwwwwwrrrk....", ".kwwwwwrssk....", ".kwwwwcrrrk....", ".kwwwwcyyyk....", "..kwwwcrrrk....", "..kcccckkkk....", legs, foot);
            return Rows("hero_down" + step, Feet,
                "....kkkkkkk....", "...khhhhhhhk...", "..khhhhhhhhhk..", "..khhssssshhk..", "..khsksssksk...", "...ksssssssk...",
                "...kwkssskwk...", "..kwwrrrrrwwk..", ".kwwwrrrrrwwwk.", ".kwwsrrrrrswwk.", ".kwwwyyyyywwwk.", ".kwwwrrrrrwwwk.", "..kwcrrrrrcwk..", "..kccdddddcck..", legs, foot);
        }

        public static Sprite Guard(int dir, int step)
        {
            string legs = step == 0 ? "...knnk.knnk..." : step == 1 ? "...knnk..kk...." : "....kk..knnk...";
            string foot = step == 0 ? "...kkkk.kkkk..." : step == 1 ? "...kkkk........" : "........kkkk...";
            if (dir == 1) return Rows("guard_up" + step, Feet,
                "......kkk......", ".....kgglk.....", "....kggggglk...", "...kggggggglk..", "...kggggggggk..", "...knnnnnnnnk..",
                "....kgggggk....", "..kktttttttkk..", ".kgkttttttttkgk", ".kgkttttttttkgk", ".kkktttttttkkk.", "...kbbbbbbbk...", "...kttttttttk..", "...kttttttttk..", legs, foot);
            if (dir == 2) return Rows("guard_side" + step, Feet,
                "......kk.......", ".....kglk......", "....kggglk.....", "...kgggggglk...", "...knnnnnnnk...", "...kggsskssk...",
                "....kghhhsk....", "...ktthhhk.....", "..kttteettk....", "..ktttssetk....", "..kttteettk....", "..kbbbbbbbk....", "..kttttteek....", "..kttttteek....", legs, foot);
            return Rows("guard_down" + step, Feet,
                "......kkk......", ".....kgglk.....", "....kggggglk...", "...kggggggglk..", "...knnnnnnnnk..", "...ksksssskgk..",
                "....khhhhhk....", "..kktthhhttkk..", ".kgktteeettkgk.", ".kskttteetttksk", ".kkktttttttkkk.", "...kbbyybbbk...", "...ktteeettk...", "...ktteeettk...", legs, foot);
        }

        // --- Eşyalar ---
        static readonly Vector2 Base = new Vector2(0.5f, 0.4f);

        public static Sprite Crate { get { return Named("kutu") ?? Make("crate", 16, 20, Base, (x, y) =>
        {
            bool edge = x == 0 || x == 15 || y == 0 || y == 19 || y == 12;
            if (edge) return C(0x2c1a10);
            if (y > 12) return y % 3 == 0 ? C(0xa8733c) : C(0xc58c4d); // üst yüz
            if (x < 3 || x > 12 || y < 3 || y > 9) return C(0x8f5c2e);
            return x == y + 1 || x == 14 - y ? C(0x8f5c2e) : C(0x6f4422);
        }); } }

        public static Sprite Bars(bool open) { return Make((open ? "bars_open" : "bars_closed"), 16, 24, new Vector2(0.5f, 1f / 3f), (x, y) =>
        {
            int m = x % 4;
            if (open) return y < 2 && (m == 1 || m == 2) ? C(0x3a3f50) : Color.clear;
            int k = y >= 4 && y <= 7 ? y - 4 : y >= 17 && y <= 20 ? y - 17 : -1; // iki yatay kuşak
            bool rust = Rnd(x / 2, y / 3, 6) > 0.78f;
            if (k >= 0) return k == 0 || k == 3 ? C(0x151824) : m == 1 && k == 2 ? C(0xe2eaf2) : k == 2 ? C(rust ? 0x9a5a34 : 0x8d9bb2) : C(rust ? 0x6e3a22 : 0x55627c);
            if (y == 23) return m == 1 ? C(0xb6c4d6) : Color.clear;
            return m == 0 ? C(0x151824) : m == 1 ? C(rust ? 0xa5663c : 0xa4b2c8) : m == 2 ? C(rust ? 0x74402a : 0x5e6c86) : C(0x151824, 0.55f);
        }); } 

        public static Sprite DoorClosed { get { return Door(false); } }
        public static Sprite DoorBronze { get { return Door(true); } }
        static Sprite Door(bool bronze) { return Make(bronze ? "door_bronze" : "door", 16, 24, new Vector2(0.5f, 1f / 3f), (x, y) =>
        {
            if (x == 0 || x == 15 || y == 0 || y == 23) return C(0x1d120c);
            if (y == 5 || y == 17) return C(0x8b93a6);
            float tx = Mathf.Abs(x - 7.5f), ty = y - 9;
            if (bronze) { float r = new Vector2(tx, y - 11f).magnitude; if (r > 1.6f && r < 3.2f) return C(0xe0a050); } // daire kilit
            else if (ty >= 0 && ty <= 4 && tx <= (4 - ty) * 0.75f + 0.5f) return C(0xffd45a); // üçgen kilit
            return x % 4 == 0 ? C(0x4d2f1a) : C(0x7a4e2a);
        }); }

        public static Sprite Torch(bool on, int f) { return Make((on ? "torch_on" + f : "torch_off"), 16, 16, Mid, (x, y) =>
        {
            if (y < 6 && x >= 7 && x <= 8) return C(0x6b3f24);
            if (y == 6 && x >= 6 && x <= 9) return C(0x3a3f50);
            if (!on) return y == 7 && x >= 7 && x <= 8 ? C(0x2a2633) : Color.clear;
            float r = Mathf.Abs(x - 7.5f - (f == 0 ? 0f : 0.5f) * (y - 7) * 0.2f), top = f == 0 ? 14 : 13;
            if (y > 6 && y <= top && r < (top + 1 - y) * 0.5f) return r < (top - 1 - y) * 0.3f ? C(0xffe58a) : C(0xff8a2a);
            return Color.clear;
        }); }

        /// Dört sembol: 0 daire, 1 çizgi, 2 üçgen, 3 çarpı. Beyaz çizilir, rengi kullanan verir.
        public static Sprite Symbol(int k) { return Make("symbol" + k, 9, 9, Mid, (x, y) =>
        {
            float r = new Vector2(x - 4, y - 4).magnitude;
            bool on = k == 0 ? r > 2.6f && r < 4.4f : k == 1 ? y >= 3 && y <= 5 : k == 2 ? y >= 1 && y <= 8 && Mathf.Abs(x - 4) <= (8 - y) * 0.6f : Mathf.Abs(x - y) <= 1 || Mathf.Abs(x + y - 8) <= 1;
            return on ? Color.white : Color.clear;
        }); }

        /// notches: çarkın bağlı olduğu parmaklıklar (bit 0, 1, 2)
        public static Sprite Wheel(bool hasHandle, int notches) { return Make((hasHandle ? "wheel_" : "wheel_nohandle_") + (notches == 3 ? "a" : notches == 6 ? "b" : "c"), 16, 24, new Vector2(0.5f, 0.3f), (x, y) =>
        {
            for (int i = 0; i < 3; i++)
                if (y >= 21 && y <= 23 && x >= 2 + i * 5 && x <= 3 + i * 5) return (notches >> i & 1) == 1 ? C(0xffd45a) : C(0x2a2633);
            if (y < 5) return x < 4 || x > 11 ? Color.clear : C(0x4a5068);
            float dx = x - 7.5f, dy = y - 12f, r = Mathf.Sqrt(dx * dx + dy * dy);
            if (r > 7.5f) return Color.clear;
            if (r < 2f) return hasHandle ? C(0xffd45a) : C(0x17131f);
            if (!hasHandle) return r > 5.5f ? C(0x5d4632) : Color.clear;
            return r > 5.5f ? C(0xb57a3e) : Mathf.Abs(dx) < 1f || Mathf.Abs(dy) < 1f ? C(0x7a4e2a) : Color.clear;
        }); }

        public static Sprite Plate(bool down) { return Make((down ? "plate_down" : "plate_up"), 16, 16, Mid, (x, y) =>
        {
            int m = down ? 2 : 1;
            if (x < m || x > 15 - m || y < m || y > 15 - m) return Color.clear;
            if (x == m || x == 15 - m || y == m || y == 15 - m) return C(0x2a2633);
            return down ? C(0x5fbf7a) : y > 12 ? C(0xc9c2cc) : C(0x9992a0);
        }); }

        public static Sprite Stairs { get { return Make("stairs", 16, 16, Mid, (x, y) => y % 4 == 3 ? C(0xe8f4ff) : y % 4 == 0 ? C(0x3b3a4a) : Color.Lerp(C(0x5b596c), C(0xa8c4dc), y / 16f)); } }

        public static Sprite Bell(bool clapper) { return Make(clapper ? "bell" : "bell_empty", 16, 24, new Vector2(0.5f, 1f / 3f), (x, y) =>
        {
            if (y >= 21) return C(0x4d2f1a);
            if ((x < 2 || x > 13) && y < 21) return x == 0 || x == 15 ? C(0x2c1a10) : C(0x7a4e2a);
            float dx = Mathf.Abs(x - 7.5f), half = y > 17 ? 1.5f : y > 9 ? 3.5f : y > 7 ? 5f : -1f;
            if (dx <= half) return dx > half - 1f ? C(0x6b4a18) : x < 7 ? C(0xe0b050) : C(0xb98a34);
            if (clapper && y >= 5 && y <= 7 && dx < 1.6f) return C(0x9aa2b6);
            return Color.clear;
        }); }

        public static Sprite Clapper { get { return Rows("clapper", Mid,
            "....kkk.....", "....kgk.....", "....kgk.....", "....kgk.....", "....kgk.....", "...kkgkk....", "..kgllggk...", "..kglgggk...", "..kgggggk...", "...kkkkk...."); } }

        /// Çayda Çıra tabağı: ortasında yanan mum.
        public static Sprite CandlePlate { get { return Rows("candle_plate", Mid,
            ".....ff.....", ".....yf.....", ".....yy.....", ".....ww.....", ".....wc.....", ".....wc.....", ".kkkkwckkkk.", "koooyyyyoook", ".kkooooookk.", "...kkkkkk..."); } }

        /// Kürsübaşı: örtülü alçak masa.
        public static Sprite Kursu { get { return Rows("kursu", Mid,
            "..kkkkkkkkkkkk..", ".kryrryrryrryrk.", "krrrrrrrrrrrrrrk", "kryrryrryrryrryk", "krrrrrrrrrrrrrrk", "kddddddddddddddk", "kdydydydydydydyk", ".kddddddddddddk.", "..kkkkkkkkkkkk.."); } }

        /// Mangal çanağı: alevi Torch çizer.
        public static Sprite Brazier { get { return Named("mangal") ?? Rows("mangal", new Vector2(0.5f, 0.3f),
            "................", ".kkkkkkkkkkkkkk.", "klgglgfffflgglgk", "knggggggggggggnk", ".knnggggggggnnk.", "..kknnnnnnnnkk..", "....kknnnnkk....",
            ".....kkggkk.....", "......kgnk......", ".....kkgnkk.....", "....kgkgnkgk....", "...kgk.kk.kgk...", "..kkk......kkk.."); } }
        public static Sprite Lantern { get { return Rows("fener", Mid,
            "..kkk..", ".k...k.", ".kkkkk.", "kgyyygk", "kyfffyk", "kyfffyk", "kgyyygk", ".kkkkk."); } }
        public static Sprite Soot { get { return Rows("is_kesesi", Mid,
            "....kk....", "...kbbk...", "..kobbok..", "...kkkk...", "..knnnnk..", ".knnnnnnk.", "knngnnnnnk", "knnnnnnnnk", ".knnnnnnk.", "..kkkkkk.."); } }
        public static Sprite Ice { get { return Rows("buz", Mid,
            "....kkk...", "..kkmmmk..", ".kmmwwmuk.", "kmwwmmuuk.", "kmwmmuuuk.", ".kmmuuuk..", "..kkkkk..."); } }
        public static Sprite Relief { get { return Rows("kabartma", Mid,
            ".kkkkkkkkk.", "klllllllllk", "klgnglgnglk", "klgnggnnglk", "klnnnglnglk", "klgnglgnnlk", "klllllllgk.", ".kkkkkkkk.."); } }
        public static Sprite SilverKey { get { return Named("anahtar_3_sur_0") ?? IronKey; } }
        public static Sprite IronKey { get { return Named("anahtar_1_zindan_0") ?? Rows("key", Mid,
            ".....kk.....", "....kllk....", "...klkklk...", "..klkkkklk..", "..kllllllk..", "...kkllkk...", "....kllk....", "....kllk....", "....klllk...", "....kllk....", "....klllk...", ".....kkk...."); } }

        public static Sprite BronzeKey { get { return Named("anahtar_2_kale_0") ?? IronKey; } }

        public static Sprite Handle { get { return Rows("handle", Mid,
            "..........kkk.", ".........kyyyk", ".........kyyyk", "........kokkk.", ".......kok....", "......kok.....", ".....kok......", "..kkkok.......", ".kgggk........", ".kgggk........", "..kkk........."); } }

        public static Sprite Jug { get { return Rows("jug", Mid,
            "...kkkkk....", "...kwwwk....", "....kok.kk..", "...koook.k..", "..koooookk..", ".kooookook..", ".koookoook..", ".kookooook..", "..koooook...", "...kkkkk...."); } }

        public static Sprite Seal { get { return Rows("seal", Mid,
            "...kkkkkk...", "..kggggggk..", ".kglkllkggk.", ".kgkllkllgk.", ".kglkllkggk.", ".kgkkkkkkgk.", "..kggggggk..", "...kkkkkk..."); } }
    }
}
