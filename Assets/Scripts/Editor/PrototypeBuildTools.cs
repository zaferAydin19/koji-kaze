using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace KojiKaze.EditorTools
{
    /// <summary>
    /// GEÇİCİ (Faz 03): Cihaz testi için Android APK derler.
    /// Menü: KOJI KAZE > Prototype > Build Android APK
    /// Çıktı: proje klasöründe Builds/Android/KojiKaze-Faz03.apk (Builds/ Git'e eklenmez).
    /// Hata ayıklama anahtarıyla imzalanır; mağaza için değildir.
    /// </summary>
    public static class PrototypeBuildTools
    {
        public const string OutputPath = "Builds/Android/KojiKaze-Faz03.apk";

        [MenuItem("KOJI KAZE/Prototype/Build Android APK")]
        public static void BuildFromMenu()
        {
            var report = BuildAndroidApk();
            if (report.summary.result == BuildResult.Succeeded)
                EditorUtility.RevealInFinder(OutputPath);
        }

        /// <summary>Komut satırı (batchmode) girişi. Başarısız olursa çıkış kodu 1.</summary>
        public static void BuildFromCommandLine()
        {
            var report = BuildAndroidApk();
            EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
        }

        static BuildReport BuildAndroidApk()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(OutputPath) ?? "Builds");
            EditorUserBuildSettings.buildAppBundle = false;

            var options = new BuildPlayerOptions
            {
                scenes = new[] { PrototypeLevelBuilder.ScenePath },
                locationPathName = OutputPath,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None
            };

            var report = BuildPipeline.BuildPlayer(options);
            var summary = report.summary;
            Debug.Log($"[KOJI] Android derleme: {summary.result}, boyut {summary.totalSize / (1024f * 1024f):F1} MB, " +
                      $"süre {summary.totalTime.TotalSeconds:F0} sn, hata {summary.totalErrors}, uyarı {summary.totalWarnings}");
            return report;
        }
    }
}
