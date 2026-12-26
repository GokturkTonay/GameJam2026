using System.Collections.Generic;
using UnityEngine;

namespace Ustten
{
    /// Bölge sonu düşmanı. Üçü de aynı hareketle yenilir: karanlıkta altına yüz, Q ile çık. Onu karanlıkta bırakmanın yolu değişir.
    /// 1 Zindancı Başı: hücum ederken sütuna çarparsa feneri söner.  2 Muhafız Başı: feneri isle söner.
    /// 3 Cınavız (Harput efsanesindeki zırhlı dev): bulut ayı kapatınca uyuklar.
    /// Haritada: boss tür x,y köşe köşe. Son iki sayı arenadır, içine girince başlar.
    public class Boss : MonoBehaviour
    {
        public enum State { Wait, Stalk, Windup, Charge, Weak, Hurt, Down }

        public int kind;
        public Vector2Int home;
        public RectInt arena;
        public SpriteRenderer view;
        public const int Lives = 3;

        public State Current { get; private set; }
        public int Hits { get; private set; }
        public bool Done { get { return Current == State.Down; } }
        public bool Fighting { get { return Current != State.Wait && Current != State.Down; } }
        public bool Danger { get { return Current == State.Windup || Current == State.Charge; } }
        public Vector2 Pos { get; private set; }
        /// Çevresini aydınlatan fenerin yarıçapı. 0 ise karanlıkta.
        public float Glow { get { return Fighting && kind < 3 && Current != State.Weak ? 2.3f : 0f; } }
        public string Name { get { return kind == 1 ? "Zindancı Başı" : kind == 2 ? "Muhafız Başı" : "Cınavız"; } }
        public float StartedAt { get; private set; }

        /// Yere düşen yanan kandiller: x, y konum, z bitiş zamanı.
        public readonly List<Vector3> fires = new List<Vector3>();
        public const float FireRadius = 1.6f;

        string bark = "";
        float barkFrom, barkUntil;
        public string Bark { get { return Time.time < barkUntil ? bark : ""; } }
        public float BarkFrom { get { return barkFrom; } }

        /// Muhafız Başı'nın feneri yalnız kandil fırlatırken ve hemen sonrasında açıktır.
        bool Exposed { get { return Current == State.Windup || Time.time < openUntil; } }
        float t, cool, calm, openUntil, repathAt, flash;
        bool moving, facesLeft;
        Vector2 dir, last;
        List<Vector2Int> path = new List<Vector2Int>();
        SpriteRenderer lamp, aim;
        LineRenderer ring;
        float ringR = -1f;
        Vector2 ringAt;
        float Size { get { return kind == 1 ? 1.45f : kind == 2 ? 1.4f : 2.3f; } }
        float Reach { get { return kind == 3 ? 2.1f : 1.6f; } }
        Level L { get { return Level.I; } }
        Hero H { get { return Level.I.hero; } }

        void Start()
        {
            Pos = home;
            last = home;
            transform.localScale = new Vector3(Size, Size / Level.Tilt, 1f);
            Level.Draw("Golge", Art.Shadow, transform.position, -60, transform);
            lamp = Level.Draw("Fener", Art.Lantern, Pos, 0, transform);
            aim = Level.Draw("Hucum yonu", Art.White, Pos, -58, transform.parent);
            aim.enabled = false;
            ring = new GameObject("Sarsinti").AddComponent<LineRenderer>();
            ring.material = new Material(Shader.Find("Sprites/Default"));
            ring.loop = true; ring.positionCount = 48; ring.sortingOrder = 5001; ring.widthMultiplier = 0.3f; ring.enabled = false;
            Show(0f);
        }

        void Set(State s) { Current = s; t = 0f; path.Clear(); repathAt = 0f; moving = false; }
        void Talk(string text) { bark = text; barkFrom = Time.time; barkUntil = Time.time + 2.6f; }

        /// Yakalanınca baştan başlar, ama aldığı vuruşlar kalır.
        public void ResetBoss()
        {
            if (!Fighting) return;
            Pos = home; last = home; fires.Clear(); ringR = -1f;
            cool = 1.8f;
            calm = Time.time + 1.2f;
            Set(State.Stalk);
        }

        void Begin()
        {
            StartedAt = Time.time;
            cool = 2.6f;
            calm = Time.time + 2f;
            Gate.Set(8, false);
            CameraRig.Look(home, 1.2f);
            CameraRig.Shake(0.4f);
            Fx.Play(Fx.Sound.Boom, 0.9f);
            Set(State.Stalk);
            Talk(kind == 1 ? "*Hücrene dön, Kont!*" : kind == 2 ? "*Kürsübaşına davetsiz gelinmez!*" : "~Dünyanın sonu geldi mi?~");
            Game.I.Say(kind == 1 ? "Feneri yanarken yanına yüzemezsin. *Hücum ederken* önünde bir ^sütun^ olsun."
                : kind == 2 ? "*Kandil fırlatınca* fenerine ~is~ at. Sönünce gölgeden altına yüz, _Q_ ile çık."
                : "Yere vururken sipere geç veya dal. ^Bulut^ gelince uyuklar: altına yüz, _Q_ ile çık.");
        }

        /// Gölgeden çıkan Joscelin'in vuruşu.
        public void Strike(Vector2 from)
        {
            if (Current != State.Weak || Vector2.Distance(from, Pos) > Reach) return;
            Hits++;
            flash = 1f;
            Fx.Burst(Pos + Vector2.up * 0.8f, 40, new Color(0.7f, 0.5f, 1f), 5f, 0.26f, 0.7f, 0.8f);
            Fx.Burst(Pos + Vector2.up * 0.8f, 16, new Color(1f, 0.85f, 0.4f), 4f, 0.16f, 0.6f, 1f);
            Fx.Play(Fx.Sound.Splat, 0.9f, 0.7f);
            Fx.Play(Fx.Sound.Seen, 0.4f, 0.6f);
            CameraRig.Shake(0.6f);
            if (kind == 1) { var c = Column(Pos, 3f); if (c != null) c.Break(); }
            if (Hits >= Lives) { Fall(); return; }
            Set(State.Hurt);
            openUntil = 0f;
            if (kind == 1) Talk(Hits == 1 ? "*Nereden çıktın sen?!*" : "*Gölge... gölge bu!*");
            else if (kind == 2) Talk(Hits == 1 ? "*Fenerim! Yakın şunu!*" : "*Karanlıkta biri var!*");
            else Talk(Hits == 1 ? "~Süt Kalesi yıkıldı mı?~ _Hayır._" : "~Katır kuzuladı mı?~ _Hayır._");
        }

        void Fall()
        {
            Set(State.Down);
            fires.Clear(); ringR = -1f;
            H.checkpoint = Level.Cell(H.Pos);
            Gate.Set(8, true);
            Fx.Play(Fx.Sound.Boom, 0.9f, 0.8f);
            Talk(kind == 3 ? "~Demek vakit gelmedi. O halde uyurum.~" : kind == 1 ? "Anahtarı al... ~gölgeni~ benden uzak tut!" : "Karanlık beni yendi...");
            if (kind < 3)
            {
                var c = Level.Cell(Pos);
                L.AddPickup(c, kind == 1 ? Pickup.Kind.IronKey : Pickup.Kind.BronzeKey, kind == 1 ? Art.IronKey : Art.BronzeKey);
            }
            else Game.I.Say("_Cınavız_ yeniden uykuya daldı. Son kapı önünde, *koş!*");
        }

        // En yakın sağlam sütun
        Pillar Column(Vector2 p, float within)
        {
            Pillar best = null; float d = within;
            foreach (var x in L.things) { var c = x as Pillar; if (c != null && !c.Broken && Vector2.Distance(c.cell, p) < d) { best = c; d = Vector2.Distance(c.cell, p); } }
            return best;
        }

        /// Is topu yere düştü.
        public void Soot(Vector2 at)
        {
            for (int i = fires.Count - 1; i >= 0; i--) if (Vector2.Distance(at, fires[i]) < 1.5f) fires.RemoveAt(i);
            if (kind != 2 || (Current != State.Stalk && Current != State.Windup) || Vector2.Distance(at, Pos) > 1.5f) return;
            if (!Exposed) { Game.I.Say("Fenerin kapağı kapalı, is tutmadı. *Kandil fırlatırken* kapağını açıyor!"); Fx.Burst(Pos + Vector2.up, 8, new Color(0.8f, 0.85f, 1f), 3f, 0.14f, 0.4f); return; }
            Set(State.Weak);
            Fx.Play(Fx.Sound.Snuff, 0.7f);
            Talk("*Fenerim söndü! Kim var orada?*");
        }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (dt <= 0f) return;
            t += dt; cool -= dt; flash = Mathf.MoveTowards(flash, 0f, dt * 3f);
            moving = false;
            if (Current == State.Wait && arena.Contains(Level.Cell(H.Pos)) && !H.Diving) Begin();
            if (Fighting)
            {
                if (kind == 3) Giant(dt); else Jailer(dt);
                Fires();
                Quake(dt);
                if (Current != State.Weak && Current != State.Hurt && !H.Diving && Vector2.Distance(Pos, H.Pos) < (kind == 3 ? 1.1f : 0.8f)) Game.I.Caught();
            }
            Show(dt);
        }

        /// Testte de kullanılır: feneri şu an sönebilir mi?
        public bool LampOpen { get { return kind == 2 && Exposed; } }

        bool Sees { get { return !H.Diving && L.Clear(Pos, H.Pos) && Vector2.Distance(Pos, H.Pos) < 13f; } }

        // Zindancı Başı ve Muhafız Başı
        void Jailer(float dt)
        {
            switch (Current)
            {
                case State.Stalk:
                    if (Time.time < calm) break; // Joscelin'e toparlanma süresi
                    if (Sees) last = H.Pos;
                    else if (Vector2.Distance(Pos, last) < 1f && cool < -1.5f) { last = Near(H.Pos); cool = 0.4f; } // iz sürer
                    Walk(last, (kind == 1 ? 2.1f : 2.3f) + 0.25f * Hits, dt);
                    if (cool > 0f || !Sees) break;
                    if (kind == 1 && Vector2.Distance(Pos, H.Pos) < 9f || kind == 2) { dir = (H.Pos - Pos).normalized; last = H.Pos; Set(State.Windup); Fx.Play(Fx.Sound.Seen, 0.5f, 0.7f); }
                    break;
                case State.Windup:
                    if (t < (kind == 1 ? 0.85f - 0.08f * Hits : 0.7f)) break;
                    if (kind == 1) { Set(State.Charge); Fx.Play(Fx.Sound.Throw, 0.7f, 0.6f); break; }
                    for (int i = 0; i <= Hits; i++) Hurl(last + (i == 0 ? Vector2.zero : Random.insideUnitCircle * 2.6f));
                    cool = 2.6f - 0.3f * Hits;
                    openUntil = Time.time + 1.3f;
                    Set(State.Stalk);
                    break;
                case State.Charge:
                    var next = Pos + dir * (9.5f + Hits) * dt;
                    moving = true;
                    var hit = Level.Cell(next + dir * 0.45f);
                    if (Random.value < 0.6f) Fx.Add(Pos, -dir + Random.insideUnitCircle, new Color(0.65f, 0.58f, 0.48f, 0.6f), 0.25f, 0.5f);
                    var column = Column(next, 0.95f); // sıyırmak da yeter
                    if (column == null && !L.Solid(hit) && t < 1.8f) { Pos = next; break; }
                    CameraRig.Shake(0.45f);
                    Fx.Play(Fx.Sound.Boom, 0.7f, 1.3f);
                    Fx.Burst(next + dir * 0.5f, 24, new Color(0.7f, 0.65f, 0.55f, 0.8f), 3f, 0.25f, 0.6f);
                    cool = 1.6f;
                    last = Pos;
                    if (column != null) { Set(State.Weak); Talk("*Ah! Fenerim!*"); Game.I.Say("Feneri söndü! ~Gölgeden altına yüz~, _Q_ ile çık."); }
                    else Set(State.Stalk);
                    break;
                case State.Weak:
                    if (t > (kind == 1 ? 4.2f : 3.6f) - 0.3f * Hits) { cool = 1f; last = Pos; Set(State.Stalk); Talk("Yine yandı. *Şimdi görürüm seni.*"); }
                    break;
                case State.Hurt:
                    if (t > 1.4f) { cool = 1.2f; last = H.Pos; Set(State.Stalk); }
                    break;
            }
        }

        // Cınavız: ay açıkken yürür ve yere vurur, bulut gelince uyuklar
        void Giant(float dt)
        {
            bool cloud = L.MoonLevel < 0.35f;
            switch (Current)
            {
                case State.Stalk:
                    if (cloud) { Set(State.Weak); Talk("~Uyku... uyku bastı...~"); break; }
                    if (Time.time < calm) break;
                    if (Sees) last = H.Pos;
                    Walk(last, 1.5f + 0.25f * Hits, dt);
                    if (cool <= 0f) { Set(State.Windup); Fx.Play(Fx.Sound.Seen, 0.5f, 0.45f); }
                    break;
                case State.Windup:
                    if (t < 0.7f) break;
                    ringR = 0.6f; ringAt = Pos;
                    CameraRig.Shake(0.6f);
                    Fx.Play(Fx.Sound.Boom, 1f);
                    Fx.Burst(Pos, 30, new Color(0.7f, 0.68f, 0.6f, 0.8f), 4f, 0.3f, 0.6f);
                    cool = 2.1f - 0.25f * Hits;
                    Set(State.Stalk);
                    break;
                case State.Weak:
                    if (!cloud) { cool = 0.9f; Set(State.Stalk); }
                    break;
                case State.Hurt:
                    if (t > 1.6f) { cool = 1f; Set(State.Stalk); if (cloud) cool = 0.5f; }
                    break;
            }
        }

        // Yerdeki sarsıntı halkası: siperin arkası ve gölgenin içi güvenlidir
        void Quake(float dt)
        {
            ring.enabled = ringR > 0f;
            if (ringR <= 0f) return;
            float before = ringR;
            ringR += 7.5f * dt;
            float d = Vector2.Distance(ringAt, H.Pos);
            if (!H.Diving && d > before - 0.3f && d < ringR + 0.1f && L.Clear(ringAt, H.Pos)) { ringR = -1f; Game.I.Caught(); return; }
            var c = new Color(1f, 0.85f, 0.5f, Mathf.Clamp01((12f - ringR) / 5f));
            ring.startColor = ring.endColor = c;
            for (int i = 0; i < 48; i++) { float a = i * Mathf.PI / 24f; ring.SetPosition(i, ringAt + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * ringR); }
            if (ringR > 12f) ringR = -1f;
        }

        void Hurl(Vector2 at)
        {
            at.x = Mathf.Clamp(at.x, arena.xMin, arena.xMax - 1); at.y = Mathf.Clamp(at.y, arena.yMin, arena.yMax - 1);
            var b = Level.Draw("Kandil", Art.Lantern, Pos, 4990, transform.parent).gameObject.AddComponent<Oil>();
            b.from = Pos + Vector2.up; b.to = at; b.boss = this;
        }

        public void Land(Vector2 at)
        {
            if (!Fighting) return;
            fires.Add(new Vector3(at.x, at.y, Time.time + 3.6f));
            Fx.Burst(at, 20, new Color(1f, 0.6f, 0.2f), 3f, 0.2f, 0.5f, 0.6f);
            Fx.Play(Fx.Sound.Splat, 0.4f, 1.4f);
        }

        void Fires()
        {
            for (int i = fires.Count - 1; i >= 0; i--)
            {
                Vector2 at = fires[i];
                if (Time.time > fires[i].z) { fires.RemoveAt(i); continue; }
                if (Random.value < Time.deltaTime * 40f) Fx.Add(at + Random.insideUnitCircle * 0.5f, new Vector2(Random.Range(-0.2f, 0.2f), Random.Range(1f, 2.2f)), new Color(1f, Random.Range(0.35f, 0.8f), 0.15f), 0.3f, 0.45f);
                if (!H.Diving && Vector2.Distance(at, H.Pos) < 0.65f) { Game.I.Caught(); return; }
            }
        }

        Vector2 Near(Vector2 p) { var c = Level.Cell(p); return arena.Contains(c) ? p : (Vector2)home; }

        void Walk(Vector2 to, float speed, float dt)
        {
            if (Time.time >= repathAt) { path = L.Path(Level.Cell(Pos), Level.Cell(to)); repathAt = Time.time + 0.25f; }
            Vector2 goal = path.Count > 0 ? (Vector2)path[0] : Pos;
            if (path.Count == 0 || !arena.Contains(path[0])) return;
            moving = true;
            if (Mathf.Abs(goal.x - Pos.x) > 0.05f) facesLeft = goal.x < Pos.x;
            Pos = Vector2.MoveTowards(Pos, goal, speed * dt);
            if ((Pos - goal).sqrMagnitude < 0.001f) path.RemoveAt(0);
        }

        void Show(float dt)
        {
            transform.position = Pos + (Current == State.Weak || Current == State.Hurt ? new Vector2(Mathf.Sin(Time.time * (Current == State.Hurt ? 45f : 6f)) * 0.06f, 0f) : Vector2.zero);
            view.sortingOrder = Level.Order(Pos.y - 0.1f);
            // Vuruştan sonra Joscelin iri gövdenin arkasında kaybolmasın
            if ((Current == State.Hurt || Current == State.Down) && Vector2.Distance(Pos, H.Pos) < 2.2f) view.sortingOrder = Mathf.Min(view.sortingOrder, H.view.sortingOrder - 3);
            if (Danger) facesLeft = dir.x < 0f && kind < 3;
            string who = kind == 1 ? "gardiyan_" : "nobetci35_";
            Sprite s = null;
            if (Current == State.Down || (kind == 3 && (Current == State.Weak || Current == State.Wait))) s = kind == 1 ? Art.Frame("gardiyan_uyu_anahtarsiz", 2, Time.time, 1.5f) : Art.Frame("nobetci35_bekle", 4, Time.time, 1.2f);
            else if (Current == State.Charge) s = Art.Frame(who + "kos", 6, Time.time, 16f);
            else if (moving) s = Art.Frame(who + "yuru", 6, Time.time, 7f);
            view.sprite = s ?? Art.Frame(who + "bekle", 4, Time.time, 4f) ?? Art.Guard(0, 0);
            view.flipX = facesLeft;
            // Duruşu: gerilince büzülür, vururken uzar, uyuyunca çöker
            float squash = Current == State.Windup ? 1f + 0.12f * Mathf.Sin(t * 14f) : Current == State.Weak ? 0.92f : Current == State.Down || (kind == 3 && Current == State.Wait) ? 0.8f + 0.02f * Mathf.Sin(Time.time * 1.6f) : 1f;
            transform.localScale = new Vector3(Size * (2f - squash), Size / Level.Tilt * squash, 1f);
            var tint = kind == 3 ? Color.Lerp(new Color(0.42f, 0.45f, 0.62f), new Color(0.72f, 0.88f, 1f), L.MoonLevel) : kind == 2 ? new Color(0.85f, 0.9f, 1f) : Color.white;
            if (Current == State.Weak) tint *= new Color(0.7f, 0.62f, 0.95f);
            if (Current == State.Windup) tint = Color.Lerp(tint, new Color(1f, 0.4f, 0.3f), 0.5f + 0.5f * Mathf.Sin(t * 22f));
            tint = Color.Lerp(tint, new Color(0.8f, 0.6f, 1f), flash);
            tint.a = 1f;
            view.color = tint;

            lamp.enabled = kind < 3 && Current != State.Weak && Current != State.Down;
            lamp.transform.position = Pos + new Vector2(facesLeft ? -0.75f : 0.75f, 0.75f);
            lamp.sortingOrder = view.sortingOrder + 1;
            bool open = kind == 2 && Exposed;
            lamp.transform.localScale = Vector3.one * (open ? 1.1f + 0.25f * Mathf.Sin(Time.time * 18f) : 0.8f);
            lamp.color = open ? Color.white : kind == 2 ? new Color(0.65f, 0.65f, 0.75f) : Color.white;

            // Hücumun yönü yerde görünür
            aim.enabled = kind == 1 && Current == State.Windup;
            if (aim.enabled)
            {
                float d = 0.5f;
                while (d < 14f && !L.Solid(Level.Cell(Pos + dir * d)) && Column(Pos + dir * d, 0.95f) == null) d += 0.2f;
                aim.transform.position = Pos + dir * d * 0.5f;
                aim.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
                aim.transform.localScale = new Vector3(d, 0.7f, 1f);
                bool column = Column(Pos + dir * d, 0.95f) != null;
                aim.color = column ? new Color(0.65f, 0.45f, 1f, 0.35f + 0.2f * Mathf.Sin(t * 20f)) : new Color(1f, 0.25f, 0.2f, 0.25f + 0.15f * Mathf.Sin(t * 20f));
            }
        }
    }

    /// Muhafız Başı'nın fırlattığı kandil: düştüğü yer bir süre yanar, oradaki gölge silinir.
    public class Oil : MonoBehaviour
    {
        public Vector2 from, to;
        public Boss boss;
        float t;
        SpriteRenderer mark;
        void Start() { mark = Level.Draw("Dusecegi yer", Art.Shadow, to, -57, transform.parent); mark.color = new Color(1f, 0.3f, 0.2f, 0.8f); }
        void Update()
        {
            t += Time.deltaTime / 0.75f;
            transform.position = Vector2.Lerp(from, to, t) + Vector2.up * Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI) * 2.2f;
            transform.Rotate(0f, 0f, 500f * Time.deltaTime);
            mark.transform.localScale = Vector3.one * (1.2f + 0.3f * Mathf.Sin(t * 20f));
            if (t < 1f) return;
            boss.Land(to);
            Destroy(mark.gameObject);
            Destroy(gameObject);
        }
    }
}
