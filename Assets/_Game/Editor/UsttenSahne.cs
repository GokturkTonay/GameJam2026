using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// Menü: Oyun > Üstten zindan sahnesini kur. Sahneyi sıfırdan oluşturur ve oyunun ilk sahnesi yapar.
public static class UsttenSahne
{
    const string ScenePath = "Assets/_Game/Scenes/ZindanUstten.unity";

    [MenuItem("Oyun/Üstten zindan sahnesini kur")]
    public static void Build()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        new GameObject("Oyun").AddComponent<Ustten.Game>();
        new GameObject("Harita").AddComponent<Ustten.Level>().map = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Game/Levels/zindan.txt");
        var cam = new GameObject("Main Camera") { tag = "MainCamera" };
        cam.transform.position = new Vector3(0f, 0f, -10f);
        var c = cam.AddComponent<Camera>();
        c.orthographic = true;
        c.clearFlags = CameraClearFlags.SolidColor;
        c.backgroundColor = new Color(0.03f, 0.03f, 0.06f);
        cam.AddComponent<AudioListener>();
        cam.AddComponent<Ustten.CameraRig>();
        EditorSceneManager.SaveScene(scene, ScenePath);
        var rest = EditorBuildSettings.scenes.Where(s => s.path != ScenePath).ToList();
        rest.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = rest.ToArray();
        Debug.Log("USTTEN SAHNE KURULDU");
    }
}
