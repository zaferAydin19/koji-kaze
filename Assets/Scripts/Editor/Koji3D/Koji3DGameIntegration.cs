using KojiKaze.EditorTools.FrameByFrame;
using KojiKaze.Player;
using KojiKaze.Presentation;
using KojiKaze.Presentation.Koji3D;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace KojiKaze.EditorTools.Koji3D
{
    /// <summary>
    /// Oynanabilir prototip entegrasyonu (2026-12-24, ürün sahibi onayı: "3D Koji'nin Game.unity entegrasyonuna
    /// geçebilirsin"): 3D Koji V001'i Game.unity'ye ekler ve görsel anahtarında "3D" modunu varsayılan yapar.
    /// V001 nihai karakter olarak kilitlenmez. Parkur, hareket, girdi ve çarpışma (Faz 03) değişmez: yalnızca Koji'nin
    /// altına PresentationModel3D eklenir. Maket, 2D rig ve kutu görseli korunur (anahtarla geçilir).
    /// Tekrar çalıştırılabilir: önceki PresentationModel3D silinip yeniden kurulur.
    /// Menü: KOJI KAZE > Koji 3D > Game.unity'ye 3D Koji'yi kur / APK
    /// </summary>
    public static class Koji3DGameIntegration
    {
        public const string ApkPath = "Builds/Android/KojiKaze-Koji3D-Game.apk";

        [MenuItem("KOJI KAZE/Koji 3D/Game.unity'ye 3D Koji'yi kur")]
        public static void IntegrateFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Integrate();
        }

        [MenuItem("KOJI KAZE/Koji 3D/Android APK (Game, 3D Koji)")]
        public static void BuildApkFromMenu() => BuildApk();

        public static void IntegrateFromCommandLine() => EditorApplication.Exit(Integrate() ? 0 : 1);

        public static void BuildApkFromCommandLine() =>
            EditorApplication.Exit(BuildApk().summary.result == BuildResult.Succeeded ? 0 : 1);

        public static BuildReport BuildApk() =>
            FrameTestSceneBuilder.BuildApk(PrototypeLevelBuilder.ScenePath, ApkPath, "game-koji3d");

        public static bool Integrate()
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(Koji3DR2Setup.ModelPath);
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(Koji3DR2Setup.ControllerPath);
            var material = AssetDatabase.LoadAssetAtPath<Material>(Koji3DR2Setup.MaterialPath);
            var avatar = Koji3DR2Setup.ModelAvatar();
            var settings = AssetDatabase.LoadAssetAtPath<KojiPresentationSettings>(Faz04SceneBuilder.PresentationSettingsPath);
            if (model == null || controller == null || material == null || avatar == null || settings == null)
                return Fail("Model, controller, materyal, Avatar veya sunum ayarları yok (önce R2 kurulumu: Koji3DR2Setup).");

            var scene = EditorSceneManager.OpenScene(PrototypeLevelBuilder.ScenePath, OpenSceneMode.Single);
            KojiController koji = null;
            foreach (var go in scene.GetRootGameObjects())
                if (go.name == "Koji") koji = go.GetComponent<KojiController>();
            if (koji == null) return Fail("Game.unity'de Koji yok.");
            var switcher = koji.GetComponent<KojiVisualSwitcher>();
            if (switcher == null) return Fail("Koji'de KojiVisualSwitcher yok (Faz 04 sahnesi bekleniyor).");

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(model, scene);
            var result = Koji3DVisualFactory.Build(koji, settings, instance, controller, avatar, material, Koji3DR2Setup.RollData());
            switcher.Bind3D(result.Root);
            switcher.SetMode(KojiVisualSwitcher.VisualMode.Model3D);

            EditorUtility.SetDirty(koji.gameObject);
            EditorUtility.SetDirty(switcher);
            EditorSceneManager.MarkSceneDirty(scene);
            bool saved = EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log($"[KOJI3D-GAME] Game.unity: 3D Koji eklendi, varsayılan görsel 3D (kaydedildi: {saved}). " +
                      $"Rig {(switcher.HasRig ? "korundu" : "yok")}, maket korundu; yay zinciri {result.Hair.Count} saç + {result.Bands.Count} bant, " +
                      $"takla yoklaması {result.RollLift.PointCount} köşe.");
            return saved;
        }

        static bool Fail(string message)
        {
            Debug.LogError("[KOJI3D-GAME] " + message);
            return false;
        }
    }
}
