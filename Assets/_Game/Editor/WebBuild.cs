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
        bool ok = BuildWeb();
        if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
    }

    /// Çıktıyı alır, başarılıysa Araclar/yayinla.ps1 ile GitHub Pages'e yükler.
    [MenuItem("Oyun/Web çıktısı al ve yayınla")]
    public static void BuildAndPublish()
    {
        bool ok = BuildWeb() && Publish();
        if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
    }

    static bool Publish()
    {
        var info = new System.Diagnostics.ProcessStartInfo("powershell.exe", "-NoProfile -ExecutionPolicy Bypass -File Araclar/yayinla.ps1")
        {
            WorkingDirectory = System.IO.Path.GetDirectoryName(Application.dataPath),
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        using (var p = System.Diagnostics.Process.Start(info))
        {
            var error = p.StandardError.ReadToEndAsync();
            string output = p.StandardOutput.ReadToEnd();
            p.WaitForExit();
            if (p.ExitCode == 0) Debug.Log("YAYIN: " + output);
            else Debug.LogError("YAYIN BASARISIZ: " + output + error.Result);
            return p.ExitCode == 0;
        }
    }

    static bool BuildWeb()
    {
        // itch.io ve GitHub Pages'te sunucu ayarı gerektirmeden açılması için
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
        PlayerSettings.WebGL.decompressionFallback = true;
        PlayerSettings.WebGL.nameFilesAsHashes = true; // güncellemede tarayıcı eski dosyayı kullanmasın
        PlayerSettings.runInBackground = true;
        EditorUserBuildSettings.SetPlatformSettings("WebGL", "CodeOptimization", "BuildTimes"); // denemeler hızlı bitsin

        var scenes = EditorBuildSettings.scenes.Where(s => s.enabled && s.path.StartsWith("Assets/_Game/")).Select(s => s.path).ToArray();
        var report = BuildPipeline.BuildPlayer(scenes, Folder, BuildTarget.WebGL, BuildOptions.None);
        var sum = report.summary;
        Debug.Log("WEB SONUC: " + sum.result + " hata=" + sum.totalErrors + " boyut=" + (sum.totalSize / 1048576f).ToString("F1") + " MB sure=" + sum.totalTime + " sahneler=" + string.Join(",", scenes));
        return sum.result == BuildResult.Succeeded;
    }
}
