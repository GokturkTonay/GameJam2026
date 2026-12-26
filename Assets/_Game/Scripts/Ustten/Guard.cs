using System.Collections.Generic;
using UnityEngine;

namespace Ustten
{
    /// Devriye gezer. Işıkta görürse kovalar, sese bakmaya gider, sönen meşaleyi yakar, sonra devriyesine döner.
    public class Guard : MonoBehaviour
    {
        public enum State { Patrol, Noticed, Chase, Search, Investigate, Relight, Sleep }

        public Vector2Int[] patrol;
        [System.NonSerialized] public Vector2Int startLook = Vector2Int.down;
        [System.NonSerialized] public bool sleeper;
        /// Feneri baktığı yeri aydınlatır: önündeki gölge silinir, karanlıkta da görür.
        [System.NonSerialized] public bool lantern;
        public Vector2 Pos { get { return pos; } }
        public Vector2 LookDir { get { return new Vector2(Mathf.Cos(lookAngle * Mathf.Deg2Rad), Mathf.Sin(lookAngle * Mathf.Deg2Rad)); } }
        public SpriteRenderer view;
        public float walkSpeed = 1.9f, chaseSpeed = 3.9f;
        public float viewDistance = 6f, chaseViewDistance = 8f, darkViewDistance = 1.6f;
        [Tooltip("Görüş açısının yarısı")] public float halfAngle = 35f;
        public float noticeTime = 0.5f, loseTime = 0.8f, searchTime = 2.2f, waitTime = 1.1f, relightDelay = 2f;

        public State Current { get; private set; }
        protected Vector2 pos, look = Vector2.down;
        float nextTorchLook;
        float lookAngle = -90f, stateTime, unseen, waited, repathAt, walk, workTime;
        int next;
        bool facesLeft;
        Vector2Int target;
        List<Vector2Int> path = new List<Vector2Int>();
        Torch torch;
        protected TextMesh sign;
        SpriteRenderer lamp;
        Mesh cone;
        protected MeshRenderer coneView;
        protected Level L { get { return Level.I; } }

        protected virtual void Start()
        {
            Level.Draw("Golge", Art.Shadow, transform.position, -60, transform);
            var s = new GameObject("Isaret");
            s.transform.SetParent(transform, false);
            s.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            sign = s.AddComponent<TextMesh>();
            sign.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            sign.fontSize = 48; sign.characterSize = 0.12f; sign.anchor = TextAnchor.MiddleCenter; sign.fontStyle = FontStyle.Bold;
            var sr = s.GetComponent<MeshRenderer>();
            sr.sharedMaterial = sign.font.material;
            sr.sortingOrder = 5002;

            var c = new GameObject("Gorus");
            c.transform.SetParent(transform.parent, false);
            cone = new Mesh();
            c.AddComponent<MeshFilter>().mesh = cone;
            coneView = c.AddComponent<MeshRenderer>();
            coneView.material = new Material(Shader.Find("Sprites/Default")); // URP sprite malzemesi mesh çizmez
            coneView.sortingOrder = 5001;
            ResetGuard();
        }

        public virtual void ResetGuard()
        {
            pos = patrol[0];
            next = patrol.Length > 1 ? 1 : 0;
            waited = unseen = 0f;
            Set(State.Patrol);
            Face(patrol.Length > 1 ? (Vector2)patrol[next] - pos : startLook);
            if (sleeper) Set(State.Sleep);
        }

        [System.NonSerialized] public string bark = "";
        [System.NonSerialized] public float barkFrom, barkUntil;
        static readonly string[] onNotice = { "Kim var orada?", "Orada biri mi var?", "Dur bakayım..." }, onChase = { "*Kaçıyor! Yakalayın!*", "*Dur!*", "*Mahkûm kaçmış!*" },
            onSearch = { "Nereye kayboldu?", "~Gölge~ miydi o?", "Yemin ederim gördüm..." }, onNoise = { "O ses neydi?", "Bir ses duydum." }, onRelight = { "Yine mi söndü bu?", "Rüzgâr herhalde..." };

        void Bark(string[] lines) { bark = lines[Random.Range(0, lines.Length)]; barkFrom = Time.time; barkUntil = Time.time + 1.9f; }

        void Talk(State s)
        {
            if (Time.timeSinceLevelLoad < 0.5f) return;
            bool sakin = Current == State.Patrol || Current == State.Relight;
            if (s == State.Noticed) { Bark(onNotice); if (sakin) Tepki(0, "gardiyan_farketti"); }
            else if (s == State.Chase) { Bark(onChase); Tepki(1, "gardiyan_kovala"); CameraRig.Shake(0.15f); }
            else if (s == State.Search) Bark(onSearch);
            else if (s == State.Investigate) { if (sakin) Tepki(0, "gardiyan_farketti"); if (Time.time > barkUntil) Bark(onNoise); }
            else if (s == State.Relight) Bark(onRelight);
        }

        protected void Set(State s) { if (s != Current) Talk(s); Current = s; stateTime = 0f; path.Clear(); repathAt = 0f; }
        // Birkaç gardiyan aynı anda tepki verirse ses üst üste binmesin.
        static readonly float[] sonTepki = { -1f, -1f };
        static void Tepki(int i, string ad)
        {
            if (Mathf.Abs(Time.unscaledTime - sonTepki[i]) < 0.35f) return;
            sonTepki[i] = Time.unscaledTime;
            Ses.Cal(ad);
        }
        protected void Face(Vector2 d) { if (d.sqrMagnitude > 0.001f) look = d.normalized; }

        public static bool AnyoneSees()
        {
            foreach (var g in Level.I.guards) if (g.CanSee()) return true;
            return false;
        }

        public virtual bool CanSee()
        {
            var h = L.hero;
            if (h.Diving || Current == State.Sleep) return false;
            Vector2 to = h.Pos - pos;
            bool chasing = Current == State.Chase;
            float max = !L.IsLit(h.Pos) ? darkViewDistance : chasing ? chaseViewDistance : viewDistance;
            if (to.magnitude > max) return false;
            if (!chasing && Vector2.Angle(look, to) > halfAngle) return false;
            return L.Clear(pos, h.Pos);
        }

        public virtual void Hear(Vector2 at, float radius)
        {
            if (Current == State.Chase || Current == State.Noticed) return;
            if (!L.Clear(pos, at)) radius *= 0.6f; // duvar sesi boğar
            if (Vector2.Distance(pos, at) > radius) return;
            target = Level.Cell(at);
            if (Current != State.Investigate) Set(State.Investigate);
            repathAt = 0f;
        }

        protected virtual void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (dt <= 0f) return;
            stateTime += dt;
            bool sees = CanSee(), moving = false;

            if (sees && Current != State.Noticed && Current != State.Chase) Set(State.Noticed);
            switch (Current)
            {
                case State.Patrol:
                    if (CaresForTorches && FindDarkTorch()) { Set(State.Relight); workTime = 0f; break; }
                    PatrolStep(dt, out moving);
                    break;
                case State.Noticed:
                    if (sees) { Face(L.hero.Pos - pos); target = Level.Cell(L.hero.Pos); }
                    if (stateTime >= noticeTime) { unseen = 0f; Set(sees ? State.Chase : State.Investigate); }
                    break;
                case State.Chase:
                    if (sees) { unseen = 0f; target = Level.Cell(L.hero.Pos); } else unseen += dt;
                    if (sees && Vector2.Distance(pos, L.hero.Pos) < 1.2f) { Face(L.hero.Pos - pos); pos = Vector2.MoveTowards(pos, L.hero.Pos, chaseSpeed * dt); moving = true; }
                    else GoTo(target, chaseSpeed * dt, out moving);
                    if (unseen >= loseTime) Set(State.Search);
                    break;
                case State.Investigate:
                    if (GoTo(target, walkSpeed * 1.3f * dt, out moving)) Set(State.Search);
                    break;
                case State.Search:
                    lookAngle += Mathf.Sin(stateTime * 3f) * 160f * dt;
                    look = new Vector2(Mathf.Cos(lookAngle * Mathf.Deg2Rad), Mathf.Sin(lookAngle * Mathf.Deg2Rad));
                    if (stateTime >= searchTime) Set(State.Patrol);
                    break;
                case State.Relight:
                    if (torch.On) { Set(State.Patrol); break; }
                    if (GoTo(torch.cell + Vector2Int.down, walkSpeed * 1.2f * dt, out moving))
                    {
                        Face(Vector2.up);
                        if ((workTime += dt) >= 1.2f) { torch.Set(true); Set(State.Patrol); }
                    }
                    break;
            }

            lookAngle = Mathf.MoveTowardsAngle(lookAngle, Mathf.Atan2(look.y, look.x) * Mathf.Rad2Deg, 540f * dt);
            Show(moving, dt);
            if (Current != State.Sleep && !L.hero.Diving && Vector2.Distance(pos, L.hero.Pos) < 0.6f) Game.I.Caught();
        }

        /// Sakinken ne yaptığı. Hikâye gardiyanları (HikayeGardiyan) bunu değiştirir.
        protected virtual void PatrolStep(float dt, out bool moving)
        {
            if (patrol.Length > 1)
            {
                if (GoTo(patrol[next], walkSpeed * dt, out moving) && (waited += dt) >= waitTime) { waited = 0f; next = (next + 1) % patrol.Length; }
                return;
            }
            if (!GoTo(patrol[0], walkSpeed * dt, out moving)) return;
            Face(startLook);
            if (sleeper && (waited += dt) >= waitTime) { waited = 0f; Set(State.Sleep); }
        }

        /// Sönen meşaleyi yakmaya gider mi?
        protected virtual bool CaresForTorches { get { return !sleeper || patrol.Length > 1; } }

        /// O anki çizim. dir: 0 aşağı, 1 yukarı, 2 yan. step 0 ise duruyor.
        protected virtual Sprite Pose(int dir, int step)
        {
            string who = sleeper ? "gardiyan_" : "nobetci35_";
            var drawn = Current == State.Sleep ? Art.Frame(L.hero.hasBronzeKey ? "gardiyan_uyu_anahtarsiz" : "gardiyan_uyu", 2, Time.time, 1.5f)
                : step == 0 ? Art.Frame(who + "bekle", 4, Time.time, 4f)
                : Art.Frame(who + (Current == State.Chase ? "kos" : "yuru"), 6, Time.time, Current == State.Chase ? 12f : 8f);
            return drawn != null ? drawn : Art.Guard(dir, step);
        }

        // Sönmüş meşaleyi yalnız yanına yürüyebiliyorsa yakar.
        bool FindDarkTorch()
        {
            if (Time.time < nextTorchLook) return false;
            nextTorchLook = Time.time + 0.4f;
            foreach (var t in L.things)
            {
                torch = t as Torch;
                if (torch != null && torch.OffTime > relightDelay && Vector2.Distance(pos, torch.LightPoint) < 9f && L.Clear(pos, torch.LightPoint) && Reaches(torch.cell + Vector2Int.down)) return true;
            }
            return false;
        }

        bool Reaches(Vector2Int to)
        {
            var from = Level.Cell(pos);
            var p = L.Path(from, to);
            return from == to || (p.Count > 0 && p[p.Count - 1] == to);
        }

        /// Hedefe varınca (veya daha fazla yaklaşamayınca) true döner.
        protected bool GoTo(Vector2Int to, float step, out bool moving)
        {
            moving = false;
            if (Time.time >= repathAt)
            {
                path = L.Path(Level.Cell(pos), to);
                repathAt = Time.time + 0.3f;
            }
            if (path.Count > 0 && L.Solid(path[0])) { path.Clear(); return false; }
            Vector2 goal = path.Count > 0 ? (Vector2)path[0] : (Vector2)Level.Cell(pos);
            if (path.Count > 0 || (goal - pos).sqrMagnitude > 0.0004f)
            {
                moving = true;
                if (path.Count > 0) Face(goal - pos);
                pos = Vector2.MoveTowards(pos, goal, step);
                if (path.Count > 0 && (pos - goal).sqrMagnitude < 0.0004f) path.RemoveAt(0);
                return false;
            }
            return true;
        }

        protected virtual void Show(bool moving, float dt)
        {
            transform.position = pos;
            view.sortingOrder = Level.Order(pos.y - 0.1f);
            walk = moving ? walk + dt * (Current == State.Chase ? 10f : 6f) : 0f;
            if (Mathf.Abs(look.x) > 0.2f) facesLeft = look.x < 0f;
            view.sprite = Pose(Mathf.Abs(look.x) >= Mathf.Abs(look.y) ? 2 : look.y > 0 ? 1 : 0, moving ? (int)walk % 2 + 1 : 0);
            view.flipX = facesLeft;
            coneView.enabled = Current != State.Sleep;
            if (lantern)
            {
                if (lamp == null) lamp = Level.Draw("Fener", Art.Lantern, pos, 0, transform);
                lamp.enabled = Current != State.Sleep;
                lamp.transform.position = pos + new Vector2(LookDir.x * 0.5f, 0.55f + LookDir.y * 0.15f);
                lamp.sortingOrder = view.sortingOrder + (look.y > 0.5f ? -1 : 1);
            }

            bool alert = Current == State.Noticed || Current == State.Investigate || Current == State.Search;
            sign.text = Current == State.Chase ? "!" : alert ? "?" : Current == State.Relight ? "..." : "";
            sign.color = Current == State.Chase ? new Color(1f, 0.3f, 0.25f) : new Color(1f, 0.85f, 0.3f);
            Color c = Current == State.Chase ? new Color(1f, 0.2f, 0.15f, 0.3f) : alert ? new Color(1f, 0.75f, 0.15f, 0.26f) : lantern ? new Color(1f, 0.8f, 0.35f, 0.3f) : new Color(1f, 0.95f, 0.7f, 0.15f);

            const int n = 28;
            var v = new Vector3[n + 2];
            var col = new Color[n + 2];
            var tri = new int[n * 3];
            v[0] = pos; col[0] = c;
            float max = Current == State.Chase ? chaseViewDistance : viewDistance;
            for (int i = 0; i <= n; i++)
            {
                float a = (lookAngle - halfAngle + 2f * halfAngle * i / n) * Mathf.Deg2Rad, d = 0f;
                var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                while (d < max && !L.Opaque(Level.Cell(pos + dir * (d + 0.1f)))) d += 0.1f;
                v[i + 1] = pos + dir * d;
                col[i + 1] = new Color(c.r, c.g, c.b, c.a * 0.35f);
                if (i < n) { tri[i * 3] = 0; tri[i * 3 + 1] = i + 2; tri[i * 3 + 2] = i + 1; }
            }
            cone.Clear();
            cone.vertices = v; cone.colors = col; cone.triangles = tri;
            cone.RecalculateBounds();
        }
    }
}
