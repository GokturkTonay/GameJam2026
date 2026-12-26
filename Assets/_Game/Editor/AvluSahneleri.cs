using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// Menü: Oyun > Avlu, surlar ve kule sahnelerini kur. Üç sahneyi sıfırdan oluşturur ve derleme sırasını düzeltir.
/// Harita: Levels/avlu.txt varsa o, yoksa Levels/avlu_taslak.txt kullanılır (surlar ve kule de öyle).
/// Yeni harita dosyası veya yeni çizim gelince bir kez çalıştırın. Var olan harita dosyasını değiştirince gerekmez.
public static class AvluSahneleri
{
    const string Kok = "Assets/_Game/";
    const float SureSiniri = 780f; // 13 dakika

    [MenuItem("Oyun/Avlu, surlar ve kule sahnelerini kur")]
    public static void Kur()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Sahne<Ustten.AvluBolumu>(Ustten.Gecis.Avlu, "avlu", 2f);
        Sahne<Ustten.SurlarBolumu>(Ustten.Gecis.Surlar, "surlar", 1.2f); // surlarda kısa nefes: bir topluluk tek dalışta geçilmesin
        Sahne<Ustten.KuleBolumu>(Ustten.Gecis.Kule, "kule", 2f);
        Sirala();
        Debug.Log("AVLU, SURLAR VE KULE SAHNELERI KURULDU");
    }

    static void Sahne<T>(string ad, string harita, float nefes) where T : Ustten.Bolum
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var oyun = new GameObject("Oyun").AddComponent<Ustten.Game>();
        oyun.timeLimit = SureSiniri;
        oyun.titleText = ad + " bölümü (deneme)\n\nYürü: WASD veya oklar     Sessiz yürü: Shift\nE: kullan     Q: gölgeye dal\n\nBaşla: Space veya Enter";

        var g = new GameObject("Harita");
        var level = g.AddComponent<Ustten.Level>();
        level.map = AssetDatabase.LoadAssetAtPath<TextAsset>(Kok + "Levels/" + harita + ".txt");
        if (level.map == null) level.map = AssetDatabase.LoadAssetAtPath<TextAsset>(Kok + "Levels/" + harita + "_taslak.txt");
        g.AddComponent<Ustten.Ink>().breathTime = nefes;
        g.AddComponent<T>().cizimler = Cizimler();

        var cam = new GameObject("Main Camera") { tag = "MainCamera" };
        cam.transform.position = new Vector3(0f, 0f, -10f);
        var c = cam.AddComponent<Camera>();
        c.orthographic = true;
        c.clearFlags = CameraClearFlags.SolidColor;
        c.backgroundColor = new Color(0.03f, 0.03f, 0.06f);
        cam.AddComponent<AudioListener>();
        cam.AddComponent<Ustten.CameraRig>();
        EditorSceneManager.SaveScene(scene, Kok + "Scenes/" + ad + ".unity");
    }

    static Sprite[] Cizimler()
    {
        var klasorler = new[] { "Avlu", "Surlar", "KaleIci", "Merdiven" }.Select(k => Kok + "Art/Ustten/" + k).ToArray();
        return AssetDatabase.FindAssets("t:Sprite", klasorler).Distinct().Select(AssetDatabase.GUIDToAssetPath)
            .SelectMany(AssetDatabase.LoadAllAssetsAtPath).OfType<Sprite>().OrderBy(s => s.name, System.StringComparer.Ordinal).ToArray();
    }

    /// Hikâyenin sahneleri oynanış sırasıyla başa gelir, diğerleri arkada kalır. Kacis sahnesi varsa o da eklenir.
    [MenuItem("Oyun/Sahne sırasını düzelt")]
    public static void Sirala()
    {
        var once = new[] { Ustten.Gecis.Zindan, Ustten.Gecis.Avlu, Ustten.Gecis.Surlar, Ustten.Gecis.Kule, Ustten.Gecis.Kacis }
            .Select(s => Kok + "Scenes/" + s + ".unity").Where(File.Exists).ToList();
        var liste = new List<EditorBuildSettingsScene>(once.Select(p => new EditorBuildSettingsScene(p, true)));
        liste.AddRange(EditorBuildSettings.scenes.Where(s => !once.Contains(s.path)));
        EditorBuildSettings.scenes = liste.ToArray();
    }
}
