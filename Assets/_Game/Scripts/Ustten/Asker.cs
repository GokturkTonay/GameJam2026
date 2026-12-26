using UnityEngine;

namespace Ustten
{
    /// Avlu ve surlardaki asker. Nobet: yerinde durur, baktığı yönün iki yanını tarar. Gezen: noktalar arasında yürür.
    /// Birkaç Nobet yan yana konunca asker topluluğu olur, birinin görmesi yeter.
    public class Asker : Guard
    {
        public Vector2 bak = Vector2.down;
        [Tooltip("Nöbette başını iki yana çevirme açısı")] public float tarama = 28f;
        float faz;
        State onceki;

        bool Kor { get { return Bolum.I.Sahnede; } }
        protected override bool CaresForTorches { get { return false; } }

        protected override void Start()
        {
            chaseSpeed = 6.8f; // Joscelin'in koşusundan (4.6) hızlı: ay açıkken koşup geçilmesin
            noticeTime = 0.25f;
            faz = patrol[0].x * 1.7f + patrol[0].y;
            base.Start();
            sign.transform.localPosition = new Vector3(0f, 2.15f, 0f);
        }

        public override void ResetGuard() { base.ResetGuard(); if (patrol.Length == 1) Face(bak); }

        /// Siperdeki oyuncuyu yalnız peşindeki asker görür.
        public override bool CanSee() { return !Kor && (Current == State.Chase || !Bolum.I.Siperde(L.hero.Pos)) && base.CanSee(); }
        public override void Hear(Vector2 at, float radius) { if (!Kor) base.Hear(at, radius); }

        protected override void Update()
        {
            if (Kor) { Show(false, Time.deltaTime); return; }
            base.Update();
            if (Current == State.Chase && onceki != State.Chase) // yakındaki arkadaşlarına haber verir
                foreach (var g in L.guards) if (g != this && Vector2.Distance(g.transform.position, pos) < 4.5f) g.Hear(L.hero.Pos, 99f);
            onceki = Current;
        }

        protected override void PatrolStep(float dt, out bool moving)
        {
            if (patrol.Length > 1) { base.PatrolStep(dt, out moving); return; }
            if (GoTo(patrol[0], walkSpeed * dt, out moving)) Face(Quaternion.Euler(0f, 0f, tarama * Mathf.Sin(Time.time * 0.9f + faz)) * bak);
        }
    }

    /// Süs asker: kampta dolaşır, ateş başında oturur, alarmda dizilir. Oyuncuyla ilgilenmez.
    public class SusAsker : MonoBehaviour
    {
        public Vector2[] yol;
        public Vector2 bak = Vector2.right;
        public bool oturan;
        public float hiz = 1.5f;
        /// Bu addaki çizimler kullanılır (ad_0, ad_1, ad_2). Yoksa nöbetçi çizilir.
        public string cizim;
        SpriteRenderer view;
        int hedef;
        float bekle, adim;

        public static SusAsker Ekle(Vector2 at, Transform ust)
        {
            var r = Level.Draw("Sus asker", Art.Guard(0, 0), at, Level.Order(at.y - 0.1f), ust);
            Level.Draw("Golge", Art.Shadow, at, -60, r.transform);
            CastShadow.Add(r);
            var a = r.gameObject.AddComponent<SusAsker>();
            a.view = r;
            a.yol = new[] { at };
            a.bekle = Mathf.Repeat(at.x * 0.73f + at.y * 0.31f, 2f); // hepsi aynı anda yürümesin
            return a;
        }

        public void Git(Vector2 nereye) { yol = new[] { nereye }; hedef = 0; bekle = 0f; }

        void Update()
        {
            if (Time.timeScale == 0f) return;
            Vector2 p = transform.position, d = yol[hedef] - p;
            bool yuruyor = false;
            if ((bekle -= Time.deltaTime) <= 0f)
            {
                yuruyor = d.sqrMagnitude > 0.0004f;
                if (yuruyor) { bak = d.normalized; p = Vector2.MoveTowards(p, yol[hedef], hiz * Time.deltaTime); }
                else if (yol.Length > 1) { hedef = (hedef + 1) % yol.Length; bekle = 1f + Mathf.Repeat(p.x * 1.37f + p.y, 2.5f); }
            }
            transform.position = p;
            view.sortingOrder = Level.Order(p.y - 0.1f);
            adim = yuruyor ? adim + Time.deltaTime * hiz * 3.5f : 0f;
            int kare = yuruyor ? (int)adim % 2 + 1 : 0;
            bool yan = Mathf.Abs(bak.x) >= Mathf.Abs(bak.y);
            view.flipX = bak.x < 0f && yan;
            Level.Breathe(transform, yuruyor, p.x * 3.1f + p.y);
            Sprite s = null;
            if (oturan) { int f = (int)(Time.time * 1.1f + p.x * 0.37f) % 2; s = Bolum.I.Cizim("asker_otur" + f, Bolum.I.Cizim("gardiyan_kart" + f)); }
            else if (cizim != null) s = Bolum.I.Cizim(cizim + "_" + kare);
            else if (yuruyor && !yan && bak.y > 0f) s = Hikaye.Cizim("nobetci_arka_" + (int)(adim * 1.5f) % 6);
            view.sprite = s != null ? s : Art.Guard(yan ? 2 : bak.y > 0f ? 1 : 0, kare);
        }
    }
}
