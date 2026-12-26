using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// Menü: Oyun > Web çıktısı al. Sonuç proje klasöründeki Build/Web içine yazılır (Git'e girmez).
public static class WebBuild
{
    const string Folder = "Build/Web";

    [MenuItem("Oyun/Web çıktısı al")]
    public static void Build()
    {
        // itch.io ve GitHub Pages'te sunucu ayarı gerektirmeden açılması için
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
        PlayerSettings.WebGL.decompressionFallback = true;
        PlayerSettings.runInBackground = true;
        EditorUserBuildSettings.SetPlatformSettings("WebGL", "CodeOptimization", "BuildTimes"); // denemeler hızlı bitsin

        var scenes = EditorBuildSettings.scenes.Where(s => s.enabled && s.path.StartsWith("Assets/_Game/")).Select(s => s.path).ToArray();
        var report = BuildPipeline.BuildPlayer(scenes, Folder, BuildTarget.WebGL, BuildOptions.None);
        var sum = report.summary;
        Debug.Log("WEB SONUC: " + sum.result + " hata=" + sum.totalErrors + " boyut=" + (sum.totalSize / 1048576f).ToString("F1") + " MB sure=" + sum.totalTime + " sahneler=" + string.Join(",", scenes));
        if (Application.isBatchMode) EditorApplication.Exit(sum.result == BuildResult.Succeeded ? 0 : 1);
    }
}
