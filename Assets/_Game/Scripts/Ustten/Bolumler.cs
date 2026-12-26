using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Ustten
{
    /// Avlu: soldan girilir, sol üstteki merdivenden surlara çıkılır. Sağdaki kamp yasak bölgedir.
    public class AvluBolumu : Bolum
    {
        protected override void Basla() { SahneBaslat(Giris(), () => hedef = "Sol üstteki merdivenden surlara çık"); }

        IEnumerator Giris()
        {
            CameraRig.Look(nokta["kamp"], 60f);
            yield return Ac(0.8f);
            yield return Konus("Joscelin", "Bütün ordu burada...");
            CameraRig.Look(nokta["merdiven"], 60f);
            yield return Konus("Joscelin", "Yukarıdan gitmeliyim.");
        }

        public override void CikisaVardi() { if (Sahnede) return; Ses.Cal("merdiven"); Gecis.Git(Gecis.Surlar); }
    }

    /// Surlar: önce sola gidip generalin odasından kule anahtarı alınır, sonra sağdaki kuleye girilir.
    /// Kuleden alarmla dönülünce askerler solda dizilidir ve kaçış başlar.
    public class SurlarBolumu : Bolum
    {
        bool bulutSoylendi;
        SpriteRenderer kapi;
        readonly List<SusAsker> dizi = new List<SusAsker>();

        protected override bool AskerlerVar { get { return !Game.I.alarm; } }

        protected override void Nesne(string tur, Vector2 at)
        {
            if (tur == "kapi")
            {
                // Kaçış sahnesindeki kulenin aynısı. Kapı boşluğu verilen karenin tam altında biter, oyuncu önünde durur.
                int sira = Level.Order(at.y - 0.8f);
                Vector2 alt = at + new Vector2(0f, -1.5f);
                Level.Draw("Kule", Resources.Load<Sprite>("Kacis/kule"), alt, sira, L.transform);
                kapi = Level.Draw("Kule kapisi", KapiCiz(), alt + new Vector2(0.03f, 1f), sira + 1, L.transform);
                kapi.enabled = !Game.I.alarm;
                Ekle<KuleKapisi>("Kule kapisi", null, at);
            }
            else if (tur == "anahtar" && !Game.I.Var(Anahtar.Kule)) Ekle<BolgeAnahtari>("Kule anahtari", Art.BronzeKey, at).hangi = Anahtar.Kule;
        }

        protected override void Basla()
        {
            if (!Game.I.alarm) { hedef = "Sağdaki kuleye gir"; SahneBaslat(Ac(0.6f), () => { }); return; }
            // Alarm: ay açık kalır, askerler solda dizilir
            if (Bulut.I != null) Bulut.I.dur = true;
            KapiAc();
            var kule = nokta["kule"];
            L.hero.Teleport(Level.Cell(kule));
            for (int i = 0; i < 15; i++)
            {
                int sutun = i / 5, satir = i % 5;
                var a = SusAsker.Ekle(new Vector2(kule.x - 6.2f - sutun * 1.3f - satir % 2 * 0.6f, kule.y - satir), L.transform);
                a.hiz = 3.6f;
                dizi.Add(a);
            }
            var general = SusAsker.Ekle(new Vector2(kule.x - 4.6f, kule.y - 1.8f), L.transform);
            general.cizim = "general";
            general.hiz = 3.6f;
            if (Cizim("general_0") == null) general.GetComponent<SpriteRenderer>().color = new Color(1f, 0.8f, 0.35f); // çizimi gelene kadar altın renkli
            dizi.Add(general);
            Ses.Cal("boru", 0.5f);
            SahneBaslat(Alarm(), () => Gecis.Git(Gecis.Kacis));
        }

        IEnumerator Alarm()
        {
            var h = L.hero;
            CameraRig.Look(h.Pos + new Vector2(-3f, -1f), 60f);
            h.move = Vector2.left * 0.01f; // askerlere döner
            yield return Ac(0.6f);
            h.move = Vector2.zero;
            yield return Konus("General", "Kaçacak yerin kalmadı Kont! Yakalayın onu!");
            yield return Konus("Joscelin", "Tek yol sağ taraf.");
            CameraRig.Look(h.Pos, 0f);
            foreach (var a in dizi) a.Git((Vector2)a.transform.position + Vector2.right * 12f);
            h.move = Vector2.right;
            for (float t = 0f; t < 1.1f; t += Time.deltaTime) { karart = Mathf.InverseLerp(0.6f, 1.1f, t); yield return null; }
        }

        protected override void Update()
        {
            base.Update();
            if (Sahnede || bulutSoylendi || Bulut.I == null || Bulut.I.Sayi == 0) return;
            bulutSoylendi = true;
            Game.I.Say("Joscelin: Ay bulutun ardına girince göremiyorlar.");
        }

        void KapiAc() { if (kapi != null) kapi.enabled = false; }

        // Kulenin kemerli kapı boşluğuna oturan demir kuşaklı ahşap kapı
        static Sprite KapiCiz()
        {
            const int en = 19, boy = 22;
            var t = new Texture2D(en, boy, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            for (int y = 0; y < boy; y++)
                for (int x = 0; x < en; x++)
                {
                    int kose = Mathf.Min(x, en - 1 - x);
                    Color32 c = x % 5 == 4 ? new Color32(58, 32, 20, 255) : x % 5 == 0 ? new Color32(134, 84, 46, 255) : new Color32(108, 64, 35, 255);
                    if (y == 5 || y == 6 || y == 15 || y == 16) c = kose % 4 == 1 ? new Color32(176, 186, 204, 255) : new Color32(98, 108, 128, 255);
                    if (x >= 7 && x <= 11 && y >= 8 && y <= 12) c = x == 9 && y < 11 ? new Color32(40, 26, 14, 255) : new Color32(226, 176, 62, 255); // kilit
                    if (kose + (boy - 1 - y) < 5) c = new Color32(0, 0, 0, 0); // kemerin köşeleri
                    t.SetPixel(x, y, c);
                }
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, en, boy), new Vector2(0.5f, 0f), 16f);
        }

        public void Kapi(KuleKapisi k)
        {
            if (!Game.I.Var(Anahtar.Kule))
            {
                Ses.Cal("kapi_kilitli");
                hedef = "Sola git, generalin odasından anahtarı al";
                Game.I.Say("Joscelin: Kilitli. Anahtar generalin odasında olmalı.");
                return;
            }
            Ses.Cal("kapi_demir");
            KapiAc();
            Gecis.Git(Gecis.Kule);
        }

        public override void AnahtarAlindi(Anahtar a)
        {
            hedef = "Aynı yoldan dön, kulenin kapısını aç";
            Game.I.Say("Kule anahtarı! Şimdi sağdaki kuleye.");
        }
    }

    /// Kulenin tepesi: anahtar bulunur, sandık açılır, harita çıkar ve alarm başlar.
    public class KuleBolumu : Bolum
    {
        bool harita, acildi;
        HaritaSandigi sandik;

        protected override void Nesne(string tur, Vector2 at)
        {
            if (tur == "sandik") sandik = Ekle<HaritaSandigi>("Sandik", Cizim("ceyiz_sandigi", Art.Crate), at);
            else if (tur == "anahtar") Ekle<BolgeAnahtari>("Sandik anahtari", Art.SilverKey, at).hangi = Anahtar.Sandik;
        }

        protected override void Basla() { hedef = "Odayı ara, sandığı aç"; SahneBaslat(Ac(0.6f), () => { }); }

        public override void AnahtarAlindi(Anahtar a) { hedef = "Sandığı aç"; Game.I.Say("Küçük bir anahtar. Sandığın olmalı."); }

        public void Sandik(HaritaSandigi s)
        {
            if (!Game.I.Var(Anahtar.Sandik)) { Ses.Cal("kapi_kilitli"); Game.I.Say("Joscelin: Kilitli. Anahtarı bu odada bir yerde olmalı."); return; }
            SahneBaslat(HaritaSahnesi(), AlarmBasladi);
        }

        IEnumerator HaritaSahnesi()
        {
            sandik.acik = true;
            sandik.view.sprite = Cizim("sandik_acik", sandik.view.sprite);
            Ses.Cal("sandik_ac");
            yield return Bekle(0.7f);
            harita = true;
            Ses.Cal("harita_ac");
            yield return Konus("Joscelin", "Kalenin haritaları... Bir çıkış olmalı.");
            yield return Konus("Joscelin", "Surların sonu... Altından nehir geçiyor!");
            yield return Tus();
            harita = false;
            Ses.Cal("general_bagir", 0.7f);
            bagiris = "TUTSAK KULEDE! YAKALAYIN ONU!";
            yield return Konus("General", "Tutsak kulede! Yakalayın onu!");
        }

        void AlarmBasladi()
        {
            harita = false;
            sandik.acik = acildi = true;
            sandik.view.sprite = Cizim("sandik_acik", sandik.view.sprite);
            hedef = "Merdivenden aşağı in!";
            Ses.Muzik("muzik_kacis");
        }

        public override void CikisaVardi()
        {
            if (Sahnede) return;
            if (!acildi) { Game.I.Say("Joscelin: Haritayı bulmadan inemem."); return; }
            Game.I.alarm = true;
            Ses.Cal("merdiven");
            Gecis.Git(Gecis.Surlar);
        }

        // --- Kaçış haritası: "kacis_haritasi" çizimi gelene kadar geçici bir çizim ---
        static Texture2D gecici;
        protected override void Ekran(float u, float w, GUIStyle yazi)
        {
            if (!harita) return;
            Kutu(new Rect(0, 0, w, Screen.height), new Color(0f, 0f, 0f, 0.7f));
            var s = Cizim("kacis_haritasi");
            var r = new Rect(w * 0.5f - 56f * u, 5f * u, 112f * u, 70f * u);
            if (s != null) { GUI.DrawTexture(r, s.texture, ScaleMode.ScaleToFit); return; }
            GUI.DrawTexture(r, gecici != null ? gecici : gecici = GeciciHarita());
            var st = new GUIStyle(yazi) { fontStyle = FontStyle.Bold };
            st.normal.textColor = new Color(0.25f, 0.13f, 0.06f);
            GUI.Label(new Rect(r.x + 14f * u, r.y + 12f * u, 24f * u, 6f * u), "Kule", st);
            GUI.Label(new Rect(r.x + 42f * u, r.y + 24f * u, 30f * u, 6f * u), "Surlar", st);
            GUI.Label(new Rect(r.x + 84f * u, r.y + 8f * u, 24f * u, 6f * u), "Nehir", st);
            st.normal.textColor = new Color(0.7f, 0.1f, 0.08f);
            GUI.Label(new Rect(r.x + 66f * u, r.y + 42f * u, 24f * u, 6f * u), "Kaçış yeri", st);
        }

        static Texture2D GeciciHarita()
        {
            var t = new Texture2D(160, 100, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            Color kagit = new Color(0.87f, 0.77f, 0.56f), murekkep = new Color(0.3f, 0.17f, 0.09f), su = new Color(0.3f, 0.5f, 0.66f), al = new Color(0.75f, 0.12f, 0.1f);
            for (int y = 0; y < 100; y++)
                for (int x = 0; x < 160; x++)
                {
                    float nehir = 126f + Mathf.Sin(y * 0.09f) * 6f;
                    Color c = kagit * (0.94f + 0.06f * Mathf.PerlinNoise(x * 0.12f, y * 0.12f));
                    c.a = 1f;
                    if (x > nehir && x < nehir + 16f) c = Mathf.Sin(y * 0.7f + x * 0.4f) > 0.8f ? Color.white : su;
                    if (x > 40 && x < 124 && (y == 46 || y == 54 || (y > 54 && y < 58 && x % 8 < 4))) c = murekkep; // sur
                    if (x >= 26 && x <= 42 && y >= 40 && y <= 66 && (x < 28 || x > 40 || y < 42 || y > 64)) c = murekkep; // kule
                    if (x > 44 && x < 116 && y == 50 && x % 6 < 4) c = al; // kaçış yolu
                    if (Mathf.Abs(x - 120) < 5 && (Mathf.Abs(x - 120 - (y - 50)) < 2 || Mathf.Abs(x - 120 + (y - 50)) < 2)) c = al;
                    if (x < 2 || y < 2 || x > 157 || y > 97) c = murekkep;
                    t.SetPixel(x, y, c);
                }
            t.Apply();
            return t;
        }
    }
}
