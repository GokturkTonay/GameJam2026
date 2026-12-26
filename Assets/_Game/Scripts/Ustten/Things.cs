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

    /// Duvar meşalesi: E ile söner ve yanar.
    public class Torch : Thing
    {
        public bool On { get; private set; } = true;
        public float OffTime { get { return On ? 0f : Time.time - offAt; } }
        float offAt;
        /// Işığın çıktığı yer: duvarın hemen önü.
        public Vector2 LightPoint { get { return new Vector2(cell.x, cell.y - 0.7f); } }
        public override string Prompt { get { return On ? "Meşaleyi söndür" : "Meşaleyi yak"; } }
        public override void Use(Hero h) { Set(!On); }
        public void Set(bool on)
        {
            if (On == on) return;
            On = on;
            offAt = Time.time;
            if (!on) Ses.Cal("mesale_sondur");
            L.Refresh();
        }
        void Update() { view.sprite = Art.Torch(On, (int)(Time.time * 6f + cell.x) % 2); }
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
                if (!h.hasHandle) { Game.I.Say("Bu çarkın kol başı yok. Bir yerde olmalı."); return; }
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
            transform.localScale = new Vector3(1f - 0.25f * Mathf.Sin(spin / 0.35f * Mathf.PI), 1f, 1f);
        }
    }

    /// Demir anahtarla açılan kapı.
    public class IronDoor : Thing
    {
        bool open;
        public override bool Blocks { get { return !open; } }
        public override bool BlocksSight { get { return !open; } }
        public override string Prompt { get { return open ? null : L.hero.hasIronKey ? "Kapıyı aç" : "Kapıya bak"; } }
        public override void Use(Hero h)
        {
            if (!h.hasIronKey) { Ses.Cal("kapi_kilitli"); Game.I.Say("Kilitli. Kilidin üstünde üçgen var."); return; }
            open = true;
            Ses.Cal("kapi_demir");
            view.enabled = false;
            L.Refresh();
            Game.I.Say("Üçgen anahtar kilide uydu.");
        }
    }

    /// Üstüne gelince alınan eşya.
    public class Pickup : Thing
    {
        public enum Kind { Handle, IronKey, Jug, Seal }
        public Kind kind;
        void Update()
        {
            transform.position = new Vector2(cell.x, cell.y + 0.15f + 0.07f * Mathf.Sin(Time.time * 3f));
            if (Vector2.Distance(L.hero.Pos, cell) > 0.7f) return;
            var h = L.hero;
            switch (kind)
            {
                case Kind.Handle: h.hasHandle = true; Game.I.Say("Kol başını buldun. Bunu nereye takacaktın?"); break;
                case Kind.IronKey: h.hasIronKey = true; Game.I.Say("Demir anahtar! Sapında üçgen var."); break;
                case Kind.Jug: h.memories++; Game.I.Memory("Süt testisi", "Efsaneye göre su kıtken Harput Kalesi'nin harcına süt katılmış."); break;
                case Kind.Seal: h.memories++; Game.I.Memory("Taş mühür", "Harput Kalesi'nde Urartu döneminden taş mühür bulundu."); break;
            }
            if (kind == Kind.Handle || kind == Kind.IronKey) h.checkpoint = cell;
            if (kind == Kind.IronKey) Ses.Cal("anahtar_al");
            L.things.Remove(this);
            Destroy(gameObject);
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
            view.sortingOrder = onlyDark && visible ? 5001 : -70; // karanlık örtüsünün üstünde parlar
            foreach (var m in marks) { m.color = c; m.sortingOrder = view.sortingOrder; }
            if (visible && shown > 0.9f && Vector2.Distance(L.hero.Pos, front) < 3f) L.hero.LearnClue(symbol, notches);
        }
    }

    public class Exit : Thing
    {
        void Update() { if (Vector2.Distance(L.hero.Pos, cell) < 0.6f) Gecis.Cik(); }
    }
}
