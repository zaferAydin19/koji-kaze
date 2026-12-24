using KojiKaze.EditorTools.FrameByFrame;
using KojiKaze.Player;
using KojiKaze.Presentation;
using KojiKaze.Presentation.Rig;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace KojiKaze.EditorTools.Rig
{
    /// <summary>
    /// GEÇİCİ (2026-12-24): Skeletal rig Koji'yi Game.unity'ye ekler ve varsayılan görsel yapar (ürün sahibi onayı:
    /// "Geçici rig ile kur"). Parkur, hareket, girdi ve çarpışma (Phase 03) değişmez: yalnızca Koji'nin altına
    /// sunum nesnesi eklenir ve görsel anahtarına "Rig" modu bağlanır. Maket ve kutu görseli korunur (anahtarla geçilir).
    /// Tekrar çalıştırılabilir: önceki PresentationRig silinip yeniden kurulur.
    /// Menü: KOJI KAZE > Rig > Game.unity'ye geçici rig'i kur / APK
    /// </summary>
    public static class RigGameIntegration
    {
        public const string ApkPath = "Builds/Android/KojiKaze-Rig.apk";

        [MenuItem("KOJI KAZE/Rig/Game.unity'ye geçici rig'i kur")]
        public static void IntegrateFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Integrate();
        }

        [MenuItem("KOJI KAZE/Rig/Android APK (geçici rig)")]
        public static void BuildApkFromMenu() => BuildApk();

        public static void BuildClipsFromCommandLine()
        {
            var prefab = R1RigImportSetup.LoadPrefab();
            EditorApplication.Exit(prefab != null && RigAnimationBuilder.Build(prefab) != null ? 0 : 1);
        }

        public static void IntegrateFromCommandLine() => EditorApplication.Exit(Integrate() ? 0 : 1);

        public static void BuildApkFromCommandLine() =>
            EditorApplication.Exit(BuildApk().summary.result == BuildResult.Succeeded ? 0 : 1);

        public static BuildReport BuildApk() =>
            FrameTestSceneBuilder.BuildApk(PrototypeLevelBuilder.ScenePath, ApkPath, "rig");

        public static bool Integrate()
        {
            var prefab = R1RigImportSetup.LoadPrefab();
            if (prefab == null)
            {
                Debug.LogError("[KOJI-RIG] Rig prefab'ı yok: " + R1RigImportSetup.PsdPath);
                return false;
            }
            var settings = AssetDatabase.LoadAssetAtPath<KojiPresentationSettings>(Faz04SceneBuilder.PresentationSettingsPath);
            if (settings == null)
            {
                Debug.LogError("[KOJI-RIG] Sunum ayarları yok: " + Faz04SceneBuilder.PresentationSettingsPath);
                return false;
            }
            var controller = RigAnimationBuilder.Build(prefab);
            var lineMaterial = AssetDatabase.LoadAssetAtPath<Material>(Faz04SceneBuilder.LineMaterialPath);

            var scene = EditorSceneManager.OpenScene(PrototypeLevelBuilder.ScenePath, OpenSceneMode.Single);
            KojiController koji = null;
            foreach (var go in scene.GetRootGameObjects())
                if (go.name == "Koji") koji = go.GetComponent<KojiController>();
            if (koji == null)
            {
                Debug.LogError("[KOJI-RIG] Game.unity'de Koji yok.");
                return false;
            }
            var switcher = koji.GetComponent<KojiVisualSwitcher>();
            if (switcher == null)
            {
                Debug.LogError("[KOJI-RIG] Koji'de KojiVisualSwitcher yok (Faz 04 sahnesi bekleniyor).");
                return false;
            }

            var old = koji.transform.Find(KojiRigFactory.RootName);
            if (old != null) Object.DestroyImmediate(old.gameObject);

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            var result = KojiRigFactory.Build(koji, settings, instance, controller, lineMaterial);
            switcher.BindRig(result.Root);
            switcher.SetMode(KojiVisualSwitcher.VisualMode.Rig);

            EditorUtility.SetDirty(koji.gameObject);
            EditorSceneManager.MarkSceneDirty(scene);
            bool saved = EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log($"[KOJI-RIG] Game.unity: geçici rig eklendi, varsayılan görsel Rig (kaydedildi: {saved}). " +
                      $"Şerit: atkı {(result.Scarf != null ? "var" : "yok")}, bant uçları {result.HeadbandTails.Length}.");
            return saved;
        }
    }
}
