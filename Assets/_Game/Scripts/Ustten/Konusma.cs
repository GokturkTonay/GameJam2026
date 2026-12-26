using UnityEngine;

namespace Ustten
{
    /// Konuşmaları harf harf yazar ve her iki harfte bir konuşanın sesini çalar (konus_joscelin, konus_gardiyan...).
    /// Kendiliğinden kurulur, sahneye eklemek gerekmez. Aynı anda tek konuşma sürer.
    public class Konusma : MonoBehaviour
    {
        public const float Hiz = 34f; // saniyede harf
        static Konusma I;

        string metin = "";
        float yazilan, bekle, ton, siddet;
        int sayac;
        AudioClip klip;
        AudioSource kaynak;

        /// Yazının tamamı ekranda mı?
        public static bool Bitti { get { return I == null || I.yazilan >= I.metin.Length; } }

        public static void Basla(string kim, string ne)
        {
            if (I == null)
            {
                var g = new GameObject("Konusma");
                DontDestroyOnLoad(g);
                I = g.AddComponent<Konusma>();
                I.kaynak = g.AddComponent<AudioSource>();
            }
            string ad = "konus_gardiyan";
            I.ton = 1f;
            switch (kim)
            {
                case "Joscelin": ad = "konus_joscelin"; break;
                case "General": ad = "konus_general"; break;
                case "Tutsak": ad = "konus_tutsak"; break;
                case "Devriye": I.ton = 0.88f; break;
                case "Bileyici": I.ton = 1.16f; break;
            }
            I.klip = Ses.Bul(ad);
            I.metin = ne;
            I.siddet = ne.StartsWith("(") ? 0.55f : 1f; // içinden geçirdikleri daha kısık
            I.yazilan = I.bekle = 0f;
            I.sayac = 0;
        }

        /// Yazının kalanını hemen gösterir.
        public static void Tamamla() { if (I != null) I.yazilan = I.metin.Length; }
        /// Konuşmayı keser.
        public static void Sus() { if (I != null) { I.metin = ""; I.yazilan = 0f; } }

        /// Ekrana yazılacak hali: henüz söylenmeyen harfler yer tutar ama görünmez, böylece satır kaymaz. Yazı biçiminde richText açık olmalı.
        public static string Goster(string ne)
        {
            if (Bitti || ne != I.metin) return ne;
            int n = (int)I.yazilan;
            return ne.Substring(0, n) + "<color=#00000000>" + ne.Substring(n) + "</color>";
        }

        /// "Joscelin: ..." gibi başlayan yazıda konuşanı ayırır. Konuşan yoksa false döner.
        public static bool Ayir(string yazi, out string kim, out string ne)
        {
            kim = ""; ne = yazi;
            int i = yazi.IndexOf(": ");
            if (i < 0) return false;
            string ad = yazi.Substring(0, i);
            if (System.Array.IndexOf(new[] { "Joscelin", "Gardiyan", "General", "Tutsak", "Devriye", "Bileyici" }, ad) < 0) return false;
            kim = ad; ne = yazi.Substring(i + 2);
            return true;
        }

        void Update()
        {
            if (Bitti || Time.deltaTime <= 0f || (bekle -= Time.deltaTime) > 0f) return;
            int once = (int)yazilan;
            yazilan = Mathf.Min(metin.Length, yazilan + Hiz * Time.deltaTime);
            for (int i = once; i < (int)yazilan; i++)
            {
                char c = metin[i];
                if (char.IsLetterOrDigit(c)) { if (sayac++ % 2 == 0) Harf(); }
                else if (",.!?".IndexOf(c) >= 0 && i + 1 < metin.Length && metin[i + 1] == ' ')
                {
                    bekle = 0.14f; // noktalamada nefes
                    yazilan = i + 1;
                    return;
                }
            }
        }

        void Harf()
        {
            if (klip == null) return;
            kaynak.clip = klip;
            kaynak.pitch = ton * Random.Range(0.94f, 1.07f);
            kaynak.volume = siddet;
            kaynak.Play();
        }
    }
}
