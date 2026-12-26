using UnityEngine;

namespace Ustten
{
    /// Kendi işiyle uğraşan gardiyan. Görmesi, duyması ve kovalaması normal nöbetçiyle (Guard) aynıdır.
    public class HikayeGardiyan : Guard
    {
        /// Nobet: yerinde bekler. Uyku: orcik yiyip uyumuştur, hiç uyanmaz. Bileyici: kılıç biler, arada içmeye gider.
        /// Kiler: sırtı dönük çalışır, samandan çıkılmadıkça kalkmaz. Kart: oyuna dalmıştır, hiçbir şeye bakmaz.
        /// Devriye: orta salonda daire çizer.
        public enum Tur { Nobet, Uyku, Bileyici, Kiler, Kart, Devriye }

        public Tur tur;
        public Vector2 bak = Vector2.down;
        public Vector2Int icki;
        /// Devriyenin çizdiği dairenin ortası ve yarıçapları.
        public Vector2 merkez, yaricap;
        public float bilemeSuresi = 9f, icmeSuresi = 2.2f, dinlenme = 2.5f;

        /// Henüz yerinde değil (ara sahnedeki gardiyan masasına dönene kadar).
        [System.NonSerialized] public bool yok;
        /// Ara sahnede: olduğu yerde durur, etrafa bakmaz.
        [System.NonSerialized] public bool sahnede;
        [System.NonSerialized] public Vector2 sahneYeri, sahneBak;
        /// Elindeki orcik çalındı.
        [System.NonSerialized] public bool orcikYok;
        public bool Asleep { get; private set; }
        public bool Down { get; private set; }
        public bool Grinding { get; private set; }
        bool calm = true, thirsty;
        float rest, work, aci;

        bool Working { get { return tur == Tur.Kart || (tur == Tur.Kiler && calm); } }
        bool Blind { get { return yok || Asleep || Down || Working || sahnede || Hikaye.I.Playing; } }
        protected override bool CaresForTorches { get { return !Blind; } }

        protected override void Start()
        {
            base.Start();
            sign.transform.localPosition = new Vector3(0f, 2.15f, 0f); // işaret miğferin üstünde dursun
            if (tur == Tur.Uyku) YakinSes.Ekle(gameObject, "horlama", 6f, () => Asleep);
            if (tur == Tur.Bileyici) YakinSes.Ekle(gameObject, "kilic_bileme", 8f, () => Grinding);
        }

        public override void ResetGuard()
        {
            if (Down) return;
            base.ResetGuard();
            Asleep = tur == Tur.Uyku;
            calm = true;
            thirsty = false;
            rest = work = 0f;
            Face(bak);
            aci = Mathf.PI;
            if (tur == Tur.Devriye) { pos = Nokta(); Face(Vector2.up); }
            if (sahnede) { pos = sahneYeri; Face(sahneBak); }
        }

        public override bool CanSee() { return !Blind && !Hikaye.I.MasaAltinda && base.CanSee(); }

        public override void Hear(Vector2 at, float radius)
        {
            if (yok || Down || sahnede || tur == Tur.Uyku || Working || Hikaye.I.Sessiz(at)) return; // orta salondaki sesler kimseyi çekmez
            if (Grinding) radius *= 0.6f; // bileyi taşının sesi ayak sesini bastırır
            bool reached = Vector2.Distance(pos, at) <= (L.Clear(pos, at) ? radius : radius * 0.6f);
            if (!reached) return;
            rest = 0f;
            base.Hear(at, radius);
        }

        protected override void Update()
        {
            if (yok) { Hide(); return; }
            if (Down) return;
            if (sahnede) { Show(false, Time.deltaTime); return; }
            if (tur == Tur.Kiler && calm && Time.timeScale > 0f && Hikaye.I.SamandanCikti())
            {
                calm = false;
                rest = 0f;
                Game.I.Say("Gardiyan: Kim var orada?! Samandan çıkınca seni duydu.");
                base.Hear(L.hero.Pos, 99f);
            }
            base.Update();
        }

        void Hide() { view.enabled = coneView.enabled = false; sign.text = ""; }

        protected override void PatrolStep(float dt, out bool moving)
        {
            Grinding = false;
            if (tur == Tur.Devriye) { Daire(dt, out moving); return; }
            if (tur == Tur.Bileyici && thirsty)
            {
                if (!GoTo(icki, walkSpeed * dt, out moving)) return;
                if (Vector2.Distance(pos, icki) > 0.6f) { Thirsty(false); return; } // yol kapalı
                Face(Hikaye.I.IckiYeri - pos);
                if (work == 0f) Ses.Cal("icme");
                if ((work += dt) < icmeSuresi) return;
                Thirsty(false);
                if (Hikaye.I.Poisoned) { Ses.Cal("bayilma"); Fall(); }
                return;
            }
            if (!GoTo(patrol[0], walkSpeed * dt, out moving)) { rest = 0f; return; }
            Face(bak);
            rest += dt;
            if (tur == Tur.Kiler && rest >= dinlenme) calm = true;
            if (tur != Tur.Bileyici) return;
            Grinding = true;
            if ((work += dt) < bilemeSuresi) return;
            Thirsty(true);
        }

        Vector2 Nokta() { return merkez + new Vector2(Mathf.Cos(aci) * yaricap.x, Mathf.Sin(aci) * yaricap.y); }

        // Saat yönünde daire çizer. Kovalamadan dönünce daireye en yakın yerinden girer.
        void Daire(float dt, out bool moving)
        {
            if (Vector2.Distance(pos, Nokta()) > 1.2f)
            {
                aci = Mathf.Atan2((pos.y - merkez.y) / yaricap.y, (pos.x - merkez.x) / yaricap.x);
                if (Vector2.Distance(pos, Nokta()) > 1.2f && !GoTo(Level.Cell(Nokta()), walkSpeed * dt, out moving)) return;
            }
            moving = true;
            float egim = new Vector2(Mathf.Sin(aci) * yaricap.x, Mathf.Cos(aci) * yaricap.y).magnitude;
            aci -= walkSpeed * dt / egim;
            Vector2 g = Nokta();
            Face(g - pos);
            pos = Vector2.MoveTowards(pos, g, walkSpeed * 1.5f * dt);
        }

        // Set, eski yolu siler. Yoksa yeni hedefe varmış sayılır.
        void Thirsty(bool on) { thirsty = on; work = 0f; Grinding = false; Set(State.Patrol); }

        void Fall()
        {
            Down = true;
            Grinding = false;
            coneView.enabled = false;
            sign.text = "";
            view.sprite = Pose(0, 0);
            transform.rotation = Quaternion.Euler(0f, 0f, 90f);
            Level.Breathe(transform, false, 0f); // yatınca boyu uzamasın
            view.sortingOrder = Level.Order(pos.y - 0.1f);
            Hikaye.I.Bayildi(Level.Cell(pos), view);
        }

        protected override Sprite Pose(int dir, int step)
        {
            if (tur == Tur.Nobet || tur == Tur.Devriye) return base.Pose(dir, step);
            if (Working && step == 0)
                return Hikaye.Cizim((tur == Tur.Kart ? "gardiyan_kart" : "gardiyan_is") + (int)(Time.time * (tur == Tur.Kart ? 1.1f : 2.4f) + patrol[0].x * 0.37f) % 2, base.Pose(dir, step));
            if (dir == 1 && step > 0) return Hikaye.Cizim("gardiyan_arka_" + step, base.Pose(dir, step)); // yukarı yürürken sırtı görünür
            return Hikaye.Cizim(Asleep ? (orcikYok ? "gardiyan_uyubos" : "gardiyan_uyuorcik") + (int)(Time.time * 1.2f) % 2 : "gardiyan_" + step, base.Pose(dir, step));
        }

        protected override void Show(bool moving, float dt)
        {
            base.Show(moving, dt);
            view.enabled = true;
            coneView.enabled = !Blind;
            if (Asleep)
            {
                view.flipX = false;
                sign.text = (int)(Time.time * 1.2f) % 2 == 0 ? "z" : "zZ";
                sign.color = new Color(0.75f, 0.85f, 1f);
            }
            else if (tur == Tur.Kiler && Working) view.flipX = false; // çizim zaten sola bakıyor
        }
    }
}
