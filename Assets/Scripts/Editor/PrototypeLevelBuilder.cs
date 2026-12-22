using System.IO;
using KojiKaze.Gameplay;
using KojiKaze.Gameplay.Prototype;
using KojiKaze.Player;
using KojiKaze.Player.Input;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace KojiKaze.EditorTools
{
    /// <summary>
    /// GEÇİCİ (Faz 03): Game sahnesine graybox test parkurunu kurar.
    /// Menü: KOJI KAZE > Prototype > Rebuild Graybox Test Level
    /// Ayar dosyaları zaten varsa korunur (yaptığınız ayarlar silinmez); yalnızca sahnedeki prototip nesneleri
    /// yeniden oluşturulur.
    /// </summary>
    public static class PrototypeLevelBuilder
    {
        public const string ScenePath = "Assets/Scenes/Game.unity";
        public const string SettingsFolder = "Assets/Settings/Gameplay";
        public const string MovementSettingsPath = SettingsFolder + "/KojiMovementSettings.asset";
        public const string InputSettingsPath = SettingsFolder + "/KojiInputSettings.asset";
        public const string SpriteFolder = "Assets/Art/Prototype";
        public const string SquareSpritePath = SpriteFolder + "/GrayboxSquare.png";

        static readonly string[] GeneratedRoots = { "Koji", "GrayboxLevel", "GameSystems", "SpawnPoint" };

        [MenuItem("KOJI KAZE/Prototype/Rebuild Graybox Test Level")]
        public static void RebuildFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Rebuild();
        }

        /// <summary>Komut satırı (batchmode) girişi.</summary>
        public static void RebuildFromCommandLine()
        {
            Rebuild();
            Debug.Log("[KOJI] Graybox test seviyesi kuruldu.");
        }

        static void Rebuild()
        {
            var movement = LoadOrCreate<KojiMovementSettings>(MovementSettingsPath);
            var input = LoadOrCreate<KojiInputSettings>(InputSettingsPath);
            var square = LoadOrCreateSquareSprite();

            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            foreach (var go in scene.GetRootGameObjects())
            {
                foreach (string name in GeneratedRoots)
                {
                    if (go.name == name) { Object.DestroyImmediate(go); break; }
                }
            }

            var systems = new GameObject("GameSystems");
            var bootstrap = systems.AddComponent<GameBootstrap>();
            bootstrap.Bind(movement);
            var flow = systems.AddComponent<LevelFlow>();
            var overlay = systems.AddComponent<DebugOverlay>();
            overlay.Bind(flow);

            var spawn = new GameObject("SpawnPoint").transform;
            spawn.position = GrayboxTestLevel.SpawnPoint;

            var levelRoot = new GameObject("GrayboxLevel").transform;
            GrayboxTestLevel.Build(levelRoot, square, flow);

            var koji = GrayboxFactory.CreateKoji(GrayboxTestLevel.SpawnPoint, movement, input, square);

            var camera = Camera.main;
            if (camera == null)
            {
                Debug.LogError("[KOJI] Sahnede Main Camera bulunamadı.");
                return;
            }
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.78f, 0.84f, 0.90f);
            var follow = camera.GetComponent<CameraFollow>();
            if (follow == null) follow = camera.gameObject.AddComponent<CameraFollow>();
            follow.Target = koji.transform;
            camera.orthographic = true;
            camera.orthographicSize = 5.5f;
            camera.transform.position = new Vector3(6f, 2.75f, -10f);

            flow.Bind(koji, spawn, follow);

            EditorUtility.SetDirty(bootstrap);
            EditorUtility.SetDirty(flow);
            EditorUtility.SetDirty(overlay);
            EditorUtility.SetDirty(follow);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
        }

        static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;

            EnsureFolder(Path.GetDirectoryName(path)?.Replace('\\', '/'));
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            AssetDatabase.SaveAssets();
            return asset;
        }

        static Sprite LoadOrCreateSquareSprite()
        {
            var existing = AssetDatabase.LoadAssetAtPath<Sprite>(SquareSpritePath);
            if (existing != null) return existing;

            EnsureFolder(SpriteFolder);
            const int size = 8;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color32[size * size];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(255, 255, 255, 255);
            texture.SetPixels32(pixels);
            texture.Apply();
            File.WriteAllBytes(SquareSpritePath, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);

            AssetDatabase.ImportAsset(SquareSpritePath, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(SquareSpritePath);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = size; // 1 kare = 1 birim
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();

            return AssetDatabase.LoadAssetAtPath<Sprite>(SquareSpritePath);
        }

        static void EnsureFolder(string folder)
        {
            if (string.IsNullOrEmpty(folder) || AssetDatabase.IsValidFolder(folder)) return;
            string parent = Path.GetDirectoryName(folder)?.Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }
    }
}
