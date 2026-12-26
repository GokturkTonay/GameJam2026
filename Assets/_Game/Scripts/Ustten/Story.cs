using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Ustten
{
    /// Sinematik ve konuşmalar. Metinler bu dosyanın başındadır, renk işaretleri TextFx içinde açıklanır.
    /// Tarih: HARPUT_ARASTIRMASI.md. Efsane olanlar metinde "efsane" diye anılır.
    public class Story : MonoBehaviour
    {
        enum Set { Castle, Milk, Riders, Dungeon, Voice, Title, InGame, Escape }
        class Line { public Set set; public string who, text; }
        const string Hero = "Joscelin", Girl = "Gölge";

        static List<Line> Script(int id)
        {
            var l = new List<Line>();
            switch (id)
            {
                case 1:
                    Add(l, Set.Castle, null, "Fırat'ın kuzeyinde, sarp bir kayanın üstünde\nbir kale durur: _Harput_.");
                    Add(l, Set.Castle, null, "Urartular bu kayayı oydu.\nEn derinine karanlık bir ^sarnıç^ açtılar.");
                    Add(l, Set.Milk, null, "Efsane der ki inşaatta su tükendi, harca ^süt^ katıldı.\nO günden beri adı _Süt Kalesi_.");
                    Add(l, Set.Riders, null, "Yıl _1122_.\nKalenin hâkimi, Artuklu beyi _Belek Gazi_.");
                    Add(l, Set.Riders, null, "Eylül'de Urfa Kontu _Joscelin_'i esir aldı.\nSonra yine *sefere* çıktı.");
                    Add(l, Set.Dungeon, null, "Eski sarnıç artık *zindandı*.\nBasamaklar aşağı, hep aşağı iniyordu.");
                    Add(l, Set.Dungeon, Hero, "Kaç gece oldu? Saymayı bıraktım.\nBurada tek arkadaşım ~gölgem~.");
                    Add(l, Set.Voice, "???", "~Süt Kalesi yıkıldı mı?~");
                    Add(l, Set.Voice, Hero, "Kim var orada?.. *Hayır.* Kale ayakta.");
                    Add(l, Set.Voice, Girl, "~Efsaneler beni bu dehlizde uyutur. Yılda bir uyanırım.~\n~Bu gece uyanığım.~");
                    Add(l, Set.Voice, Girl, "~Gölgeni sana geri veriyorum. Işıkta insan ol,~\n~karanlıkta gölge.~");
                    Add(l, Set.Voice, Girl, "~Üç anahtar bul.~ *Acele et. Atlılar dönüyor.*");
                    Add(l, Set.Title, null, "*Harput Kalesi'nden Kaçış*");
                    break;
                case 2:
                    Add(l, Set.InGame, Hero, "Gece havası... ^Ay^ her yeri aydınlatıyor.\nBurada karanlık *az*.");
                    Add(l, Set.InGame, Hero, "Şu yükler tüccarların. İçlerinde _dostlarım_ var,\ngölgelerini bana bırakmışlar.");
                    Add(l, Set.InGame, Girl, "~Fenerlere dikkat et.~ *Işığı gölgeni siler.*");
                    break;
                case 3:
                    Add(l, Set.InGame, Hero, "Surlar. Aşağısı ova, ötesi _Fırat_.");
                    Add(l, Set.InGame, Girl, "~Bulut ayı örtünce bütün sur senin.~\n*Ay açılınca hiç kimsenin.*");
                    Add(l, Set.InGame, Hero, "Ufukta meşaleler... *Belek'in atlıları.*");
                    Add(l, Set.InGame, Girl, "~Surda benden eski biri uyur: Cınavız.~\n~Kilitlere dokunursan uyanır. Onu yine uykusu yener.~");
                    break;
                case 4:
                    Add(l, Set.Escape, null, "_Joscelin_ gece kaleden çıktı.\nRivayete göre Fırat'ı ^şişirilmiş tulumlara^ tutunarak geçti.");
                    Add(l, Set.Escape, null, "_Belek Gazi_ hızla geri döndü ve Harput'u yeniden aldı.");
                    Add(l, Set.Voice, Girl, "~Süt Kalesi hâlâ ayakta.~\n~O halde uyuyabilirim.~");
                    Add(l, Set.Castle, null, "Bu oyun gerçek olaylardan esinlenen bir kurgudur.\nGerçek kaçış _1123_'te yaşandı.");
                    break;
            }
            return l;
        }
        static void Add(List<Line> l, Set s, string who, string text) { l.Add(new Line { set = s, who = who, text = text }); }

        // --- Akış ---
        List<Line> lines;
        System.Action done;
        int at;
        float began, setBegan, endedAt;
        int blipped;
        public bool Active { get { return lines != null; } }
        /// Oyunun üstünü tamamen kaplıyor mu?
        public bool FullScreen { get { return Active && lines[at].set != Set.InGame; } }

        public void Play(int id, System.Action onEnd)
        {
            lines = Script(id);
            done = onEnd;
            at = 0; blipped = 0;
            began = setBegan = Time.unscaledTime;
        }

        public void Stop() { if (!Active) return; lines = null; var d = done; done = null; if (d != null) d(); }

        const float Speed = 34f; // saniyede harf
        float Shown { get { return (Time.unscaledTime - began - 0.25f) * Speed; } }

        void Next()
        {
            if (at + 1 >= lines.Count) { Stop(); return; }
            at++;
            blipped = 0;
            began = Time.unscaledTime;
            if (lines[at].set != lines[at - 1].set) setBegan = began;
            if (lines[at].set == Set.Title) Fx.Play(Fx.Sound.Boom, 0.9f);
        }

        void Update()
        {
            if (!Active) return;
            int len = TextFx.Length(lines[at].text);
            float shown = Shown;
            string who = lines[at].who;
            bool girl = who == Girl || who == "???";
            if (shown > 0f && shown < len && shown - blipped >= (girl ? 4f : 2.5f)) // gölge ağır konuşur
            {
                blipped = (int)shown;
                // Konuşanın kendi sesi: Audio/Resources/Ses/konus_*. Anlatıcı kısa bip.
                if (who == null || !Ses.Cal(girl ? "konus_golge" : "konus_joscelin", 0.8f)) Fx.Play(girl ? Fx.Sound.VoiceBlip : Fx.Sound.Blip, 0.22f, Random.Range(0.92f, 1.08f));
            }
            var k = Keyboard.current; var m = Mouse.current;
            if (k != null && k.escapeKey.wasPressedThisFrame) { Stop(); return; }
            bool press = k != null && (k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame || k.eKey.wasPressedThisFrame) || m != null && m.leftButton.wasPressedThisFrame;
            if (press && Time.unscaledTime - began > 0.15f) { if (shown < len) began = Time.unscaledTime - 0.25f - (len + 4f) / Speed; else Next(); }
            else if (lines[at].set != Set.InGame && shown > len + Speed * (lines[at].set == Set.Title ? 1.6f : 2.6f)) Next(); // kendi kendine de ilerler
        }

        // --- Çizim: 320x180 piksellik sahne ---
        float s, ox;
        static Texture2D hills, castleGround, disc;

        void Img(string name, float x, float bottom, Color c, float scale = 1f, bool flip = false)
        {
            var sp = Art.Named(name);
            if (sp == null) return;
            var t = sp.textureRect; var tex = sp.texture;
            float w = t.width * scale * s, h = t.height * scale * s;
            var uv = new Rect(t.x / tex.width, t.y / tex.height, t.width / tex.width, t.height / tex.height);
            if (flip) { uv.x += uv.width; uv.width = -uv.width; }
            var o = GUI.color; GUI.color = c;
            GUI.DrawTextureWithTexCoords(new Rect(ox + x * s - w * 0.5f, bottom * s - h, w, h), tex, uv);
            GUI.color = o;
        }
        void Box(float x, float y, float w, float h, Color c) { var o = GUI.color; GUI.color = c; GUI.DrawTexture(new Rect(ox + x * s, y * s, w * s, h * s), Texture2D.whiteTexture); GUI.color = o; }
        void Tex(Texture2D t, float x, float y, float w, float h, Color c) { var o = GUI.color; GUI.color = c; GUI.DrawTexture(new Rect(ox + x * s, y * s, w * s, h * s), t); GUI.color = o; }
        static float Hash(float a) { return Mathf.Repeat(Mathf.Sin(a * 127.1f) * 43758.55f, 1f); }

        static Texture2D Ridge(int seed, float height, float rough)
        {
            var t = new Texture2D(480, 90, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var p = new Color32[480 * 90];
            for (int x = 0; x < 480; x++)
            {
                float hh = height * (0.55f + 0.45f * Mathf.PerlinNoise(x * 0.012f + seed, 0.3f)) + rough * Mathf.PerlinNoise(x * 0.08f, seed);
                for (int y = 0; y < 90; y++) p[y * 480 + x] = y < hh ? new Color32(255, 255, 255, 255) : new Color32(0, 0, 0, 0);
            }
            t.SetPixels32(p); t.Apply();
            return t;
        }

        void Sky(Color top, Color low, float time)
        {
            for (int i = 0; i < 20; i++) Box(-120f, i * 9f, 560f, 9.5f, Color.Lerp(top, low, i / 19f));
            for (int i = 0; i < 90; i++)
                Box(-100f + Hash(i) * 520f, Hash(i + 0.37f) * 95f, 1f, 1f, new Color(1f, 1f, 1f, 0.25f + 0.6f * Mathf.Abs(Mathf.Sin(time * (0.6f + Hash(i + 0.7f)) + i))));
        }

        void Moon(float x, float y, float size)
        {
            Tex(disc, x - size * 0.8f, y - size * 0.8f, size * 1.6f, size * 1.6f, new Color(0.6f, 0.75f, 1f, 0.08f));
            Tex(disc, x - size * 0.5f, y - size * 0.5f, size, size, new Color(0.88f, 0.93f, 1f));
            Tex(disc, x - size * 0.2f, y - size * 0.25f, size * 0.2f, size * 0.2f, new Color(0.75f, 0.82f, 0.95f));
        }

        // Kale: kayalığın üstünde sur ve burçlar
        void Castle(float x, float base_, Color c, float k = 0.5f)
        {
            Img("sur_duz", x - 88f * k, base_ - 4f * k, c, k); Img("sur_duz", x + 88f * k, base_ - 4f * k, c, k);
            Img("sur_kapi", x, base_, c, k);
            Img("burc", x - 50f * k, base_ + 3f * k, c, k); Img("burc", x + 50f * k, base_ + 3f * k, c, k);
            Img("burc", x - 138f * k, base_ + 6f * k, c, k); Img("burc", x + 138f * k, base_ + 6f * k, c, k);
        }

        void DrawSet(Set set, float t)
        {
            if (disc == null)
            {
                disc = new Texture2D(32, 32, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
                for (int a = 0; a < 32; a++) for (int b = 0; b < 32; b++) disc.SetPixel(a, b, (a - 15.5f) * (a - 15.5f) + (b - 15.5f) * (b - 15.5f) < 240f ? Color.white : Color.clear);
                disc.Apply();
            }
            if (hills == null) { hills = Ridge(3, 46f, 10f); castleGround = Ridge(9, 60f, 7f); }
            switch (set)
            {
                case Set.Castle:
                case Set.Milk:
                    bool milk = set == Set.Milk;
                    Sky(milk ? new Color(0.09f, 0.07f, 0.16f) : new Color(0.03f, 0.04f, 0.12f), milk ? new Color(0.5f, 0.32f, 0.3f) : new Color(0.16f, 0.17f, 0.34f), t);
                    if (Art.Named("ufuk_gece") != null) Img("ufuk_gece", 160f - t * 0.6f, 122f, milk ? new Color(1f, 0.82f, 0.8f) : Color.white, 2f);
                    else { Moon(262f, 34f, 26f); Tex(hills, -70f - t * 1.2f, 72f, 480f, 90f, new Color(0.09f, 0.1f, 0.2f)); }
                    float rise = Mathf.SmoothStep(16f, 0f, t / 5f);
                    // Kalenin oturduğu sarp kaya: aşağı indikçe genişler
                    for (int i = 0; i < 26; i++) { float w = 200f + i * 7f + 9f * Hash(i * 1.7f); Box(160f - w * 0.5f + 5f * (Hash(i) - 0.5f), 98f + i * 2f + rise, w, 2.2f, Color.Lerp(new Color(0.2f, 0.17f, 0.2f), new Color(0.07f, 0.06f, 0.09f), i / 25f)); }
                    Tex(castleGround, -80f, 112f + rise, 480f, 75f, new Color(0.08f, 0.07f, 0.1f));
                    Castle(160f, 102f + rise, milk ? new Color(1f, 0.95f, 0.88f) : new Color(0.62f, 0.66f, 0.86f));
                    if (milk) // harca karışan süt, surdan aşağı süzülür
                        for (int i = 0; i < 26; i++)
                        {
                            float x = 92f + Hash(i) * 136f, y = Mathf.Repeat(Hash(i + 0.4f) * 60f + t * (12f + 10f * Hash(i + 0.9f)), 60f);
                            Box(x, 74f + y * 0.7f, 1f, 3f + 4f * Hash(i + 0.2f), new Color(0.92f, 0.97f, 1f, 0.85f * (1f - y / 60f)));
                        }
                    break;
                case Set.Riders:
                case Set.Escape:
                    bool escape = set == Set.Escape;
                    Sky(escape ? new Color(0.1f, 0.12f, 0.28f) : new Color(0.1f, 0.05f, 0.1f), escape ? new Color(0.72f, 0.42f, 0.38f) : new Color(0.55f, 0.24f, 0.14f), t);
                    if (escape && Art.Named("ufuk_safak") != null) Img("ufuk_safak", 160f - t * 0.6f, 122f, Color.white, 2f);
                    else Tex(hills, -60f - t * 4f, 58f, 480f, 90f, new Color(0.14f, 0.09f, 0.13f));
                    if (escape) { for (int i = 0; i < 14; i++) { float w = 190f + i * 9f; Box(236f - t * 2f - w * 0.5f, 84f + i * 2.6f, w, 2.8f, new Color(0.15f, 0.1f, 0.15f)); } Castle(236f - t * 2f, 88f, new Color(0.42f, 0.32f, 0.42f), 0.45f); }
                    Box(-120f, 118f, 560f, 70f, new Color(0.13f, 0.09f, 0.08f));
                    if (escape)
                    {
                        // Fırat: akan ışıklı çizgiler
                        Box(-120f, 126f, 560f, 60f, new Color(0.1f, 0.18f, 0.32f));
                        for (int i = 0; i < 40; i++) Box(Mathf.Repeat(Hash(i) * 560f + t * (14f + 12f * Hash(i + 0.5f)), 560f) - 120f, 128f + Hash(i + 0.3f) * 24f, 8f + 10f * Hash(i + 0.8f), 1f, new Color(0.6f, 0.72f, 0.95f, 0.5f));
                        Img("mahkum_kos_" + (int)(t * 8f) % 6, 40f + t * 9f, 127f, Color.white, 1f);
                        break;
                    }
                    // Atlılar iki sıra dörtnala gelir, önde ak atıyla Belek Gazi. Çizimler atıyla birlikte tek parçadır.
                    for (int i = 0; i < 9; i++)
                    {
                        bool belek = i == 8, arka = i < 4;
                        float x = belek ? 178f + t * 7f : (arka ? -28f + i * 66f + t * 9f : -52f + (i - 4) * 62f + t * 11f) + 14f * Hash(i + 0.3f);
                        float y = belek ? 142f : arka ? 125f + 2f * Hash(i) : 133f + 3f * Hash(i), k = belek ? 1.3f : arka ? 0.8f : 1f;
                        Color c = belek ? new Color(1f, 0.93f, 0.88f) : arka ? new Color(0.62f, 0.5f, 0.52f) : new Color(0.88f, 0.76f, 0.72f);
                        for (int d = 0; d < 5; d++) // nalların kaldırdığı toz
                        {
                            float yas = Mathf.Repeat(t * 1.6f + d * 0.2f + Hash(i + d * 0.3f), 1f);
                            Tex(disc, x - (14f + yas * 30f) * k, y - (2f + yas * 7f) * k, (3f + yas * 7f) * k, (3f + yas * 5f) * k, new Color(0.62f, 0.42f, 0.3f, 0.3f * (1f - yas)));
                        }
                        Atli(belek ? "Sayac/atli_kos_" : i % 2 == 0 ? "Hikaye/atli_doru_" : "Hikaye/atli_yagiz_", (int)(t * 12f + i * 3) % 8, x, y, k, c);
                    }
                    break;
                case Set.Dungeon:
                    float fl = 0.85f + 0.12f * Mathf.PerlinNoise(t * 5f, 0f);
                    for (int x = -6; x < 27; x++)
                        for (int y = 0; y < 8; y++)
                        {
                            float far = Vector2.Distance(new Vector2(x * 16f, y * 16f), new Vector2(214f, 64f)), k = Mathf.Clamp01(1.15f - far / 150f) * fl;
                            Img("duvar_" + (y + 1) % 2 + "_" + ((x % 8) + 8) % 8, x * 16f + 8f, y * 16f + 16f, new Color(k, k * 0.86f, k * 0.75f));
                            if (y < 4) Img("zemin_" + y + "_" + ((x % 8) + 8) % 8, x * 16f + 8f, 128f + y * 16f + 16f, new Color(k * 0.9f, k * 0.78f, k * 0.7f));
                        }
                    Img("hucre_kapali", 104f, 129f, new Color(0.8f, 0.7f, 0.62f), 1.6f);
                    Img("mesale_yanan_" + (int)(t * 9f) % 6, 214f, 76f, Color.white, 1.5f);
                    Img("mahkum_bekle_" + (int)(t * 4f) % 4, 178f, 142f, Color.white, 1.5f, true);
                    Img("kafatasi", 246f, 140f, new Color(0.7f, 0.6f, 0.55f));
                    break;
                case Set.Voice:
                    Box(-120f, 0f, 560f, 180f, new Color(0.02f, 0.01f, 0.05f));
                    for (int i = 0; i < 60; i++) // mor göl dalgaları
                    {
                        float y = 100f + Hash(i) * 60f, x = Mathf.Repeat(Hash(i + 0.5f) * 560f + t * (6f + 10f * Hash(i + 0.1f)), 560f) - 120f;
                        Box(x, y + Mathf.Sin(t * 1.5f + i) * 2f, 14f + 26f * Hash(i + 0.7f), 1f, new Color(0.45f, 0.3f, 0.95f, 0.16f + 0.3f * Hash(i + 0.2f)));
                    }
                    // Karanlıkta açılan gözler
                    float open = Mathf.Clamp01((t - 0.4f) * 1.6f) * (Mathf.Repeat(t, 3.7f) < 0.14f ? 0.1f : 1f), bob = Mathf.Sin(t * 1.3f) * 2f;
                    for (int e = -1; e <= 1; e += 2)
                    {
                        Tex(disc ?? Texture2D.whiteTexture, 160f + e * 17f - 13f, 56f + bob - 9f * open, 26f, 18f * open, new Color(0.6f, 0.4f, 1f, 0.16f));
                        Box(160f + e * 17f - 7f, 56f + bob - 3f * open, 14f, 6f * open, new Color(0.86f, 0.76f, 1f));
                        Box(160f + e * 17f - 1.5f, 56f + bob - 3f * open, 3f, 6f * open, new Color(0.25f, 0.1f, 0.5f));
                    }
                    for (int i = 0; i < 26; i++) { float k = Mathf.Repeat(t * 0.25f + Hash(i), 1f); Box(90f + Hash(i + 0.4f) * 140f, 130f - k * 90f, 1f, 1f, new Color(0.8f, 0.65f, 1f, Mathf.Sin(k * Mathf.PI) * 0.8f)); }
                    Img("mahkum_bekle_" + (int)(t * 4f) % 4, 160f, 126f, new Color(0.62f, 0.55f, 0.85f), 1f);
                    break;
                case Set.Title:
                    Box(-120f, 0f, 560f, 180f, Color.black);
                    break;
            }
        }

        /// Atı ve binicisi tek çizim. bottom: nalların bastığı yer.
        void Atli(string ad, int kare, float x, float bottom, float k, Color c)
        {
            var tex = Resources.Load<Texture2D>(ad + kare);
            if (tex != null) Tex(tex, x - tex.width * 0.5f * k, bottom - (tex.height - 3f) * k, tex.width * k, tex.height * k, c);
        }

        /// Açılış ekranının arkasındaki kale.
        public void Backdrop()
        {
            s = Screen.height / 180f;
            ox = (Screen.width - 320f * s) * 0.5f;
            if (Event.current.type == EventType.Repaint) DrawSet(Set.Castle, Time.unscaledTime);
        }

        void OnGUI()
        {
            if (!Active) return;
            GUI.depth = -10;
            s = Screen.height / 180f;
            ox = (Screen.width - 320f * s) * 0.5f;
            var line = lines[at];
            float t = Time.unscaledTime - setBegan, size = 9.5f * s;
            bool repaint = Event.current.type == EventType.Repaint;
            if (!repaint) return;
            if (line.set == Set.InGame)
            {
                // Oyun içi konuşma: karartma, alt kutu, portre
                Box(-200f, 0f, 720f, 180f, new Color(0.02f, 0.01f, 0.05f, 0.45f));
                Box(-200f, 0f, 720f, 14f, Color.black);
                Box(-200f, 128f, 720f, 60f, new Color(0.03f, 0.02f, 0.06f, 0.94f));
                Box(-200f, 128f, 720f, 1f, line.who == Girl ? new Color(0.6f, 0.42f, 1f) : new Color(0.8f, 0.6f, 0.3f));
                Portrait(line.who, 40f, 178f);
                TextFx.Draw(Tag(line.who), new Rect(ox + 78f * s, 132f * s, 200f * s, 20f * s), size * 0.85f, 9999f, false);
                TextFx.Draw(line.text, new Rect(ox + 78f * s, 145f * s, 236f * s, 40f * s), size, Shown, false);
            }
            else
            {
                DrawSet(line.set, t);
                float fade = 1f - Mathf.Clamp01(t / 0.7f);
                if (fade > 0f) Box(-200f, 0f, 720f, 180f, new Color(0f, 0f, 0f, fade));
                if (line.set == Set.Title)
                {
                    float hit = Mathf.Clamp01(1f - t * 2.2f);
                    TextFx.Draw(line.text, new Rect(ox, (72f - hit * 10f) * s, 320f * s, 60f * s), 22f * s * (1f + hit * 0.6f));
                    TextFx.Draw("~Işıkta insan, karanlıkta gölge~", new Rect(ox, 108f * s, 320f * s, 20f * s), size, (t - 0.9f) * 30f);
                    if (hit > 0.75f) Box(-200f, 0f, 720f, 180f, new Color(1f, 1f, 1f, (hit - 0.75f) * 3f));
                }
                else
                {
                    // Sinema bantları
                    Box(-200f, 0f, 720f, 14f, Color.black);
                    Box(-200f, 142f, 720f, 40f, Color.black);
                    float x = 160f;
                    if (line.who != null) { Box(125f, 129f, 70f, 13f, new Color(0f, 0f, 0f, 0.8f)); TextFx.Draw(Tag(line.who), new Rect(ox, 130.5f * s, 320f * s, 20f * s), size * 0.85f); }
                    TextFx.Draw(line.text, new Rect(ox + 10f * s, 147f * s, (x * 2f - 20f) * s, 40f * s), size, Shown);
                }
            }
            if (line.set != Set.Title) TextFx.Draw("Space: devam     Esc: atla", new Rect(ox + 190f * s, 3f * s, 126f * s, 10f * s), 5.5f * s, 9999f, true, 0.55f);
        }

        static string Tag(string who) { return who == Hero ? "_" + who + "_" : "~" + who + "~"; }

        void Portrait(string who, float x, float bottom)
        {
            if (who == Hero) { Img("mahkum_bekle_" + (int)(Time.unscaledTime * 4f) % 4, x, bottom, Color.white, 2f); return; }
            float t = Time.unscaledTime, open = Mathf.Repeat(t, 3.1f) < 0.12f ? 0.15f : 1f;
            for (int i = 0; i < 9; i++) Box(x - 22f + i * 2f, 134f + i * 4.4f + Mathf.Sin(t * 2f + i) * 1.5f, 44f - i * 4f * Mathf.Abs(Mathf.Sin(i)), 4.6f, new Color(0.17f, 0.08f, 0.36f, 0.9f));
            for (int e = -1; e <= 1; e += 2) { Box(x + e * 9f - 4f, 152f - 2.5f * open, 8f, 5f * open, new Color(0.88f, 0.78f, 1f)); Box(x + e * 9f - 1f, 152f - 2.5f * open, 2f, 5f * open, new Color(0.25f, 0.1f, 0.5f)); }
        }
    }
}
