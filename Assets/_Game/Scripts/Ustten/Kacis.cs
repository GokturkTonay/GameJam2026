using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Ustten
{
    /// Surlarda kaçış koşusu (Kacis sahnesi). Joscelin dar surda koşar, yolu kapatan yığınların üstünden atlar.
    /// Sur köşede aşağı döner, oradan da asker gelir: iki yandan sıkışınca surun dibindeki samanlığa atlar,
    /// eşeğe binip ağaçların arasından nehre kaçar, akıntıyla gelen oduna atlayıp uzaklaşır.
    /// Harita (Level) gerekmez. Sahnede Game varsa süre ve bitiş ekranı ondan gelir. Çizimler Art/Resources/Kacis içindedir.
    public class Kacis : MonoBehaviour
    {
        public enum Durum { Giris, Kosu, Yakalandi, Kose, Atlama, Saman, Esek, Kiyi, Su, Bitti }

        [Header("Koşu")]
        [Tooltip("Kutuların geldiği süre (saniye)")] public float sure = 30f;
        [Tooltip("Baştaki hız (kare/saniye)")] public float ilkHiz = 6.5f;
        [Tooltip("Sondaki hız")] public float sonHiz = 10f;
        [Header("Zıplama")]
        public float ziplamaBoyu = 2.6f, ziplamaSuresi = 0.72f;
        [Header("Zorluk")]
        [Tooltip("İki kutu arasında, yere indikten sonra kalan en az süre")] public float nefes = 0.55f;
        [Tooltip("Bu kadar süre çarpmayınca askerler yeniden geride kalır")] public float toparlanma = 9f;

        public Durum Simdi { get; private set; }
        public int Carpma { get; private set; }
        public float Yukseklik { get { return hy; } }
        public float Hiz { get; private set; }

        class Engel { public float d, w; public SpriteRenderer[] r; public bool gecti; }
        class Parca { public SpriteRenderer r; public Vector2 v; public float omur, doner; }

        const float HX = 0f, Boy = 24f, EngelBoyu = 0.75f, YerY = -5.9f, SuY = -6.2f, SurY = -0.875f, KoseOrta = 8.6f; // Joscelin'in ekrandaki yeri, sur parçasının boyu
        const float OdunX = 3.4f, Akinti = 1.6f, IlkOdunY = -10.2f; // odunun kıyıya uzaklığı, akıntının hızı, odunun geldiği yer
        readonly List<Engel> engeller = new List<Engel>();
        readonly List<Parca> parcalar = new List<Parca>();
        readonly List<SpriteRenderer> sur = new List<SpriteRenderer>(), ufuk = new List<SpriteRenderer>(), orta = new List<SpriteRenderer>(), mesale = new List<SpriteRenderer>(), isik = new List<SpriteRenderer>(), asker = new List<SpriteRenderer>(), karsi = new List<SpriteRenderer>();
        static readonly float[] askerY = { 0.9f, 0f, -0.6f, 1.1f, 0.3f, -0.5f, 0.9f, 0f, -0.6f }, askerX = { 0f, 0.5f, 0.1f, 1.4f, 1.9f, 1.5f, 2.8f, 3.3f, 2.9f };
        static readonly float[] siraY = { 1.25f, 0.4f, -0.45f }; // bir yığının üç sırası: yolu boydan boya kapatır
        SpriteRenderer adam, golge, kose, kule, general, sicrama, saman, samanOn, esek, dere, odun;
        readonly List<SpriteRenderer> akinti = new List<SpriteRenderer>();
        readonly List<KeyValuePair<float, SpriteRenderer>> bitki = new List<KeyValuePair<float, SpriteRenderer>>(); // surun dışındaki ağaçlar
        float odunY, koseYol;
        readonly List<SpriteRenderer> cayir = new List<SpriteRenderer>(), yerGolge = new List<SpriteRenderer>();
        Camera cam;
        System.Random zar;
        float yol, zaman, hy, vy, vx, bas, sonraki, bitis, kiyi, ad, geri, sendele, temiz, adim;
        string kim = "", soz = "";
        bool ekili;

        static Sprite C(string ad) { return Resources.Load<Sprite>("Kacis/" + ad); }
        SpriteRenderer Ciz(string ad, float x, float y, int sira) { return Level.Draw(ad, C(ad), new Vector2(x, y), sira, transform); }
        float Ekran(float d) { return HX + d - yol; }

        void Start()
        {
            if (Game.I == null) Time.timeScale = 1f;
            cam = Camera.main;
            cam.orthographic = true;
            cam.orthographicSize = 6.4f;
            cam.backgroundColor = new Color(14 / 255f, 18 / 255f, 32 / 255f);
            for (int i = 0; i < 3; i++) ufuk.Add(Ciz("ufuk", 0f, 7.6f, -300));
            Ciz("ay", 6.5f, 6f, -299);
            for (int i = 0; i < 2; i++) orta.Add(Ciz("orta", 0f, 5.4f, -250));
            for (int i = 0; i < 3; i++) cayir.Add(Ciz("cayir", 0f, 1.9f, -190));
            dere = Ciz("dere", 0f, 1.9f, -189);
            for (int i = 0; i < 16; i++) akinti.Add(Ciz("akinti_" + i % 3, 0f, 20f, -188));
            odun = Ciz("odun_bos", 0f, SuY, 540);
            for (int i = 0; i < 3; i++) sur.Add(Ciz("sur", 0f, SurY, -100));
            kose = Ciz("kose", 0f, KoseY, -99);
            for (int i = 0; i < 3; i++) { mesale.Add(Ciz("mesale_0", 0f, 1.45f, -50)); isik.Add(Ciz("isik", 0f, 2.5f, 500)); }
            kule = Ciz("kule", 0f, 0f, -60);
            for (int i = 0; i < askerX.Length; i++) asker.Add(Ciz(i % 2 == 0 ? "asker_a_dur" : "asker_b_dur", 0f, askerY[i], Sira(askerY[i])));
            for (int i = 0; i < 6; i++) karsi.Add(Ciz(i % 2 == 0 ? "asker_b_dur" : "asker_a_dur", 0f, 20f, 0));
            general = Ciz("general_0", 0f, 0.4f, Sira(0.4f) + 1);
            golge = Level.Draw("Golge", Art.Shadow, new Vector2(HX, 0f), -40, transform);
            for (int i = 0; i < asker.Count + karsi.Count + 1; i++) yerGolge.Add(Level.Draw("Golge", Art.Shadow, new Vector2(0f, 40f), -41, transform));
            adam = Ciz("dur", HX, 0f, Sira(0f));
            sicrama = Ciz("sicrama_0", 0f, SuY, 600);
            sicrama.enabled = false;
            saman = Ciz("saman", 0f, YerY, 510);
            samanOn = Ciz("saman_on", 0f, YerY, 560);
            esek = Ciz("esek_dur", 0f, YerY, 520);
            Basla(Durum.Giris);
        }

        const float KoseY = SurY + 4.25f - 7.75f; // üst kenarı surunkiyle aynı hizada

        // Surun dışı: arkada ve önde ağaç, çalı, taş. Patikanın önü ve dere açık kalır.
        void AgacDik()
        {
            foreach (var b in bitki) Destroy(b.Value.gameObject);
            bitki.Clear();
            var r = new System.Random(7);
            float sol = bitis + 14f, sag = kiyi + 26f, dereSol = kiyi - 2.6f, dereSag = kiyi + 11f;
            float[] sira = { 1.1f, -0.6f, -2.2f, -8.6f }; // son sıra önde
            for (int s = 0; s < sira.Length; s++)
                for (float d = sol + (float)r.NextDouble() * 2f; d < sag; d += 2.3f + (float)r.NextDouble() * (s == 0 ? 1.4f : 3.2f))
                {
                    if (d > dereSol && d < dereSag) continue;
                    double z = r.NextDouble();
                    string ad = s == 3 ? (z < 0.6 ? "cali" : "tas") : z < 0.3 ? "agac_0" : z < 0.55 ? "agac_1" : z < 0.8 ? "agac_2" : z < 0.92 ? "cali" : "tas";
                    float y = sira[s] - (float)r.NextDouble() * 0.9f;
                    bitki.Add(new KeyValuePair<float, SpriteRenderer>(d, Ciz(ad, 40f, y, s == 3 ? 620 : 400 - (int)(y * 10f))));
                }
        }

        void Sil(Engel e) { foreach (var r in e.r) Destroy(r.gameObject); }

        static int Sira(float y) { return Mathf.RoundToInt(-y * 10f); }

        void Basla(Durum d)
        {
            foreach (var e in engeller) Sil(e);
            foreach (var p in parcalar) Destroy(p.r.gameObject);
            engeller.Clear();
            parcalar.Clear();
            zar = new System.Random(1122); // her denemede aynı kutular gelir, oyuncu öğrenebilsin
            yol = zaman = hy = vy = sendele = temiz = 0f;
            ekili = false;
            odunY = IlkOdunY;
            bas = -1f;
            sonraki = 13f;
            bitis = kiyi = float.MaxValue;
            ad = 0f;
            geri = 5.2f;
            Carpma = 0;
            Hiz = 0f;
            kim = soz = "";
            adam.enabled = golge.enabled = true;
            Git(d);
            if (d == Durum.Kosu) Ses.Muzik("muzik_kacis");
        }

        void Git(Durum d) { Simdi = d; adim = 0f; }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.04f);
            DonguSesleri(dt);
            if (dt <= 0f) return;
            var k = Keyboard.current;
            bool bosluk = k != null && (k.spaceKey.wasPressedThisFrame || k.wKey.wasPressedThisFrame || k.upArrowKey.wasPressedThisFrame);
            adim += dt;
            switch (Simdi)
            {
                case Durum.Giris: Giris(bosluk || (k != null && k.enterKey.wasPressedThisFrame)); break;
                case Durum.Kosu: Kosu(dt, bosluk); break;
                case Durum.Yakalandi:
                    geri = Mathf.MoveTowards(geri, 0.9f, 7f * dt);
                    if (adim > 0.8f && bosluk) Basla(Durum.Kosu);
                    break;
                case Durum.Kose: Kose(dt, bosluk); break;
                case Durum.Atlama: Atlama(dt); break;
                case Durum.Saman: Samanlik(dt); break;
                case Durum.Esek: EsekleKac(dt); break;
                case Durum.Kiyi: Kiyida(dt); break;
                case Durum.Su: Suda(dt); break;
                case Durum.Bitti:
                    if (k != null && k.rKey.wasPressedThisFrame) SceneManager.LoadScene(SceneManager.GetActiveScene().name);
                    break;
            }
            Goster(dt);
        }

        // Ayak sesi hıza, arkadaki kalabalık askerlerin yakınlığına göre değişir.
        void DonguSesleri(float dt)
        {
            bool kos = dt > 0f && Simdi == Durum.Kosu, kalabalik = dt > 0f && Simdi >= Durum.Kosu && Simdi <= Durum.Kose;
            Ses.Surekli("kosu", kos && hy <= 0f && sendele <= 0f ? 0.7f : 0f, Mathf.Clamp(Hiz / 7.5f, 0.8f, 1.35f));
            Ses.Surekli("kalabalik_kovala", kalabalik ? Mathf.Lerp(0.5f, 0.2f, Mathf.InverseLerp(1f, 5.2f, geri)) : 0f);
        }
        void OnDestroy() { Ses.SurekliSus(); }

        void Soyle(string ne) { soz = ne; Konusma.Basla("Joscelin", ne); }

        void Giris(bool gec)
        {
            if (gec && bas >= 0f && adim > 0.2f && !Konusma.Bitti) { Konusma.Tamamla(); gec = false; } // ilk basış yazıyı tamamlar
            bool alarm = Game.I != null && Game.I.alarm; // Surlar sahnesinden gelindi, konuşma orada yapıldı
            string[] kimler = alarm ? new[] { "Joscelin" } : new[] { "General", "Joscelin" }, sozler = alarm ? new[] { "Durma, koş!" } : new[] { "Tutsak kulede! Yakalayın onu!", "Yolu kesmişler. Tek kaçış sağ taraf!" };
            int i = (int)bas;
            if (bas < 0f || adim > 2.6f || (gec && adim > 0.2f))
            {
                if (bas >= 0f) Ses.Cal("konusma_gec");
                bas = i = bas < 0f ? 0 : i + 1;
                adim = 0f;
                if (i >= sozler.Length) { kim = soz = ""; Git(Durum.Kosu); Ses.Muzik("muzik_kacis"); return; }
                kim = kimler[i];
                soz = sozler[i];
                Konusma.Basla(kim, soz);
                if (i == 0 && !alarm) { Ses.Cal("general_bagir", 0.6f); Ses.Cal("boru", 0.4f); }
            }
        }

        void Kosu(float dt, bool bosluk)
        {
            zaman += dt;
            float hedef = Mathf.Lerp(ilkHiz, sonHiz, zaman / sure);
            sendele = Mathf.Max(0f, sendele - dt);
            if (sendele > 0f) hedef *= 0.55f;
            Hiz = Mathf.MoveTowards(Hiz, hedef, 14f * dt);
            yol += Hiz * dt;

            // Zıplama. Yere inmeden hemen önce basılırsa da sayılır.
            float g = 8f * ziplamaBoyu / (ziplamaSuresi * ziplamaSuresi);
            bas = bosluk ? 0.13f : bas - dt;
            if (bas > 0f && hy <= 0f && sendele <= 0.2f) { vy = g * ziplamaSuresi * 0.5f; bas = 0f; hy = 0.001f; Ses.Cal("zipla"); Toz(2); }
            if (hy > 0f || vy > 0f)
            {
                hy += vy * dt - 0.5f * g * dt * dt;
                vy -= g * dt;
                if (hy <= 0f) { hy = vy = 0f; Toz(3); }
            }

            KutuKoy();
            foreach (var e in engeller)
            {
                if (e.gecti || Mathf.Abs(e.d - yol) > e.w * 0.5f + 0.18f || hy > EngelBoyu) { if (e.d < yol - 1.5f) e.gecti = true; continue; }
                Carp(e);
                break;
            }

            temiz += dt;
            if (Carpma == 1 && temiz > toparlanma) Carpma = 0;
            geri = Mathf.MoveTowards(geri, Carpma > 0 ? 2.4f : 5.2f, (Carpma > 0 ? 3f : 0.8f) * dt);
if (Simdi == Durum.Kosu && yol >= bitis + KoseOrta - 2f) { Git(Durum.Kose); Soyle("Buradan da geliyorlar! Aşağıda samanlık var..."); }
        }

        // Köşede sıkışır: arkadan ve dönüşten asker gelir. Space ile (ya da biraz bekleyince) aşağıdaki samanlığa atlar.
        void Kose(float dt, bool bosluk)
        {
            if (hy > 0f) { float g = 8f * ziplamaBoyu / (ziplamaSuresi * ziplamaSuresi); vy -= g * dt; hy = Mathf.Max(0f, hy + vy * dt); }
            Hiz = Mathf.MoveTowards(Hiz, 0f, 28f * dt);
            yol = Mathf.Min(yol + Hiz * dt, bitis + KoseOrta + 0.4f);
            geri = Mathf.MoveTowards(geri, 1.7f, 1.5f * dt);
            if (!(bosluk && adim > 0.7f) && adim < 4f) return;
            Git(Durum.Atlama);
            vy = 10f;
            hy = 0.01f;
            ad = koseYol = yol;
            vx = (SamanD - ad) / 1.32f; // düşüş bu kadar sürer
            soz = "";
            Ses.Cal("zipla");
        }

        void KutuKoy()
        {
            while (sonraki < yol + 14f)
            {
                if (zaman >= sure)
                {
                    if (bitis == float.MaxValue) bitis = Mathf.Ceil((yol + 14f) / Boy) * Boy; kiyi = Mathf.Ceil((bitis + KoseOrta + 26f) / 16f) * 16f; // sur bir parça sonra biter
                    if (bitki.Count == 0 || !ekili) { ekili = true; AgacDik(); }
                    return;
                }
                float t = zaman / sure, v = Mathf.Lerp(ilkHiz, sonHiz, t);
                bool cift = t > 0.35f && zar.NextDouble() < 0.4;
                string tur = new[] { "kutu", "fici", "balya" }[zar.Next(3)];
                Koy(tur, sonraki);
                if (cift) { sonraki += 1.5f; Koy(tur, sonraki); }
                sonraki += v * (ziplamaSuresi + nefes + (float)zar.NextDouble() * Mathf.Lerp(0.9f, 0.45f, t));
            }
        }

        // Yolu arkadan öne kapatan üç sıra eşya: yanından geçilmez.
        void Koy(string ad, float d)
        {
            var e = new Engel { d = d, w = 1.2f, r = new SpriteRenderer[3] };
            for (int i = 0; i < 3; i++) e.r[i] = Ciz(ad, 20f, siraY[i], Sira(siraY[i]));
            engeller.Add(e);
        }

        void Carp(Engel e)
        {
            e.gecti = true;
            foreach (var s in e.r) s.enabled = false;
            Ses.Cal("kutu_carp", 0.5f);
            for (int i = 0; i < 14; i++)
                parcalar.Add(new Parca { r = Ciz("parca", Ekran(e.d), 0.2f + i % 3 * 0.6f, 300), v = new Vector2(2f + (float)zar.NextDouble() * 5f, 3f + (float)zar.NextDouble() * 6f), omur = 0.8f, doner = 500f - i * 80f });
            temiz = 0f;
            sendele = 0.55f;
            hy = vy = 0f;
            if (++Carpma < 2) { soz = "Askerler yaklaşıyor! Bir daha çarparsan yakalanırsın."; return; }
            Hiz = 0f;
            Git(Durum.Yakalandi);
            if (Game.I != null) Game.I.KosudaYakalandi(); else Ses.Cal("yakalandin");
        }

        void Toz(int n)
        {
            for (int i = 0; i < n; i++)
                parcalar.Add(new Parca { r = Ciz("toz_" + i % 3, HX - 0.2f - i * 0.25f, 0.1f, 5), v = new Vector2(-Hiz * 0.5f - i, 0.8f + i * 0.4f), omur = 0.3f });
        }

        float SamanD { get { return bitis + 14.2f; } }
        float EsekD { get { return SamanD + 5f; } }

        void Atlama(float dt)
        {
            ad += vx * dt;
            vy -= 21f * dt;
            hy += vy * dt;
            if (hy > YerY + 0.9f) return;
            hy = YerY;
            Git(Durum.Saman);
            Ses.Cal("saman_dus");
            Cop(18);
        }

        // Samanların içinde kaybolur, sonra çıkıp eşeğe yürür.
        void Samanlik(float dt)
        {
            if (adim < 1f) { ad = SamanD; soz = ""; return; }
            if (adim - dt < 1f) { Cop(8); Soyle("Bir eşek! Tam zamanında."); }
            ad = Mathf.MoveTowards(ad, EsekD - 0.2f, 4.4f * dt);
            if (ad < EsekD - 0.25f) return;
            Soyle("Deh! Nehre!");
            Hiz = 0f;
            Git(Durum.Esek);
            Ses.Cal("esek");
        }

        void EsekleKac(float dt)
        {
            Hiz = Mathf.MoveTowards(Hiz, 8.5f, 9f * dt);
            ad += Hiz * dt;
            if (ad < kiyi - 3f) return;
            Git(Durum.Kiyi);
            Soyle("Köprü yok... Akıntıda bir odun var!");
        }

        // Eşekten iner, kıyıya yürür, akıntıyla gelen odunu bekler.
        void Kiyida(float dt)
        {
            odunY += Akinti * dt;
            ad = adim < 0.35f ? kiyi + Mathf.Lerp(-3f, -2f, adim / 0.35f) : Mathf.MoveTowards(ad, kiyi - 0.4f, 3f * dt);
            if (adim < 1.2f || odunY < SuY - 0.6f) return;
            Git(Durum.Su);
            soz = "";
            sicrama.enabled = true;
            Ses.Cal("suya_atlama");
        }

        // Odunun üstüne atlar, akıntıyla uzaklaşır.
        void Suda(float dt)
        {
            odunY += Akinti * dt;
            ad = kiyi + Mathf.Lerp(-0.4f, OdunX, adim / 0.5f);
            if (adim > 4.4f && Simdi == Durum.Su) { Git(Durum.Bitti); if (Game.I != null) Game.I.Win(); else Ses.Muzik("muzik_bitis"); }
        }

        void Cop(int n)
        {
            for (int i = 0; i < n; i++)
                parcalar.Add(new Parca { r = Ciz("saman_cop", Ekran(SamanD) + ((float)zar.NextDouble() - 0.5f) * 2.4f, YerY + 1f, 570), v = new Vector2(((float)zar.NextDouble() - 0.5f) * 8f, 3f + (float)zar.NextDouble() * 6f), omur = 0.9f, doner = 600f - i * 70f });
        }

        void Goster(float dt)
        {
            float t = Time.time;
            bool asagida = Simdi >= Durum.Saman;
            if (asagida && Simdi < Durum.Bitti) yol += ((Simdi >= Durum.Kiyi ? kiyi + 1.5f : ad + 1f) - yol) * (1f - Mathf.Exp(-5f * dt)); // kamera artık onu izler
            else if (Simdi == Durum.Bitti && odunY < 0.6f) odunY += Akinti * dt;
            // Tekrarlanan katmanlar
            int ilk = Mathf.FloorToInt((yol - 12f) / Boy);
            for (int i = 0; i < sur.Count; i++)
            {
                float d = (ilk + i) * Boy;
                sur[i].enabled = d + Boy <= bitis + 0.01f;
                sur[i].transform.position = new Vector2(Ekran(d + Boy * 0.5f), SurY);
                bool var = sur[i].enabled && ilk + i >= 0;
                mesale[i].enabled = isik[i].enabled = var;
                mesale[i].transform.position = new Vector2(Ekran(d + 15f), 1.45f);
                mesale[i].sprite = C("mesale_" + (int)(t * 7f + i) % 2);
                isik[i].transform.position = new Vector2(Ekran(d + 15f), 2.5f);
            }
            kose.enabled = bitis < float.MaxValue;
            kose.transform.position = new Vector2(Ekran(bitis) + 7.5f, KoseY);
            Kaydir(ufuk, yol * 0.04f, 16f, 7.6f);
            Kaydir(orta, yol * 0.16f, 32f, 5.4f);
            int ilkC = Mathf.FloorToInt((yol - 12f) / 16f);
            for (int i = 0; i < cayir.Count; i++)
            {
                cayir[i].transform.position = new Vector2(Ekran((ilkC + i) * 16f + 8f), 1.9f);
            }
            bool son = bitis < float.MaxValue;
            dere.enabled = saman.enabled = samanOn.enabled = esek.enabled = son;
            float dx = Ekran(kiyi);
            dere.transform.position = new Vector2(dx + 4.25f, 1.9f);
            for (int i = 0; i < akinti.Count; i++) // su yukarı, uzağa akar
            {
                akinti[i].enabled = son;
                akinti[i].transform.position = new Vector2(dx + 1.3f + i * 2.9f % 6.2f, -9f + Mathf.Repeat(i * 3.7f + t * Akinti, 10.6f));
            }
            odun.enabled = son && (Simdi == Durum.Kiyi || (Simdi == Durum.Su && adim < 0.5f));
            odun.transform.position = new Vector2(dx + OdunX, odunY + Mathf.Sin(t * 2.4f) * 0.08f);
            foreach (var b in bitki) b.Value.transform.position = new Vector2(Ekran(b.Key), b.Value.transform.position.y);
            saman.transform.position = new Vector2(Ekran(SamanD), YerY);
            samanOn.transform.position = new Vector2(Ekran(SamanD), YerY);
            samanOn.enabled = Simdi == Durum.Saman && adim < 1f;
            if (Simdi != Durum.Esek && son) { esek.sprite = C("esek_dur"); esek.transform.position = new Vector2(Ekran(Simdi > Durum.Esek ? kiyi - 3.2f : EsekD), YerY); }
            else esek.enabled = false;
            kule.transform.position = new Vector2(Ekran(-0.4f), -0.8f);

            foreach (var e in engeller) for (int i = 0; i < 3; i++) e.r[i].transform.position = new Vector2(Ekran(e.d) - 0.12f * i, siraY[i]);
            for (int i = engeller.Count - 1; i >= 0; i--) if (engeller[i].d < yol - 12f) { Sil(engeller[i]); engeller.RemoveAt(i); }
            for (int i = parcalar.Count - 1; i >= 0; i--)
            {
                var p = parcalar[i];
                p.omur -= dt;
                if (p.doner != 0f) { p.v.y -= 24f * dt; p.r.transform.rotation = Quaternion.Euler(0f, 0f, p.doner * p.omur); }
                p.r.transform.position = (Vector2)p.r.transform.position + p.v * dt;
                if (p.omur <= 0f) { Destroy(p.r.gameObject); parcalar.RemoveAt(i); }
            }

            // Askerler
            bool kosuyor = Simdi == Durum.Kosu || (Simdi == Durum.Yakalandi && geri > 1f) || (Simdi == Durum.Kose && geri > 1.75f);
            for (int i = 0; i < asker.Count; i++)
            {
                string tur = i % 2 == 0 ? "asker_a_" : "asker_b_";
                asker[i].sprite = C(tur + (kosuyor ? ((int)(t * 11f + i * 1.7f) % 6).ToString() : "dur"));
                float x = (Simdi >= Durum.Atlama ? Ekran(koseYol) : HX) - geri - askerX[i];
                float hop = Simdi == Durum.Kosu ? Hop(x) : 0f;
                asker[i].transform.position = new Vector2(x, askerY[i] + hop);
                YerGolgesi(i, asker[i], x, askerY[i], hop);
            }
            // Dönüşten gelenler
            bool sikisti = Simdi >= Durum.Kose;
            for (int i = 0; i < karsi.Count; i++)
            {
                karsi[i].enabled = bitis < float.MaxValue;
                float y0 = -2.7f - i / 3 * 1.3f - i % 3 * 0.25f, y = sikisti ? Mathf.MoveTowards(karsi[i].transform.position.y, y0, 6.5f * dt) : -10f - i * 0.6f; // aşağıdan yukarı koşarlar
                karsi[i].transform.position = new Vector2(Ekran(bitis) + 5.2f + i % 3 * 1.7f, y);
                karsi[i].flipX = false;
                YerGolgesi(asker.Count + i, karsi[i], karsi[i].transform.position.x, y, 0f);
                karsi[i].sortingOrder = Sira(y);
                karsi[i].sprite = C((i % 2 == 0 ? "asker_b_" : "asker_a_") + (y < y0 ? ((int)(t * 11f + i * 1.7f) % 6).ToString() : "dur"));
            }
            general.sprite = C("general_" + (int)(t * 2f) % 2);
            general.transform.position = new Vector2(Ekran(-4.4f), 0.4f);
            YerGolgesi(asker.Count + karsi.Count, general, Ekran(-4.4f), 0.4f, 0f);

            // Joscelin
            bool havada = Simdi == Durum.Atlama;
            adam.enabled = !(Simdi == Durum.Saman && adim < 1f);
            golge.enabled = adam.enabled && !havada && Simdi != Durum.Esek && Simdi <= Durum.Kiyi;
            golge.transform.position = new Vector2(asagida ? Ekran(ad) : HX, asagida ? YerY : 0.03f);
            golge.sortingOrder = asagida ? 505 : -40;
            float ay = hy;
            string cizim;
            if (Simdi == Durum.Giris || (Simdi == Durum.Kose && Hiz < 0.5f)) cizim = "dur";
            else if (Simdi == Durum.Yakalandi) cizim = "sendele";
            else if (havada) cizim = vy > 0f ? "atla_0" : "atla_1";
            else if (Simdi == Durum.Saman) cizim = "kos_" + (int)(t * 11f) % 6;
            else if (Simdi == Durum.Esek) cizim = "esek_bin_" + (int)(t * 11f) % 6;
            else if (asagida)
            {
                bool iner = Simdi == Durum.Kiyi && adim < 0.35f, atliyor = Simdi == Durum.Su && adim < 0.5f;
                cizim = iner ? "atla_1" : Simdi == Durum.Kiyi ? (ad < kiyi - 0.45f ? "kos_" + (int)(t * 11f) % 6 : "dur") : atliyor ? (adim < 0.25f ? "atla_0" : "atla_1") : "odun_" + (int)(t * 2.2f) % 2;
                ay = iner ? YerY + (1f - adim / 0.35f) * 0.9f + Mathf.Sin(adim / 0.35f * Mathf.PI) * 0.5f : Simdi == Durum.Kiyi ? YerY
                    : atliyor ? Mathf.Lerp(YerY, odunY, adim / 0.5f) + Mathf.Sin(adim / 0.5f * Mathf.PI) * 1.7f : odunY + Mathf.Sin(t * 2.4f) * 0.08f;
            }
            else cizim = sendele > 0f ? "sendele" : hy > 0f ? (vy > 0f ? "atla_0" : "atla_1") : "kos_" + (int)(yol * 1.55f) % 6;
            adam.sprite = C(cizim);
            float uzak = Simdi >= Durum.Su ? Mathf.Lerp(1f, 0.7f, Mathf.InverseLerp(-5f, 1f, odunY)) : 1f; // uzaklaştıkça küçülür
            adam.transform.localScale = new Vector3(uzak, uzak, 1f);
            adam.transform.position = new Vector2(havada || asagida ? Ekran(ad) : HX, ay);
            adam.sortingOrder = havada || asagida ? 550 : hy > 0.4f ? 60 : Sira(0f);
            adam.flipX = Simdi == Durum.Giris && kim == "General"; // önce askerlere bakar, sonra arkasını döner
            if (sicrama.enabled)
            {
                int f = (int)((adim - 0.45f) * 9f);
                sicrama.transform.position = new Vector2(Ekran(kiyi + OdunX), odunY - 0.2f);
                if (f < 0) sicrama.sprite = null; else if (f < 4) sicrama.sprite = C("sicrama_" + f); else sicrama.enabled = false;
            }

            // Kamera: atlayınca aşağı iner
            Vector3 c = cam.transform.position;
            Vector2 h = Simdi >= Durum.Atlama ? new Vector2(0f, -2.6f) : Simdi == Durum.Kose ? new Vector2(0f, -1.9f) : new Vector2(0f, 0.8f);
            float yum = 1f - Mathf.Exp(-4f * dt);
            cam.transform.position = Simdi < Durum.Kose ? new Vector3(h.x, h.y, -10f) : new Vector3(Mathf.Lerp(c.x, h.x, yum), Mathf.Lerp(c.y, h.y, yum), -10f);
        }

        // Gölge yerde kalır: asker zıplarken küçülür.
        void YerGolgesi(int i, SpriteRenderer kim, float x, float y, float yukseklik)
        {
            yerGolge[i].enabled = kim.enabled;
            yerGolge[i].transform.position = new Vector2(x, y + 0.03f);
            yerGolge[i].transform.localScale = Vector3.one * (1f - 0.18f * yukseklik);
        }

        // Askerler de yığınların üstünden atlar.
        float Hop(float x)
        {
            float h = 0f;
            foreach (var e in engeller) if (e.r[0].enabled) h = Mathf.Max(h, 2.3f * (1f - Mathf.Pow((Ekran(e.d) - x) / 2.3f, 2f)));
            return h;
        }

        static void Kaydir(List<SpriteRenderer> l, float kayma, float boy, float y)
        {
            float x0 = -Mathf.Repeat(kayma, boy);
            for (int i = 0; i < l.Count; i++) l[i].transform.position = new Vector2(x0 + (i - 0.5f) * boy, y);
        }

        // --- Arayüz ---
        static void Kutu(Rect r, Color c) { var o = GUI.color; GUI.color = c; GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = o; }

        void OnGUI()
        {
            if (Game.I != null && Game.I.Current != Game.State.Playing) return;
            float u = Screen.height / 100f, w = Screen.width;
            var yazi = new GUIStyle(GUI.skin.label) { richText = true, fontSize = (int)(3.4f * u), alignment = TextAnchor.MiddleCenter, wordWrap = true };
            yazi.normal.textColor = Color.white;
            var buyuk = new GUIStyle(yazi) { fontSize = (int)(7f * u), fontStyle = FontStyle.Bold };

            if (Simdi == Durum.Giris)
            {
                Kutu(new Rect(0, 80f * u, w, 20f * u), new Color(0f, 0f, 0f, 0.8f));
                var isim = new GUIStyle(yazi) { fontStyle = FontStyle.Bold };
                isim.normal.textColor = kim == "Joscelin" ? new Color(0.65f, 0.85f, 1f) : new Color(1f, 0.6f, 0.45f);
                GUI.Label(new Rect(0, 81f * u, w, 6f * u), kim, isim);
                GUI.Label(new Rect(w * 0.1f, 87f * u, w * 0.8f, 7f * u), Konusma.Goster(soz), yazi);
            }
            else if (Simdi == Durum.Kosu)
            {
                // Nehre kalan yol
                float len = 60f * u, x = w * 0.5f - len * 0.5f, p = Mathf.Clamp01(zaman / sure);
                Kutu(new Rect(x, 4f * u, len, 1.2f * u), new Color(1f, 1f, 1f, 0.25f));
                Kutu(new Rect(x, 4f * u, len * p, 1.2f * u), Carpma > 0 ? new Color(1f, 0.35f, 0.25f) : new Color(1f, 0.75f, 0.3f));
                GUI.Label(new Rect(x + len + u, 1.6f * u, 16f * u, 6f * u), "Nehir", yazi);
                string alt = zaman < 4f ? "Space: yığınların üstünden atla" : Carpma > 0 && temiz < 3f ? soz : bitis < float.MaxValue ? "Surun köşesi göründü!" : "";
                if (alt != "") GUI.Label(new Rect(0, 88f * u, w, 7f * u), alt, yazi);
            }
            else if (Simdi == Durum.Kose)
            {
                Kutu(new Rect(0, 80f * u, w, 20f * u), new Color(0f, 0f, 0f, 0.75f));
                GUI.Label(new Rect(0, 81f * u, w, 7f * u), "Joscelin: " + Konusma.Goster(soz), yazi);
                var tus = new GUIStyle(yazi) { fontStyle = FontStyle.Bold, fontSize = (int)(4.6f * u) };
                tus.normal.textColor = new Color(1f, 0.85f, 0.35f);
                if (adim > 0.7f) GUI.Label(new Rect(0, 88f * u, w, 9f * u), "Space: Aşağı atla!", tus);
            }
            else if ((Simdi == Durum.Saman || Simdi == Durum.Esek || Simdi == Durum.Kiyi) && soz != "")
            {
                var kutu = new Rect(w * 0.2f, (Simdi == Durum.Kiyi ? 22f : 88f) * u, w * 0.6f, 8f * u); // odun alttan gelir, üstünü kapatma
                Kutu(kutu, new Color(0f, 0f, 0f, 0.7f));
                GUI.Label(kutu, "Joscelin: " + Konusma.Goster(soz), yazi);
            }
            else if (Simdi == Durum.Yakalandi)
            {
                Kutu(new Rect(0, 0, w, Screen.height), new Color(0.1f, 0f, 0f, 0.55f));
                GUI.Label(new Rect(0, 30f * u, w, 14f * u), "Yakalandın!", buyuk);
                GUI.Label(new Rect(0, 47f * u, w, 8f * u), "Space: koşuya baştan başla", yazi);
            }
            else if (Simdi == Durum.Bitti)
            {
                Kutu(new Rect(0, 0, w, Screen.height), new Color(0.02f, 0.04f, 0.1f, Mathf.Clamp01(adim * 1.2f) * 0.86f));
                GUI.Label(new Rect(0, 18f * u, w, 14f * u), "Kaleden kaçtın!", buyuk);
                GUI.Label(new Rect(w * 0.12f, 36f * u, w * 0.76f, 40f * u), "Joscelin bir odun parçasına tutunup nehirde gözden kayboldu.\nBelek Gazi geri dönüp Harput'u yeniden aldı.\n\nRivayete göre Joscelin kaçarken Fırat'ı\nşişirilmiş tulumlara tutunarak geçmiş.\n\nBu oyun gerçek olaylardan esinlenen bir kurgudur. Kaçış 1123'te yaşandı.", yazi);
                GUI.Label(new Rect(0, 84f * u, w, 7f * u), "Yeniden koş: R", yazi);
            }
        }
    }
}
