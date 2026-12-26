using System.Collections.Generic;
using UnityEngine;

namespace Ustten
{
    /// Sesleri adıyla çalar: Audio/Resources/Ses/<ad>. Dosya yoksa sessizce geçer. adim_tas_1, _2, _3 gibi çeşitler varsa birini seçer.
    public static class Ses
    {
        static readonly Dictionary<string, List<AudioClip>> bulunan = new Dictionary<string, List<AudioClip>>();
        static readonly Dictionary<string, AudioSource> surekli = new Dictionary<string, AudioSource>();
        static AudioSource efekt, muzik, ortam;

        public static AudioClip Bul(string ad)
        {
            List<AudioClip> l;
            if (!bulunan.TryGetValue(ad, out l))
            {
                bulunan[ad] = l = new List<AudioClip>();
                foreach (var ek in new[] { "", "_1", "_2", "_3" }) { var c = Resources.Load<AudioClip>("Ses/" + ad + ek); if (c != null) l.Add(c); }
            }
            return l.Count > 0 ? l[Random.Range(0, l.Count)] : null;
        }

        /// Bir kez çalar. Dosya yoksa false döner.
        public static bool Cal(string ad, float siddet = 1f)
        {
            var c = Bul(ad);
            if (c == null) return false;
            Kur();
            efekt.PlayOneShot(c, siddet);
            return true;
        }

        /// Döngüler sahne değişince kesilmez, aynı ses istenirse baştan başlamaz. null susturur.
        public static void Muzik(string ad) { Kur(); Dongu(muzik, ad, muzikSiddeti = ad == "muzik_kacis" ? 0.5f : 0.75f); }
        public static void Ortam(string ad) { Kur(); Dongu(ortam, ad, OrtamSiddeti); }

        /// Şiddeti sürekli değişen döngü (koşu ayak sesi, kalabalık). Her karede çağrılır, 0 duraklatır.
        public static void Surekli(string ad, float siddet, float ton = 1f)
        {
            AudioSource s;
            if (!surekli.TryGetValue(ad, out s) || s == null)
            {
                var c = siddet > 0f ? Bul(ad) : null;
                if (c == null) return;
                Kur();
                surekli[ad] = s = efekt.gameObject.AddComponent<AudioSource>();
                s.clip = c; s.loop = true;
            }
            s.volume = siddet; s.pitch = ton;
            if (siddet <= 0f) s.Pause(); else if (!s.isPlaying) s.Play();
        }
        public static void SurekliSus()
        {
            foreach (var s in surekli.Values) if (s != null) s.Stop();
            golge = 0f;
            if (muzik != null) { muzik.volume = muzikSiddeti; ortam.volume = OrtamSiddeti; }
        }

        const float OrtamSiddeti = 0.9f;
        static float muzikSiddeti = 0.75f, golge;
        /// Gölgenin içindeyken dünya uzaklaşır: müzik ve ortam kısılır, uğultu ve kalp atışı duyulur.
        /// nefes 1'den 0'a indikçe kalp hızlanır. Her karede çağrılır.
        public static void Golge(bool icinde, float nefes)
        {
            if (!icinde && golge <= 0f) return;
            Kur();
            golge = Mathf.MoveTowards(golge, icinde ? 1f : 0f, Time.unscaledDeltaTime / (icinde ? 0.3f : 0.45f));
            muzik.volume = muzikSiddeti * Mathf.Lerp(1f, 0.22f, golge);
            ortam.volume = OrtamSiddeti * Mathf.Lerp(1f, 0.15f, golge);
            Surekli("golge_ici", 0.8f * golge);
            Surekli("golge_kalp", Mathf.Lerp(0.95f, 0.6f, nefes) * golge, Mathf.Lerp(1.9f, 1f, nefes));
        }

        static void Dongu(AudioSource s, string ad, float siddet)
        {
            var c = ad == null ? null : Bul(ad);
            if (s.clip == c) return;
            s.Stop();
            s.clip = c;
            s.volume = siddet;
            if (c != null) s.Play();
        }

        static void Kur()
        {
            if (efekt != null) return;
            var g = new GameObject("Sesler");
            Object.DontDestroyOnLoad(g);
            efekt = g.AddComponent<AudioSource>();
            muzik = g.AddComponent<AudioSource>();
            ortam = g.AddComponent<AudioSource>();
            muzik.loop = ortam.loop = true;
        }
    }

    /// Oyuncu yaklaştıkça duyulan döngü (ateş, horlama, asker mırıltısı).
    public class YakinSes : MonoBehaviour
    {
        public float menzil = 7f;
        /// Boşsa hep açık.
        public System.Func<bool> acik;
        AudioSource s;

        public static void Ekle(GameObject g, string ad, float menzil, System.Func<bool> acik = null)
        {
            var c = Ses.Bul(ad);
            if (c == null) return;
            var y = g.AddComponent<YakinSes>();
            y.menzil = menzil; y.acik = acik;
            y.s = g.AddComponent<AudioSource>();
            y.s.clip = c; y.s.loop = true; y.s.volume = 0f;
            y.s.Play();
        }

        void Update()
        {
            float k = 1f - Vector2.Distance(Level.I.hero.Pos, transform.position) / menzil;
            s.volume = acik == null || acik() ? Mathf.Clamp01(k) * 0.8f : 0f;
        }
    }
}
