using System.Collections.Generic;
using UnityEngine;

namespace Ustten
{
    /// Haritadaki her eşyanın temeli. Bir kareyi kaplar.
    public abstract class Thing : MonoBehaviour
    {
        public Vector2Int cell;
        public SpriteRenderer view;
        public virtual bool Blocks { get { return false; } }
        public virtual bool BlocksSight { get { return false; } }
        /// E ile ne yapılacağı. null ise kullanılamaz.
        public virtual string Prompt { get { return null; } }
        public virtual void Use(Hero h) { }
        protected Level L { get { return Level.I; } }
        protected bool Occupied { get { return Level.Cell(L.hero.Pos) == cell || L.hero.Touches(cell); } }
    }

    /// İtilen ve çekilen kutu. Işığı ve nöbetçinin görüşünü keser, bastığı zemine göre ses çıkarır.
    public class Crate : Thing
    {
        public const float SlideTime = 0.24f;
        Vector2 from;
        float t = 1f;
        public override bool Blocks { get { return true; } }
        public override bool BlocksSight { get { return true; } }
        public bool Sliding { get { return t < 1f; } }

        public bool CanMove(Vector2Int d)
        {
            var n = cell + d;
            if (Sliding || L.Solid(n) || L.At(n) is Gate || L.At(n) is Pickup || L.At(n) is Exit) return false;
            foreach (var g in L.guards) if (Level.Cell(g.transform.position) == n) return false;
            return true;
        }

        public void Move(Vector2Int d)
        {
            from = cell;
            cell += d;
            t = 0f;
            L.Refresh();
            char k = L.Ground(cell);
            Noise.Emit(cell, k == ',' ? 0f : k == '~' ? 8f : k == ';' ? 10f : 4f, k);
        }

        void Update()
        {
            if (t >= 1f) return;
            t = Mathf.Min(1f, t + Time.deltaTime / SlideTime);
            transform.position = Vector2.Lerp(from, cell, t);
            view.sortingOrder = Level.Order(transform.position.y);
        }
    }

    /// Duvar meşalesi: E ile söner ve yanar. big ise mangaldır: yerde durur, yolu keser ve sönmez.
    public class Torch : Thing
    {
        public bool big;
        public Level.Mask mask;
        SpriteRenderer flame, halo;
        float emberAt;
        public override bool Blocks { get { return big; } }
        public bool On { get; private set; } = true;
        public float OffTime { get { return On ? 0f : Time.time - offAt; } }
        float offAt;
        /// Işığın çıktığı yer: duvarın hemen önü.
        public Vector2 LightPoint { get { return big ? (Vector2)cell : new Vector2(cell.x, cell.y - 0.7f); } }
        public override string Prompt { get { return big ? null : On ? "Meşaleyi söndür" : "Meşaleyi yak"; } }
        public override void Use(Hero h) { Set(!On); }
        public void Set(bool on)
        {
            if (On == on) return;
            On = on;
            offAt = Time.time;
            if (!on) Ses.Cal("mesale_sondur");
            L.Refresh();
            Fx.Play(Fx.Sound.Snuff, 0.5f, on ? 1.5f : 1f);
            if (on) Fx.Burst(transform.position, 12, new Color(1f, 0.6f, 0.2f), 2f, 0.16f, 0.5f, 1f);
            else for (int i = 0; i < 12; i++) Fx.Add((Vector2)transform.position + Random.insideUnitCircle * 0.2f, new Vector2(Random.Range(-0.3f, 0.3f), Random.Range(0.8f, 1.8f)), new Color(0.55f, 0.55f, 0.62f, 0.5f), 0.3f, 1f);
        }
        // Ateşin havadaki ışığı: hafifçe titrer, sönünce kaybolur
        protected void Halo()
        {
            if (halo == null)
            {
                halo = Level.Draw("Hale", Art.Halo, transform.position + new Vector3(0f, big ? 0.75f : 0.35f, 0f), 5001, transform);
                halo.sharedMaterial = Art.GlowMat;
                if (!big) view.sharedMaterial = Art.Plain;
            }
            float k = Mathf.PerlinNoise(Time.time * 5f, cell.x * 3.7f + cell.y);
            halo.enabled = On;
            halo.transform.localScale = Vector3.one * (big ? 1.05f : 0.8f) * (0.94f + 0.12f * k);
            halo.color = new Color(1f, 0.55f, 0.2f, 0.12f + 0.04f * k);
            if (!big) view.color = On ? Color.white : new Color(0.5f, 0.5f, 0.56f);
        }

        void Update()
        {
            Halo();
            // Yükselen kıvılcımlar
            if (On && Time.time > emberAt)
            {
                emberAt = Time.time + Random.Range(0.12f, 0.4f) * (big ? 0.5f : 1f);
                if ((L.hero.Pos - (Vector2)cell).sqrMagnitude < 260f) Fx.Add((Vector2)transform.position + new Vector2(Random.Range(-0.2f, 0.2f), big ? 0.9f : 0.5f), new Vector2(Random.Range(-0.35f, 0.35f), Random.Range(0.7f, 1.5f)), new Color(1f, Random.Range(0.45f, 0.8f), 0.2f), 0.09f, 1f);
            }
            if (big)
            {
                // Çanağın üstünde meşale alevi; çubuğu çanağın arkasında kalır
                if (flame == null) { flame = Level.Draw("Alev", null, transform.position, view.sortingOrder - 1, transform); flame.transform.localPosition = new Vector3(0f, 0.5f, 0f); flame.transform.localScale = new Vector3(1.25f, 1.1f, 1f); flame.sharedMaterial = Art.Plain; }
                flame.sprite = Art.Flame(Time.time + cell.x * 0.37f) ?? Art.Torch(true, (int)(Time.time * 6f) % 2);
                return;
            }
            var s = On ? Art.Frame("mesale_yanan", 6, Time.time + cell.x * 0.37f, 8f) : Art.Named(OffTime < 0.6f ? "mesale_yeni_sondu" : "mesale_sonuk");
            view.sprite = s != null ? s : Art.Torch(On, (int)(Time.time * 6f + cell.x) % 2);
        }
    }

    /// Parmaklık: geçişi keser, görüşü ve ışığı kesmez. group: 0 plaka, 1-3 çarklar, 4 semboller.
    public class Gate : Thing
    {
        public int group;
        public bool Open { get; private set; }
        bool wanted;
        public override bool Blocks { get { return !Open; } }
        public void SetNow(bool open) { wanted = Open = open; Show(); }
        public void Want(bool open) { wanted = open; }

        void Update()
        {
            if (wanted == Open || (!wanted && GroupOccupied())) return; // altında biri varken inmez
            Open = wanted;
            Show();
            Fx.Burst(new Vector2(cell.x, cell.y), 6, new Color(0.7f, 0.65f, 0.55f, 0.7f), 1.6f, 0.18f, 0.5f);
            Fx.Play(Fx.Sound.Gate, 0.35f);
            CameraRig.Shake(0.12f);
            L.Refresh();
        }

        bool GroupOccupied()
        {
            foreach (var t in L.things) { var g = t as Gate; if (g != null && g.group == group && g.Occupied) return true; }
            return false;
        }

        void Show() { view.sprite = Art.Bars(Open); view.sortingOrder = Open ? -72 : Level.Order(cell.y); }

        public static bool IsOpen(int group) { foreach (var t in Level.I.things) { var g = t as Gate; if (g != null && g.group == group) return g.wanted; } return false; }
        public static void Set(int group, bool open) { foreach (var t in Level.I.things) { var g = t as Gate; if (g != null && g.group == group) g.Want(open); } }
        public static Vector2 Middle(int group)
        {
            Vector2 sum = Vector2.zero; int n = 0;
            foreach (var t in Level.I.things) { var g = t as Gate; if (g != null && g.group == group) { sum += g.cell; n++; } }
            return n > 0 ? sum / n : Vector2.zero;
        }
    }

    /// Ağırlık plakası: üstünde kutu veya Joscelin durdukça parmaklık açık kalır.
    public class Plate : Thing
    {
        bool down;
        void Update()
        {
            bool crate = false;
            foreach (var t in L.things) if (t is Crate && t.cell == cell && !((Crate)t).Sliding) crate = true;
            bool now = crate || Level.Cell(L.hero.Pos) == cell;
            if (now == down) return;
            down = now;
            view.sprite = Art.Plate(down);
            Gate.Set(0, down);
            CameraRig.Look(Gate.Middle(0), 0.9f);
            Game.I.Say(!down ? "Üstünden inince parmaklık kapandı. Ağır bir şey gerek." : crate ? "Kutu plakayı basılı tutuyor. Parmaklık açık kaldı." : "Bir parmaklık açıldı.");
        }
    }

    /// Çark: bağlı parmaklıkları tersine çevirir. gates: bit 0, 1, 2 = parmaklık 1, 2, 3.
    public class Wheel : Thing
    {
        public int gates;
        public bool hasHandle = true;
        float spin;
        public override bool Blocks { get { return true; } }
        public override string Prompt { get { return hasHandle ? "Çarkı çevir" : L.hero.hasHandle ? "Kol başını tak" : "İncele"; } }

        public override void Use(Hero h)
        {
            if (!hasHandle)
            {
                if (!h.hasHandle) { Game.I.Say("Bu çarkın kol başı yok. Aşağıda bir hücrede görmüş olabilirsin."); return; }
                h.hasHandle = false;
                hasHandle = true;
                view.sprite = Art.Wheel(true, gates);
                Game.I.Say("Kol başı yerine oturdu. Çark artık döner.");
                return;
            }
            if (spin > 0f) return;
            spin = 0.35f;
            for (int i = 0; i < 3; i++) if ((gates >> i & 1) == 1) Gate.Set(i + 1, !Gate.IsOpen(i + 1));
            Noise.Emit(cell, 4f, '.');
            CameraRig.Look(Gate.Middle(2), 1.3f);
            if (Gate.IsOpen(1) && Gate.IsOpen(2) && Gate.IsOpen(3)) Game.I.Say("Üç parmaklık da kalktı!");
        }

        void Update()
        {
            spin = Mathf.Max(0f, spin - Time.deltaTime);
            transform.localScale = new Vector3(1f - 0.25f * Mathf.Sin(spin / 0.35f * Mathf.PI), 1f / Level.Tilt, 1f);
        }
    }

    /// Anahtarla açılan kapı: demir (üçgen) veya bronz (daire).
    public class IronDoor : Thing
    {
        bool open;
        public bool bronze;
        bool HasKey { get { return bronze ? L.hero.hasBronzeKey : L.hero.hasIronKey; } }
        public override bool Blocks { get { return !open; } }
        public override bool BlocksSight { get { return !open; } }
        public override string Prompt { get { return open ? null : HasKey ? "Kapıyı aç" : "Kapıya bak"; } }
        public override void Use(Hero h)
        {
            if (!HasKey) { Ses.Cal("kapi_kilitli"); Game.I.Say(bronze ? "Kilitli. Bronz bir anahtar gerek. Muhafız Başı'nda olmalı." : "Kilitli. Kilidin üstünde üçgen var."); return; }
            open = true;
            if (!Ses.Cal("kapi_demir")) Fx.Play(Fx.Sound.Door, 0.7f);
            Fx.Burst(cell, 20, new Color(0.7f, 0.6f, 0.45f, 0.8f), 2.2f, 0.22f, 0.6f);
            CameraRig.Shake(0.2f);
            view.enabled = false;
            L.Refresh();
            Game.I.Say(bronze ? "Bronz anahtar kilide uydu. Surlara çıkan kapı açık." : "Üçgen anahtar kilide uydu.");
        }
    }

    /// Üstüne gelince alınan eşya.
    public class Pickup : Thing
    {
        public enum Kind { Handle, IronKey, Jug, Seal, Clapper, Candle, Kursu, Soot, SilverKey, Ice, Relief, BronzeKey }
        public Kind kind;
        void Update()
        {
            transform.position = new Vector2(cell.x, cell.y + 0.15f + 0.07f * Mathf.Sin(Time.time * 3f));
            if (L.hero.Diving || Vector2.Distance(L.hero.Pos, cell) > 0.7f) return;
            var h = L.hero;
            Fx.Burst(cell, 24, new Color(1f, 0.85f, 0.4f), 3f, 0.17f, 0.7f, 0.6f);
            Fx.Play(Fx.Sound.Key, 0.5f);
            switch (kind)
            {
                case Kind.Handle: h.hasHandle = true; Game.I.Say("Kol başını buldun. Bunu nereye takacaktın?"); break;
                case Kind.IronKey: h.hasIronKey = true; Game.I.Say("_Demir anahtar!_ Sapında üçgen var."); break;
                case Kind.Clapper: h.hasClapper = true; Game.I.Say("Çan tokmağını buldun. Avludaki kervan çanına takılır."); break;
                case Kind.Candle: h.memories++; Game.I.Memory("Çıra tabağı", "Efsaneye göre düğün gecesi ay tutulmuş, tabaklara mumlar dikilmiş: Çayda Çıra."); break;
                case Kind.Kursu: h.memories++; Game.I.Memory("Kürsü", "Harput'ta kış geceleri kürsübaşında toplanılır, sohbet edilir, türkü söylenir."); break;
                case Kind.Jug: h.memories++; Game.I.Memory("Süt testisi", "Efsaneye göre su kıtken Harput Kalesi'nin harcına süt katılmış."); break;
                case Kind.Soot: Ink.I.hasSoot = true; Game.I.Say("~İs kesesi!~ Fareyle tıkla (veya F): ışıklı yere gölge boya. Yüzdükçe dolar."); break;
                case Kind.SilverKey: h.hasSilverKey = true; Game.I.Say("^Gümüş anahtar!^ Üç anahtar tamam. Son kapıya!"); break;
                case Kind.BronzeKey: h.hasBronzeKey = true; Game.I.Say("_Bronz anahtar_ sende. Surlara çıkan kapı yukarıda."); break;
                case Kind.Ice: h.memories++; Game.I.Memory("Buz parçası", "Harput'taki Buzluk Mağarası'nda buz yazın oluşur, kışın erir."); break;
                case Kind.Relief: h.memories++; Game.I.Memory("Kabartma parçası", "2016'da Harput'ta, bir kuşatmayı anlatan yaklaşık 4 bin yıllık kabartma bulundu."); break;
                case Kind.Seal: h.memories++; Game.I.Memory("Taş mühür", "Harput Kalesi'nde Urartu döneminden taş mühür bulundu."); break;
            }
            if (kind == Kind.Handle || kind == Kind.IronKey || kind == Kind.Clapper || kind == Kind.Soot || kind == Kind.SilverKey || kind == Kind.BronzeKey) h.checkpoint = cell;
            if (kind == Kind.IronKey) Ses.Cal("anahtar_al");
            L.things.Remove(this);
            Destroy(gameObject);
        }
    }

    /// Kervan çanı: tokmağı takılınca çalınır, çok uzaktan duyulur ve nöbetçiyi yerinden çeker.
    public class Bell : Thing
    {
        public float radius = 26f;
        bool ready;
        float swing;
        public override bool Blocks { get { return true; } }
        public override string Prompt { get { return ready ? "Çanı çal" : L.hero.hasClapper ? "Tokmağı tak" : "İncele"; } }

        public override void Use(Hero h)
        {
            if (!ready)
            {
                if (!h.hasClapper) { Game.I.Say("Kervan çanı. Tokmağı yok, bu haliyle çalmaz."); return; }
                h.hasClapper = false;
                ready = true;
                view.sprite = Art.Bell(true);
                Game.I.Say("Tokmak yerinde. Çalınca nöbetçi buraya gelir, önce saklanacak yerini seç.");
                return;
            }
            if (swing > 0f) return;
            swing = 1.2f;
            Noise.Emit(cell, radius, '.');
        }

        void Update()
        {
            swing = Mathf.Max(0f, swing - Time.deltaTime);
            transform.localRotation = Quaternion.Euler(0f, 0f, 9f * swing * Mathf.Sin(swing * 22f));
        }
    }

    /// Tüccar yükü: yolu, ışığı ve görüşü keser. Yerinden oynamaz.
    public class Load : Thing
    {
        public override bool Blocks { get { return true; } }
        public override bool BlocksSight { get { return true; } }
    }

    /// Sütun: ışığı keser. Zindancı Başı çarpınca feneri söner, yediği vuruşta sütun yıkılır.
    public class Pillar : Load
    {
        public bool Broken { get; private set; }
        public override bool Blocks { get { return !Broken; } }
        public override bool BlocksSight { get { return !Broken; } }
        public void Break()
        {
            Broken = true;
            view.sprite = Art.Named("moloz") ?? Art.Shadow;
            view.sortingOrder = -70;
            Fx.Burst(cell, 40, new Color(0.7f, 0.66f, 0.56f, 0.9f), 3.5f, 0.32f, 0.9f);
            L.Refresh();
        }
    }

    /// Uyuyan gardiyanın belindeki bronz anahtar. Yalnız gardiyan uyurken alınır.
    public class SleeperKey : Thing
    {
        public Guard guard;
        public override string Prompt { get { return guard != null && guard.Current == Guard.State.Sleep && !L.hero.hasBronzeKey ? "Anahtarı sessizce al" : null; } }
        public override void Use(Hero h)
        {
            h.hasBronzeKey = true;
            Fx.Burst(cell, 24, new Color(1f, 0.75f, 0.35f), 3f, 0.17f, 0.7f, 0.6f);
            Fx.Play(Fx.Sound.Key, 0.35f);
            Game.I.Say("_Bronz anahtar_ sende. Gardiyanı uyandırmadan uzaklaş.");
        }
    }

    /// Dört sembollü plaka: duvarlardaki çentik sırasıyla basılır.
    public class SymbolPlate : Thing
    {
        public int symbol;
        public SpriteRenderer icon;
        static readonly int[] order = { 2, 0, 3, 1 };
        static readonly Color idle = new Color(0.16f, 0.15f, 0.2f), wrong = new Color(1f, 0.25f, 0.2f), right = new Color(0.1f, 0.35f, 0.15f);
        public static int progress;
        static int fails;
        static float wrongUntil;
        bool on, pressed;

        void Awake() { progress = fails = 0; wrongUntil = 0f; }

        void Update()
        {
            bool now = Level.Cell(L.hero.Pos) == cell;
            if (now && !on && !pressed && progress < order.Length && Time.time > wrongUntil) Press();
            on = now;
            if (progress == 0) pressed = false;
            view.sprite = Art.Plate(pressed);
            icon.color = Time.time < wrongUntil ? wrong : pressed ? right : idle;
        }

        void Press()
        {
            if (order[progress] != symbol)
            {
                progress = 0;
                fails++;
                wrongUntil = Time.time + 0.8f;
                Game.I.Say(fails < 2 ? "Yanlış sıra. Plakalar sıfırlandı." : "Duvarlardaki sembollerin altındaki çentikleri say. Bazıları yalnız karanlıkta parlar.");
                return;
            }
            pressed = true;
            progress++;
            if (progress < order.Length) return;
            Gate.Set(4, true);
            L.hero.checkpoint = cell;
            CameraRig.Look(Gate.Middle(4), 1.3f);
            Game.I.Say("Çıkışın parmaklığı kalktı!");
        }
    }

    /// Duvar ipucu. onlyDark: sütlü harçla yazılmıştır, yalnız karanlıkta parlar.
    public class Clue : Thing
    {
        public int symbol, notches;
        public bool onlyDark;
        public readonly List<SpriteRenderer> marks = new List<SpriteRenderer>();
        float shown;
        void Update()
        {
            Vector2 front = new Vector2(cell.x, cell.y - 0.7f);
            bool lit = L.IsLit(front), visible = lit != onlyDark;
            shown = Mathf.MoveTowards(shown, visible ? 1f : 0f, Time.deltaTime * 3f);
            Color c = onlyDark ? new Color(0.72f, 1f, 1f) : new Color(0.2f, 0.07f, 0.05f);
            c.a = Mathf.Lerp(0.06f, 1f, shown);
            view.color = c;
            view.sortingOrder = onlyDark && visible ? 5001 : Level.Order(cell.y - 0.5f) + 2; // karanlık örtüsünün üstünde parlar
            foreach (var m in marks) { m.color = c; m.sortingOrder = view.sortingOrder; }
            if (visible && shown > 0.9f && Vector2.Distance(L.hero.Pos, front) < 3f) L.hero.LearnClue(symbol, notches);
        }
    }

    /// Son kapı: üç anahtarı birden ister. İki kare genişliğindedir.
    public class FinalDoor : Thing
    {
        public SpriteRenderer gate;
        static float openedAt;
        void Awake() { openedAt = -1f; }
        public override bool Blocks { get { return openedAt < 0f; } }
        public override bool BlocksSight { get { return openedAt < 0f; } }
        public override string Prompt { get { return openedAt >= 0f ? null : "Üç anahtarı tak"; } }
        public override void Use(Hero h)
        {
            if (L.boss != null && !L.boss.Done) { Game.I.Say("*Cınavız ayakta!* O uyumadan kilitlerle uğraşamazsın."); return; }
            int n = (h.hasIronKey ? 1 : 0) + (h.hasBronzeKey ? 1 : 0) + (h.hasSilverKey ? 1 : 0);
            if (n < 3) { Game.I.Say("Üç kilit var, sende " + n + " anahtar. Gümüş anahtar burçta."); return; }
            openedAt = Time.time;
            Fx.Play(Fx.Sound.Boom, 0.9f);
            CameraRig.Shake(0.5f);
            Fx.Burst(cell, 40, new Color(0.75f, 0.65f, 0.5f, 0.8f), 4f, 0.28f, 0.9f);
            L.Refresh();
            Noise.Emit(cell, 14f, '.');
            Game.I.Say("Üç kilit de açıldı. *Koş!*");
        }
        void Update() { if (openedAt >= 0f) gate.sprite = Art.Named("son_kapi_acik") ?? Art.Named(Time.time - openedAt < 0.35f ? "kale_kapi_1" : "kale_kapi_2"); }
    }

    public class Exit : Thing
    {
        void Update() { if (Vector2.Distance(L.hero.Pos, cell) < 0.6f) Gecis.Cik(); }
    }
}
