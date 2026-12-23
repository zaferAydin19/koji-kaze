using System.IO;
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
    /// Kare kare test sahnesi ve APK (G2 ve G3 ortak). Sahne Game.unity'nin KOPYASIDIR; Game.unity yalnızca okunur.
    /// Kopyada maket ve kutu görselinin yanına kare kare sprite Koji ve bellek ölçer eklenir.
    /// </summary>
    public static class FrameTestSceneBuilder
    {
        public static bool Build(string scenePath, KojiPresentationSettings presentation, RuntimeAnimatorController controller,
            Sprite initialSprite, SpriteAtlas[] atlases)
        {
            Faz04SceneBuilder.EnsureFolder(Path.GetDirectoryName(scenePath)?.Replace('\\', '/'));
            if (File.Exists(scenePath)) AssetDatabase.DeleteAsset(scenePath);
            if (!AssetDatabase.CopyAsset(PrototypeLevelBuilder.ScenePath, scenePath))
            {
                Debug.LogError("[KOJI] Test sahnesi kopyalanamadı: " + scenePath);
                return false;
            }

            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            KojiController koji = null;
            GameObject systems = null;
            foreach (var go in scene.GetRootGameObjects())
            {
                if (go.name == "Koji") koji = go.GetComponent<KojiController>();
                if (go.name == "GameSystems") systems = go;
            }
            if (koji == null || systems == null)
            {
                Debug.LogError("[KOJI] Kopya sahnede Koji / GameSystems bulunamadı.");
                return false;
            }

            var sprite = KojiSpriteFactory.Build(koji, presentation, controller, initialSprite);

            var switcher = koji.GetComponent<KojiVisualSwitcher>();
            switcher.BindSprite(sprite.Root);
            switcher.SetMode(KojiVisualSwitcher.VisualMode.Sprite);

            var memory = systems.AddComponent<SpriteMemoryProbe>();
            memory.Bind(atlases);

            EditorUtility.SetDirty(koji.gameObject);
            EditorUtility.SetDirty(systems);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[KOJI] Kare kare test sahnesi kuruldu: " + scenePath);
            return true;
        }

        public static BuildReport BuildApk(string scenePath, string apkPath, string label)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(apkPath) ?? "Builds");
            EditorUserBuildSettings.buildAppBundle = false;
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { scenePath },
                locationPathName = apkPath,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None
            });
            var s = report.summary;
            Debug.Log($"[KOJI] Android derleme ({label}): {s.result}, boyut {s.totalSize / (1024f * 1024f):F1} MB, " +
                      $"süre {s.totalTime.TotalSeconds:F0} sn, hata {s.totalErrors}, uyarı {s.totalWarnings}");
            return report;
        }
    }
}
