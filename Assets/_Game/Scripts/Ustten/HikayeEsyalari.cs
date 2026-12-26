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

    /// Bileyicinin testisi. Uyku otu katılırsa gardiyan bir sonraki içişinde bayılır.
    public class IckiTestisi : Thing
    {
        public override bool Blocks { get { return true; } }
        public override string Prompt { get { return Hikaye.I.Poisoned ? null : Hikaye.I.HasPoison ? "Uyku otunu testiye kat" : "Testiye bak"; } }
        public override void Use(Hero h)
        {
            if (Hikaye.I.HasPoison) Hikaye.I.ZehirKatildi();
            else Game.I.Say("Bileyici arada kalkıp bundan içiyor. İçine bir şey katabilsem...");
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
}
