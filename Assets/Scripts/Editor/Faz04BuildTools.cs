using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace KojiKaze.EditorTools
{
    /// <summary>
    /// GEÇİCİ (Faz 04): Maket karakterli cihaz testi APK'sı.
    /// Menü: KOJI KAZE > Prototype > Build Android APK (Faz 04)
    /// Çıktı: Builds/Android/KojiKaze-Faz04.apk (Builds/ Git'e eklenmez). Hata ayıklama anahtarıyla imzalanır.
    /// </summary>
    public static class Faz04BuildTools
    {
        public const string OutputPath = "Builds/Android/KojiKaze-Faz04.apk";

        [MenuItem("KOJI KAZE/Prototype/Build Android APK (Faz 04)")]
        public static void BuildFromMenu()
        {
            var report = Build();
            if (report.summary.result == BuildResult.Succeeded) EditorUtility.RevealInFinder(OutputPath);
        }

        public static void BuildFromCommandLine()
        {
            var report = Build();
            EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
        }

        static BuildReport Build()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(OutputPath) ?? "Builds");
            EditorUserBuildSettings.buildAppBundle = false;
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { PrototypeLevelBuilder.ScenePath },
                locationPathName = OutputPath,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None
            });
            var s = report.summary;
            Debug.Log($"[KOJI] Android derleme (Faz 04): {s.result}, boyut {s.totalSize / (1024f * 1024f):F1} MB, " +
                      $"süre {s.totalTime.TotalSeconds:F0} sn, hata {s.totalErrors}, uyarı {s.totalWarnings}");
            return report;
        }
    }
}
