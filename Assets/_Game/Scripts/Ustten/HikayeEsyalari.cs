using UnityEngine;

namespace Ustten
{
    /// Süs eşyası. engel ise üstünden geçilmez.
    public class Sus : Thing
    {
        public bool engel;
        public override bool Blocks { get { return engel; } }
    }

    /// Açılmayan hücre parmaklığı. Gölgeden de geçilmez. soz varsa arkasındaki tutsakla konuşulur.
    public class HucreParmakligi : Thing
    {
        public string soz;
        public override bool Blocks { get { return true; } }
        public override string Prompt { get { return string.IsNullOrEmpty(soz) ? null : "Tutsakla konuş"; } }
        public override void Use(Hero h) { Game.I.Say(soz); Hikaye.I.Konustu(); }
    }

    /// Joscelin'in hücre kapısı: gardiyandan çalınan anahtarla açılır.
    public class HucreKapisi : Thing
    {
        bool open;
        public override bool Blocks { get { return !open; } }
        public override string Prompt { get { return open ? null : "Hücre kapısını aç"; } }
        public override void Use(Hero h)
        {
            if (!Hikaye.I.HasCellKey) { Ses.Cal("kapi_kilitli"); Game.I.Say("Kilitli."); return; }
            open = true;
            Ses.Cal("kapi_parmaklik");
            view.sprite = Art.Bars(true);
            view.sortingOrder = -72;
            L.Refresh();
            Hikaye.I.KapiAcildi();
        }
    }

    /// Kilerdeki raf: uyku otu buradan alınır.
    public class ZehirRafi : Thing
    {
        public override string Prompt { get { return Hikaye.I.HasPoison || Hikaye.I.Poisoned ? null : "Uyku otunu al"; } }
        public override void Use(Hero h) { Hikaye.I.ZehirAlindi(); h.checkpoint = Level.Cell(h.Pos); }
    }

    /// Bileyicinin dibek kahvesi. Uyku otu katılırsa gardiyan bir sonraki içişinde bayılır.
    public class DibekKahvesi : Thing
    {
        public override bool Blocks { get { return true; } }
        public override string Prompt { get { return Hikaye.I.Poisoned ? null : Hikaye.I.HasPoison ? "Uyku otunu dibek kahvesine kat" : "Dibek kahvesine bak"; } }
        public override void Use(Hero h)
        {
            if (Hikaye.I.HasPoison) Hikaye.I.ZehirKatildi();
            else Game.I.Say("Mis gibi dibek kahvesi. Bileyici arada kalkıp içiyor, içine bir şey katabilsem...");
        }
    }

    /// Bayılan gardiyanın üstündeki avlu anahtarı.
    public class BayginAnahtari : Thing
    {
        bool taken;
        public override string Prompt { get { return taken ? null : "Gardiyanın anahtarını al"; } }
        public override void Use(Hero h)
        {
            taken = true;
            Ses.Cal("anahtar_al");
            h.hasIronKey = true;
            h.checkpoint = Level.Cell(h.Pos);
            Hikaye.I.AnahtarAlindi();
        }
    }

    /// Söndürülemeyen ışık: orta salon hep aydınlık kalsın. gizli ise yalnız ışığı vardır.
    public class SonmezMesale : Torch
    {
        public bool gizli;
        public override string Prompt { get { return null; } }
        void Update() { if (!gizli) view.sprite = Art.Torch(true, (int)(Time.time * 6f + cell.x) % 2); }
    }

    /// Altına saklanılan masanın bir karesi. Işığı ve görüşü kesmez.
    public class SaklanmaMasasi : Thing
    {
        public bool sag;
        public override bool Blocks { get { return true; } }
        public override string Prompt { get { return Hikaye.I.MasaAltinda ? "Masanın altından çık" : "Masanın altına saklan"; } }
        public override void Use(Hero h) { if (Hikaye.I.MasaAltinda) Hikaye.I.MasadanCik(Vector2Int.zero); else Hikaye.I.MasayaGir(this); }
        public void Goster(bool dolu) { view.sprite = Hikaye.Cizim(!dolu ? "salonmasa" : sag ? "salonmasa_sag" : "salonmasa_sol", Art.Crate); }
    }

    /// Uyuyan gardiyanın elindeki orcik. E ile çalınır, Harput hatırası sayılır.
    public class ElindekiOrcik : Thing
    {
        public HikayeGardiyan sahibi;
        public override string Prompt { get { return sahibi.yok || sahibi.orcikYok ? null : "Orciğini çal"; } }
        public override void Use(Hero h)
        {
            sahibi.orcikYok = true;
            h.memories++;
            Ses.Cal("hatira", 0.5f);
            Ses.Cal("joscelin_gul");
            Game.I.Say("Joscelin: Hani vermiyordun? Nam nam nam.");
            Game.I.Memory("Orcik", "Harput'un meşhur tatlısı: ipe dizilen cevizler pekmezli bulamaca batırılıp kurutulur.");
        }
    }

    /// Harput hatırası: üstüne gelince alınır, kısa bilgisi çıkar, süre o sırada durur. İsteğe bağlıdır.
    /// Haritada: //hatira çizim yer Başlık | Yazı
    public class HarputHatirasi : Thing
    {
        public string baslik, yazi;

        public static void Ekle(string satir)
        {
            var l = Level.I;
            var p = satir.Substring(2).Split(new[] { ' ' }, 4);
            var yer = p[2].Split(',');
            var c = new Vector2Int(int.Parse(yer[0]), l.H - 1 - int.Parse(yer[1]));
            var m = p[3].Split('|');
            var r = Level.Draw("Hatira " + p[1], Hikaye.Cizim("hatira_" + p[1], Art.Jug), c, Level.Order(c.y), l.transform);
            Level.Stand(r.transform);
            var t = r.gameObject.AddComponent<HarputHatirasi>();
            t.cell = c;
            t.view = r;
            t.baslik = m[0].Trim();
            t.yazi = m[1].Trim();
            l.things.Add(t);
        }

        void Update()
        {
            transform.position = new Vector2(cell.x, cell.y + 0.2f + 0.08f * Mathf.Sin(Time.time * 3f));
            bool sahne = (Hikaye.I != null && Hikaye.I.Playing) || (Bolum.I != null && Bolum.I.Sahnede);
            if (sahne || L.hero.Diving || Vector2.Distance(L.hero.Pos, cell) > 0.7f) return;
            L.hero.memories++;
            Ses.Cal("hatira");
            Game.I.Memory(baslik, yazi);
            L.things.Remove(this);
            Destroy(gameObject);
        }
    }
}
