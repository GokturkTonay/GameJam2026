using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// Menü: Oyun > Çizim listesini yenile. Art, Art/Ustten, Avlu, KaleIci, Surlar ve Merdiven içindeki sprite'ları adlarıyla oyuna tanıtır.
/// Yeni bir çizim dosyası eklenince bir kez çalıştırın.
public static class UsttenCizimListesi
{
    const string SetPath = "Assets/_Game/Art/Resources/UsttenSet.asset";

    [MenuItem("Oyun/Çizim listesini yenile")]
    public static void Refresh()
    {
        var set = AssetDatabase.LoadAssetAtPath<Ustten.ArtSet>(SetPath);
        if (set == null) { set = ScriptableObject.CreateInstance<Ustten.ArtSet>(); AssetDatabase.CreateAsset(set, SetPath); }
        var files = new List<string>();
        foreach (var dir in new[] { "Assets/_Game/Art", "Assets/_Game/Art/Ustten", "Assets/_Game/Art/Ustten/Avlu", "Assets/_Game/Art/Ustten/KaleIci", "Assets/_Game/Art/Ustten/Surlar", "Assets/_Game/Art/Ustten/Merdiven" })
            if (Directory.Exists(dir)) files.AddRange(Directory.GetFiles(dir, "*.png").Select(f => f.Replace('\\', '/')).OrderBy(f => f));
        set.sprites = files.SelectMany(f => AssetDatabase.LoadAllAssetsAtPath(f).OfType<Sprite>()).ToList();
        EditorUtility.SetDirty(set);
        AssetDatabase.SaveAssets();
        Debug.Log("CIZIM LISTESI: " + set.sprites.Count + " sprite");
    }
}
