using UnityEngine;

namespace Ustten
{
    /// Üstünden geçilmeyen, arkası görünmeyen eşya karesi (kuyu, araba, siper).
    public class Engel : Thing
    {
        public override bool Blocks { get { return true; } }
        public override bool BlocksSight { get { return true; } }
    }

    /// Söndürülemeyen ateş. Işığı torchRadius kadar yayılır. ad boşsa yalnız ışığı vardır.
    public class Ates : Torch
    {
        public string ad;
        public override string Prompt { get { return null; } }
        void Update()
        {
            if (ad == null) return;
            Halo();
            int f = (int)(Time.time * 7f + cell.x) % 2;
            view.sprite = Bolum.I.Cizim(ad + "_" + f, Art.Torch(true, f));
        }
    }

    /// ad_0, ad_1... karelerini sırayla gösterir (sancak gibi).
    public class Canli : MonoBehaviour
    {
        public Sprite[] kareler;
        public float hiz = 6f;
        SpriteRenderer view;
        void Awake() { view = GetComponent<SpriteRenderer>(); }
        void Update() { view.sprite = kareler[(int)(Time.time * hiz + transform.position.x) % kareler.Length]; }
    }

    /// Kulenin kapısı: generalin odasındaki anahtarla açılır.
    public class KuleKapisi : Thing
    {
        public override string Prompt { get { return Game.I.Var(Anahtar.Kule) ? "Kule kapısını aç" : "Kapıya bak"; } }
        public override void Use(Hero h) { ((SurlarBolumu)Bolum.I).Kapi(this); }
    }

    /// Üstüne gelince alınan bölge anahtarı.
    public class BolgeAnahtari : Thing
    {
        public Anahtar hangi;
        void Update()
        {
            transform.position = new Vector2(cell.x, cell.y + 0.15f + 0.07f * Mathf.Sin(Time.time * 3f));
            if (Bolum.I.Sahnede || Vector2.Distance(L.hero.Pos, cell) > 0.8f) return;
            Game.I.anahtarlar |= hangi;
            L.hero.checkpoint = Level.Cell(L.hero.Pos);
            Ses.Cal("anahtar_al");
            L.things.Remove(this);
            Destroy(gameObject);
            Bolum.I.AnahtarAlindi(hangi);
        }
    }

    /// Kulenin tepesindeki sandık: içinden kaçış haritası çıkar.
    public class HaritaSandigi : Thing
    {
        [System.NonSerialized] public bool acik;
        public override bool Blocks { get { return true; } }
        public override string Prompt { get { return acik ? null : Game.I.Var(Anahtar.Sandik) ? "Sandığı aç" : "Sandığa bak"; } }
        public override void Use(Hero h) { ((KuleBolumu)Bolum.I).Sandik(this); }
    }
}
