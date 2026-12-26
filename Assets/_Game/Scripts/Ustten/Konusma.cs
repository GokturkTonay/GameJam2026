using UnityEngine;

namespace Ustten
{
    /// Konuşmaları harf harf yazar ve konuşanın sesini çalar (konus_joscelin, konus_gardiyan_1...).
    /// Her karakterin sesi, konuşma hızı ve ton oynaması ayrıdır. Joscelin'in sesi hep aynı tondadır.
    /// Kendiliğinden kurulur, sahneye eklemek gerekmez. Aynı anda tek konuşma sürer.
    public class Konusma : MonoBehaviour
    {
        static Konusma I;

        string metin = "";
        float yazilan, bekle, siddet;
        int sayac;
        string ad;
        float hiz, oynama; // saniyede harf, tonun rastgele değişme payı
        int aralik; // kaç harfte bir ses çıkar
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
            switch (kim)
            {
                case "Joscelin": I.Karakter("konus_joscelin", 34f, 2, 0f); break;
                case "General": I.Karakter("konus_general", 25f, 3, 0.03f); break; // ağır ağır, tok
                case "Devriye": I.Karakter("konus_devriye", 27f, 3, 0.03f); break;
                case "Bileyici": I.Karakter("konus_bileyici", 36f, 3, 0.09f); break; // çabuk ve hırıltılı
                case "Tutsak": I.Karakter("konus_tutsak", 25f, 2, 0.12f); break; // titrek fısıltı
                default: I.Karakter("konus_gardiyan", 31f, 3, 0.06f); break;
            }
            I.metin = ne;
            I.siddet = ne.StartsWith("(") ? 0.55f : 1f; // içinden geçirdikleri daha kısık
            I.yazilan = I.bekle = 0f;
            I.sayac = 0;
        }

        void Karakter(string ses, float harfHizi, int kacHarfte, float tonOynamasi) { ad = ses; hiz = harfHizi; aralik = kacHarfte; oynama = tonOynamasi; }

        /// Şu ana kadar kaç harf söylendi? Alttaki ipucu yazısı buna göre açılır.
        public static float Yazilan { get { return Bitti ? 9999f : I.yazilan; } }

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
            yazilan = Mathf.Min(metin.Length, yazilan + hiz * Time.deltaTime);
            for (int i = once; i < (int)yazilan; i++)
            {
                char c = metin[i];
                if (char.IsLetterOrDigit(c)) { if (sayac++ % aralik == 0) Harf(); }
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
            var klip = Ses.Bul(ad); // kalın seslerin birkaç hecesi var, rastgele biri gelir
            if (klip == null) return;
            kaynak.clip = klip;
            kaynak.pitch = 1f + Random.Range(-oynama, oynama);
            kaynak.volume = siddet;
            kaynak.Play();
        }
    }
}
