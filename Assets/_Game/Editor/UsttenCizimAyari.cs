using System.IO;
using UnityEditor;
using UnityEngine;

/// Art/Resources/Ustten içine atılan çizimlerin ayarlarını ve tutunma noktasını kendiliğinden yapar.
public class UsttenCizimAyari : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.Contains("Art/Resources/Ustten/")) return;
        string n = Path.GetFileNameWithoutExtension(assetPath);
        var t = (TextureImporter)assetImporter;
        t.textureType = TextureImporterType.Sprite;
        t.spritePixelsPerUnit = 16;
        t.filterMode = FilterMode.Point;
        t.textureCompression = TextureImporterCompression.Uncompressed;
        t.mipmapEnabled = false;
        var s = new TextureImporterSettings();
        t.ReadTextureSettings(s);
        s.spriteMode = (int)SpriteImportMode.Single;
        s.spriteAlignment = (int)SpriteAlignment.Custom;
        s.spritePivot = new Vector2(0.5f,
            n.StartsWith("hero") || n.StartsWith("guard") ? 0.06f :
            n == "crate" ? 0.4f : n.StartsWith("bars") || n == "door" ? 1f / 3f : n.StartsWith("wheel") ? 0.3f : 0.5f);
        t.SetTextureSettings(s);
    }
}
