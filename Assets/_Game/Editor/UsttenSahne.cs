using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// Menü: Oyun > Üstten sahneleri kur. Bölge sahnelerini sıfırdan oluşturur ve oyunun ilk sahneleri yapar.
public static class UsttenSahne
{
    const string Scenes = "Assets/_Game/Scenes/";

    [MenuItem("Oyun/Üstten sahneleri kur")]
    public static void Build()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        UsttenCizimListesi.Refresh();
        Make("SurlarEski", "surlar", "Gece havası. Aşağıda ova, uzakta atlıların meşaleleri.", "Harput Kalesi'nden kaçtın!", "", "");
        Make("KaleIci", "kale_ici", "Kale avlusu. Tüccar kılığındaki dostların yüklerini buraya bıraktı.", "Kale içinden çıktın!", "SurlarEski", "Surlar");
        Make("ZindanUstten", "zindan", "", "Zindandan çıktın!", "KaleIci", "Kale içi");
        Debug.Log("USTTEN SAHNELER KURULDU");
    }

    static void Make(string sceneName, string map, string intro, string winTitle, string nextScene, string nextTitle)
    {
        string path = Scenes + sceneName + ".unity";
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        new GameObject("Oyun").AddComponent<Ustten.Game>();
        var level = new GameObject("Harita").AddComponent<Ustten.Level>();
        level.map = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Game/Levels/" + map + ".txt");
        level.intro = intro;
        level.winTitle = winTitle;
        level.nextScene = nextScene;
        level.nextTitle = nextTitle;
        var cam = new GameObject("Main Camera") { tag = "MainCamera" };
        cam.transform.position = new Vector3(0f, 0f, -10f);
        var c = cam.AddComponent<Camera>();
        c.orthographic = true;
        c.clearFlags = CameraClearFlags.SolidColor;
        c.backgroundColor = new Color(0.03f, 0.03f, 0.06f);
        cam.AddComponent<AudioListener>();
        cam.AddComponent<Ustten.CameraRig>();
        EditorSceneManager.SaveScene(scene, path);
        var rest = EditorBuildSettings.scenes.Where(s => s.path != path).ToList();
        rest.Insert(0, new EditorBuildSettingsScene(path, true));
        EditorBuildSettings.scenes = rest.ToArray();
    }
}
