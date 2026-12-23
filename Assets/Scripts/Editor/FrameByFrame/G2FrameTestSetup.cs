using System.IO;
using System.Linq;
using KojiKaze.Gameplay;
using KojiKaze.Player;
using KojiKaze.Presentation;
using KojiKaze.Presentation.SpriteFrames;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.U2D;

namespace KojiKaze.EditorTools.FrameByFrame
{
    /// <summary>
    /// G2 (kare kare altyapısı, yer tutucu karelerle). Game.unity'ye DOKUNMAZ: test sahnesi Game.unity'nin bir kopyasıdır
    /// (Game.unity yalnızca okunur). Kopya sahnede maket ve kutu görselinin yanına kare kare sprite Koji eklenir.
    /// Menü: KOJI KAZE > Frame-by-Frame (G2) > …
    /// </summary>
    public static class G2FrameTestSetup
    {
        public const string TestScenePath = "Assets/Scenes/Tests/FrameByFrameTest.unity";
        public const string TestSceneName = "FrameByFrameTest";
        public const string ClipFolder = "Assets/Animation/Koji/Sprite/Placeholder";
        public const string ControllerPath = ClipFolder + "/KojiSpritePlaceholder.controller";
        public const string AtlasFolder = "Assets/Art/Characters/Koji/Placeholder/Atlases";
        public const string ApkPath = "Builds/Android/KojiKaze-G2-FrameTest.apk";
        public const string ReportFolder = "Logs/G2";

        [MenuItem("KOJI KAZE/Frame-by-Frame (G2)/Rebuild Placeholder Frames, Clips, Atlases and Test Scene")]
        public static void RebuildFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            RebuildAll();
        }

        [MenuItem("KOJI KAZE/Frame-by-Frame (G2)/Build Android APK (G2 test scene)")]
        public static void BuildFromMenu() => BuildApk();

        /// <summary>Komut satırı: yer tutucu kareler → klipler → atlaslar (paketleme raporu) → test sahnesi.</summary>
        public static void RebuildFromCommandLine()
        {
            RebuildAll();
            Debug.Log("[KOJI] G2 kurulumu tamamlandı.");
        }

        public static void BuildFromCommandLine()
        {
            var report = BuildApk();
            EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
        }

        static void RebuildAll()
        {
            var movement = AssetDatabase.LoadAssetAtPath<KojiMovementSettings>(PrototypeLevelBuilder.MovementSettingsPath);
            var presentation = AssetDatabase.LoadAssetAtPath<KojiPresentationSettings>(Faz04SceneBuilder.PresentationSettingsPath);
            if (movement == null || presentation == null)
            {
                Debug.LogError("[KOJI] Hareket/sunum ayarları bulunamadı; önce Faz 04 kurulumu gerekli.");
                return;
            }

            // 1) Yer tutucu kareler (§11.1 tuval/pivot, §11.5 import ayarları).
            int frames = PlaceholderFrameGenerator.GenerateAll(movement);

            // 2) Klipler ve controller.
            var controller = SpriteClipBuilder.Build(PlaceholderFrameGenerator.FrameRoot,
                SpriteFrameStandard.FramePrefixPlaceholder, ClipFolder, ControllerPath);

            // 3) Atlaslar ve gerçek paketleme raporu.
            SpriteAtlasBuilder.Build(PlaceholderFrameGenerator.FrameRoot, AtlasFolder);
            var reports = SpriteAtlasBuilder.PackAndReport(AtlasFolder);
            string atlasText = SpriteAtlasBuilder.Format(reports);
            var registration = FrameRegistrationChecker.AnalyzeAll(PlaceholderFrameGenerator.FrameRoot,
                SpriteFrameStandard.FramePrefixPlaceholder);
            Directory.CreateDirectory(ReportFolder);
            File.WriteAllText(Path.Combine(ReportFolder, "atlas-report.txt"), atlasText);
            File.WriteAllLines(Path.Combine(ReportFolder, "frame-registration.txt"), registration.Select(r =>
                $"{Path.GetFileNameWithoutExtension(r.Path)} | {r.Width}x{r.Height} | taban y={r.SoleY} (sapma {r.SoleDeviation:+0;-0;0}) | " +
                $"kutu x{r.Bounds.xMin}-{r.Bounds.xMax - 1} y{r.Bounds.yMin}-{r.Bounds.yMax - 1} ({r.Bounds.width}x{r.Bounds.height}) | kenar {r.TouchesEdge}"));
            Debug.Log($"[KOJI] {frames} yer tutucu kare üretildi.\n[KOJI-ATLAS]\n{atlasText}");

            // 4) Test sahnesi: Game.unity'nin kopyası (Game.unity değişmez).
            BuildTestScene(presentation, controller);
        }

        static void BuildTestScene(KojiPresentationSettings presentation, RuntimeAnimatorController controller)
        {
            var first = AssetDatabase.LoadAssetAtPath<Sprite>(PlaceholderFrameGenerator.FramePath("Run", 0));
            var atlases = SpriteFrameStandard.Clips.Select(c => c.Atlas).Distinct()
                .Select(g => AssetDatabase.LoadAssetAtPath<SpriteAtlas>(SpriteAtlasBuilder.AtlasPath(AtlasFolder, g))).ToArray();
            FrameTestSceneBuilder.Build(TestScenePath, presentation, controller, first, atlases);
        }

        static BuildReport BuildApk() => FrameTestSceneBuilder.BuildApk(TestScenePath, ApkPath, "G2");
    }
}
