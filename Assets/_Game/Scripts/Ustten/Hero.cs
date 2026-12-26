using UnityEngine;
using UnityEngine.InputSystem;

namespace Ustten
{
    /// Joscelin: sekiz yöne yürür, kutu iter ve çeker, Q ile gölgeye dalar.
    public class Hero : MonoBehaviour
    {
        public float runSpeed = 4.6f;
        public SpriteRenderer view;

        [System.NonSerialized] public bool hasHandle, hasIronKey, hasBronzeKey, hasSilverKey, hasClapper;
        [System.NonSerialized] public int memories;
        [System.NonSerialized] public Vector2Int checkpoint;
        /// Hikâyede yakalanınca dönülen yer: sahnenin başı. Zindanda hücrenin önü (Hikaye değiştirir).
        [System.NonSerialized] public Vector2Int baslangic;
        public readonly int[] clues = new int[4]; // clues[sıra] = sembol + 1, 0 = bulunmadı

        // Girdi. external açıkken klavye okunmaz (test için).
        [System.NonSerialized] public bool external, hold;
        [System.NonSerialized] public Vector2 move;
        bool use, dive;
        public void PressUse() { use = true; }
        public void PressDive() { dive = true; }

        public Vector2 Pos { get; private set; }
        public Vector2Int Facing { get; private set; }
        /// Gölgenin içinde yüzüyor: görülmez, yakalanmaz, ses çıkarmaz.
        public bool Diving { get; private set; }
        public Thing Target { get; private set; }

        const float HalfW = 0.28f, HalfH = 0.2f;
        float pushTime, trailAt, stepAt, walk;
        Vector2 slideFrom, slideTo;
        float slide = 1f;
        bool facesLeft;
        Level L { get { return Level.I; } }

        void Awake()
        {
            Pos = transform.position;
            baslangic = checkpoint = Level.Cell(Pos);
            Facing = Vector2Int.down;
        }

        void Start()
        {
            Level.Stand(transform);
            var s = Level.Draw("Golge", Art.Shadow, Pos, -60, transform);
            s.transform.localPosition = new Vector3(0f, 0.02f, 0f);
            CastShadow.Add(view);
            Show(false);
        }

        public void LearnClue(int symbol, int notches) { clues[notches - 1] = symbol + 1; }

        public void Teleport(Vector2Int c) { Pos = c; slide = 1f; Diving = false; Show(false); }

        /// Gövdesi bu kareye değiyor mu?
        public bool Touches(Vector2Int c) { return Mathf.Abs(Pos.x - c.x) < 0.5f + HalfW && Mathf.Abs(Pos.y - c.y) < 0.5f + HalfH; }

        void Update()
        {
            if (Time.timeScale == 0f) return;
            var k = Keyboard.current;
            if (!external && k != null)
            {
                move.x = (k.dKey.isPressed || k.rightArrowKey.isPressed ? 1 : 0) - (k.aKey.isPressed || k.leftArrowKey.isPressed ? 1 : 0);
                move.y = (k.wKey.isPressed || k.upArrowKey.isPressed ? 1 : 0) - (k.sKey.isPressed || k.downArrowKey.isPressed ? 1 : 0);
                hold = k.eKey.isPressed;
                if (k.eKey.wasPressedThisFrame) use = true;
                if (k.qKey.wasPressedThisFrame) dive = true;
            }
            float dt = Mathf.Min(Time.deltaTime, 0.05f);

            if (slide < 1f) // kutuyla birlikte bir kare kayma
            {
                slide = Mathf.Min(1f, slide + dt / Crate.SlideTime);
                Pos = Vector2.Lerp(slideFrom, slideTo, slide);
                use = false;
                Show(true);
                return;
            }

            UpdateDive();
            dive = false;
            if (Diving) { Swim(dt); return; }

            Target = FindTarget();
            bool pressed = use;
            use = false;
            if (pressed && Target != null && !(Target is Crate)) Target.Use(this);

            var crate = L.At(Level.Cell(Pos) + Facing) as Crate;
            if (hold && Target is Crate && crate != null) { Grab(crate); Show(false); return; }

            Vector2 v = move.sqrMagnitude > 1f ? move.normalized : move;
            if (v.sqrMagnitude > 0.01f)
                Facing = Mathf.Abs(v.x) >= Mathf.Abs(v.y) ? new Vector2Int(v.x > 0 ? 1 : -1, 0) : new Vector2Int(0, v.y > 0 ? 1 : -1);
            char ground = L.Ground(Level.Cell(Pos));
            float speed = runSpeed * (ground == ',' ? 0.7f : ground == '~' ? 0.65f : 1f);
            Vector2 before = Pos;
            MoveAxis(new Vector2(v.x * speed * dt, 0f));
            MoveAxis(new Vector2(0f, v.y * speed * dt));
            bool moved = (Pos - before).sqrMagnitude > 1e-7f;

            if (!moved) RoundCorner(v, speed * dt);
            Push(v, moved, dt);
            Steps(ground, moved);
            if (L.IsCheckpoint(Level.Cell(Pos))) checkpoint = Level.Cell(Pos);

            Show(moved);
        }

        // --- Gölgeye dalma ---
        void LateUpdate() { Ses.Golge(Diving && Time.timeScale > 0f, Ink.I != null ? Mathf.Clamp01(Ink.I.Breath / Ink.I.breathTime) : 1f); }

        void UpdateDive()
        {
            if (Diving && Ink.I.Breath <= 0f)
            {
                Surface();
                Noise.Emit(Pos, 4f, '.');
                Game.I.Say("Nefesin bitti, gölgeden çıktın! Dışarıda yeniden dolar.");
            }
            else if (Diving && !Ink.I.Dark(Pos) && !SnapToDark())
            {
                Surface();
                Noise.Emit(Pos, 4f, '.');
                Game.I.Say("Işık seni gölgeden çıkardı!");
            }
            else if (dive && Diving)
            {
                if (L.Solid(Level.Cell(Pos))) Game.I.Say("Parmaklığın altında çıkamazsın.");
                else Surface();
            }
            else if (dive)
            {
                if (Ink.I.Breath < Ink.I.minBreath) Game.I.Say("Nefesin dolmadı, biraz bekle.");
                else if (Ink.I.Dark(Pos) || SnapToDark()) { Diving = true; Splash(); Ses.Cal("golge_dal"); }
                else Game.I.Say("Burada gölge yok. Koyu gölgenin üstüne gel.");
            }
        }

        // Kenarda bir adım farkla ıskalamasın diye çok yakındaki gölgeye çeker.
        bool SnapToDark()
        {
            for (float r = 0.12f; r <= 0.4f; r += 0.12f)
                for (int i = 0; i < 12; i++)
                {
                    float a = i * Mathf.PI / 6f;
                    var p = Pos + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                    if (!Ink.I.Dark(p) || !Free(p)) continue;
                    Pos = p;
                    return true;
                }
            return false;
        }

        void Surface()
        {
            Ses.Cal("golge_cik");
            Diving = false;
            Splash();
            if (L.boss != null) L.boss.Strike(Pos);
            var c = Level.Cell(Pos);
            if (!L.Solid(c)) return;
            // Parmaklığın altında kaldıysa en yakın boş kareye çıkar
            Vector2Int best = checkpoint;
            float bestD = 9f;
            for (int x = -1; x <= 1; x++)
                for (int y = -1; y <= 1; y++)
                {
                    var n = c + new Vector2Int(x, y);
                    float d = Vector2.Distance(Pos, n);
                    if (!L.Solid(n) && d < bestD) { best = n; bestD = d; }
                }
            Pos = best;
        }

        // Dalarken ve çıkarken sıçrayan gölge damlaları
        void Splash()
        {
            Fx.Burst(Pos, 22, new Color(0.45f, 0.3f, 0.9f), 3.2f, 0.24f, 0.45f, 0.8f);
            Fx.Play(Diving ? Fx.Sound.Dive : Fx.Sound.Surface, 0.35f);
            CameraRig.Shake(0.08f);
        }

        void Swim(float dt)
        {
            Target = null;
            use = false;
            Vector2 v = move.sqrMagnitude > 1f ? move.normalized : move;
            if (v.sqrMagnitude > 0.01f)
            {
                Facing = Mathf.Abs(v.x) >= Mathf.Abs(v.y) ? new Vector2Int(v.x > 0 ? 1 : -1, 0) : new Vector2Int(0, v.y > 0 ? 1 : -1);
                // Uzun adım ince gölgeyi atlamasın; ışığa çarpınca kenar boyunca kay
                if (Time.time > trailAt) { trailAt = Time.time + 0.03f; Fx.Add(Pos + Random.insideUnitCircle * 0.2f, -v * 0.6f, new Color(0.7f, 0.55f, 1f, 0.8f), 0.2f, 0.4f); }
                int n = Mathf.CeilToInt(Ink.I.swimSpeed * dt / 0.08f);
                float step = Ink.I.swimSpeed * dt / n;
                for (int i = 0; i < n; i++)
                    foreach (float a in slideAngles)
                    {
                        var p = Pos + (Vector2)(Quaternion.Euler(0f, 0f, a) * v) * step;
                        if (!Ink.I.Dark(p) || !Free(p)) continue;
                        Pos = p;
                        break;
                    }
            }
            if (L.IsCheckpoint(Level.Cell(Pos))) checkpoint = Level.Cell(Pos);
            transform.position = Pos;
            view.sprite = Ink.I.SwimSprite;
            view.sortingOrder = -59;
            view.color = Color.white;
            view.flipX = false;
        }
        static readonly float[] slideAngles = { 0f, 35f, -35f, 65f, -65f };

        bool Free(Vector2 p)
        {
            for (int i = 0; i < 4; i++)
            {
                var c = Level.Cell(p + new Vector2((i & 1) == 0 ? -HalfW : HalfW, i < 2 ? -HalfH : HalfH));
                if (L.Solid(c) && !(Diving && Under(c)) && !Touches(c)) return false;
            }
            return true;
        }

        // Parmaklığın altından yüzülür, boss kapısının altından yüzülmez
        bool Under(Vector2Int c) { var g = L.At(c) as Gate; return g != null && g.group != 8; }

        void MoveAxis(Vector2 d)
        {
            Vector2 p = Pos + d;
            for (int i = 0; i < 4; i++)
            {
                var c = Level.Cell(p + new Vector2((i & 1) == 0 ? -HalfW : HalfW, i < 2 ? -HalfH : HalfH));
                if (L.Solid(c) && !Touches(c)) return;
            }
            Pos = p;
        }

        // Köşeye takılınca önü açık olan karenin ortasına doğru kaydırır.
        void RoundCorner(Vector2 v, float step)
        {
            if ((Mathf.Abs(v.x) > 0.1f) == (Mathf.Abs(v.y) > 0.1f)) return;
            var here = Level.Cell(Pos);
            if (L.Solid(here + Facing)) return;
            if (Facing.x != 0) MoveAxis(new Vector2(0f, Mathf.Clamp(here.y - Pos.y, -step, step)));
            else MoveAxis(new Vector2(Mathf.Clamp(here.x - Pos.x, -step, step), 0f));
        }

        // Kutuya doğru yürümeye devam edince itilir.
        void Push(Vector2 v, bool moved, float dt)
        {
            bool straight = (Mathf.Abs(v.x) > 0.1f) != (Mathf.Abs(v.y) > 0.1f);
            var c = straight && !moved ? L.At(Level.Cell(Pos) + Facing) as Crate : null;
            pushTime = c != null ? pushTime + dt : 0f;
            if (pushTime < 0.12f || !c.CanMove(Facing)) return;
            pushTime = 0f;
            c.Move(Facing);
        }

        // E basılıyken kutu tutulur: ileri itilir, geri çekilir.
        void Grab(Crate c)
        {
            var here = Level.Cell(Pos);
            Vector2Int d = Vector2Int.zero;
            float along = move.x * Facing.x + move.y * Facing.y;
            if (along > 0.5f) d = Facing; else if (along < -0.5f) d = -Facing;
            if (d == Vector2Int.zero || c.Sliding) return;
            if (d == Facing) { if (!c.CanMove(d)) return; }
            else if (L.Solid(here + d) || L.At(here) is Gate) return;
            c.Move(d);
            slideFrom = Pos;
            slideTo = here + d;
            slide = 0f;
        }

        /// Ayağının kaldırdığı toz. Adımlar ses çıkarmaz.
        void Steps(char ground, bool moved)
        {
            if (!moved || Time.time < stepAt) return;
            stepAt = Time.time + 0.28f;
            var dust = ground == '~' ? new Color(0.6f, 0.8f, 1f, 0.7f) : ground == ';' ? new Color(0.8f, 0.45f, 0.3f, 0.8f) : new Color(0.65f, 0.58f, 0.48f, 0.4f);
            for (int i = 0; i < 3; i++) Fx.Add(Pos + Random.insideUnitCircle * 0.15f, new Vector2(Random.Range(-0.6f, 0.6f), Random.Range(0.2f, 0.7f)), dust, 0.13f, 0.35f);
        }

        Thing FindTarget()
        {
            Thing best = null;
            float bestD = 1.35f;
            foreach (var t in L.things)
            {
                if (t.Prompt == null) continue;
                float d = Vector2.Distance(Pos, t.cell);
                if (d < bestD) { bestD = d; best = t; }
            }
            if (best != null) return best;
            var c = L.At(Level.Cell(Pos) + Facing) as Crate;
            return c;
        }

        void Show(bool moving)
        {
            transform.position = Pos;
            view.sortingOrder = Level.Order(Pos.y - 0.1f);
            walk = moving ? walk + Time.deltaTime * 9f : 0f;
            int step = moving ? (int)walk % 2 + 1 : 0;
            if (Facing.x != 0) facesLeft = Facing.x < 0;
            var drawn = moving ? Art.Frame("mahkum_kos", 6, Time.time, 11f)
                : Art.Frame("mahkum_bekle", 4, Time.time, 4f);
            // Yukarı bakarken sırtı görünür, yoksa geri geri yürüyor gibi durur
            var arka = Facing.y > 0 ? Hikaye.Cizim("mahkum_arka_" + (moving ? ((int)(Time.time * 11f) % 6).ToString() : "dur")) : null;
            if (arka != null) drawn = arka;
            view.sprite = drawn != null ? drawn : Art.Hero(Facing.y > 0 ? 1 : Facing.x != 0 ? 2 : 0, step);
            view.flipX = arka == null && (drawn != null ? facesLeft : Facing.x < 0);
            Level.Breathe(transform, moving, 0f);
            view.color = L.IsLit(Pos) ? Color.white : new Color(0.75f, 0.8f, 1f);
        }
    }
}
