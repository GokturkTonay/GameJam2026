using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Ustten
{
    /// Üç bölgenin anahtarları.
    [Flags] public enum Anahtar { Yok = 0, Avlu = 1, Kule = 2, Sandik = 4 }

    /// Sahneler arasında taşınan bilgiler. Yalnız sahne değişirken yazılır, bu yüzden
    /// bölümü baştan başlatınca bölüme girildiği andaki haline döner.
    public static class Tasinan
    {
        public static float sure, sureSiniri;
        public static int yakalanma, hatira;
        public static Anahtar anahtarlar;
        /// Kuledeki sandık açıldı: Surlar sahnesi alarm sahnesi olarak oynanır.
        public static bool alarm;

        public static void Sifirla() { sure = sureSiniri = 0f; yakalanma = hatira = 0; anahtarlar = Anahtar.Yok; alarm = false; }
    }

    /// Hikâyenin sahne sırası: Zindan, Avlu, Surlar, Kule, Surlar (alarm), Kaçış.
    public static class Gecis
    {
        public const string Zindan = "ZindanHikaye", Avlu = "Avlu", Surlar = "Surlar", Kule = "Kule", Kacis = "Kacis";
        static readonly string[] sira = { Zindan, Avlu, Surlar, Kule, Kacis };

        public static string Simdiki { get { return SceneManager.GetActiveScene().name; } }
        /// Bu sahne hikâyenin parçası mı? Deneme sahnelerinde bilgi taşınmaz.
        public static bool Hikayede { get { return Array.IndexOf(sira, Simdiki) >= 0; } }

        /// Bölümün çıkışına varıldı.
        public static void Cik()
        {
            if (Bolum.I != null) { Bolum.I.CikisaVardi(); return; }
            if (Simdiki == Zindan) { Game.I.anahtarlar |= Anahtar.Avlu; Git(Avlu); }
            else Game.I.Win();
        }

        /// Bilgileri saklayıp sahneyi açar. Sahne henüz yapılmadıysa bitiş ekranı gelir.
        public static void Git(string sahne)
        {
            if (Application.CanStreamedLevelBeLoaded(sahne)) Game.I.SahneyeGit(sahne);
            else { Debug.LogWarning("Gecis: '" + sahne + "' sahnesi yok, bitiş ekranı gösteriliyor."); Game.I.Win(); }
        }
    }
}
