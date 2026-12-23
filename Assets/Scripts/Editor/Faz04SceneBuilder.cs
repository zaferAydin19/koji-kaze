using System.IO;
using KojiKaze.Gameplay;
using KojiKaze.Player;
using KojiKaze.Presentation;
using KojiKaze.Presentation.Mannequin;
using KojiKaze.Scenery;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace KojiKaze.EditorTools
{
    /// <summary>
    /// GEÇİCİ (Faz 04): Game sahnesini Faz 03 graybox parkuru + Faz 04 sunum katmanıyla kurar.
    /// Menü: KOJI KAZE > Prototype > Rebuild Faz 04 Scene
    /// 1. Faz 03 kurucusunu çalıştırır (parkur, Koji, kamera — değişmeden).
    /// 2. Koji'ye maket karakteri, atkıyı ve kafa bandı uçlarını ekler; kutu görseli ile geçiş anahtarını kurar.
    /// 3. Parallax arka planı ve performans ölçümünü ekler.
    /// Animasyon klipleri yoksa üretilir; varsa korunur (yeniden üretmek için ayrı menü).
    /// </summary>
    public static class Faz04SceneBuilder
    {
        public const string PresentationSettingsPath = "Assets/Settings/Presentation/KojiPresentationSettings.asset";
        public const string AnimationFolder = "Assets/Animation/Koji/Mannequin";
        public const string ControllerPath = AnimationFolder + "/KojiMannequin.controller";
        public const string LineMaterialPath =
            "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";

        static readonly Vector2 CameraReference = new Vector2(6f, 2.75f);

        [MenuItem("KOJI KAZE/Prototype/Rebuild Faz 04 Scene")]
        public static void RebuildFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Rebuild(regenerateClips: false);
        }

        [MenuItem("KOJI KAZE/Prototype/Regenerate Mannequin Animations")]
        public static void RegenerateClipsFromMenu()
        {
            if (!EditorUtility.DisplayDialog("Maket animasyonları",
                    "Maket klipleri ve Animator Controller kod içindeki pozlardan yeniden üretilecek. " +
                    "Bu klasörde elle yaptığınız değişiklikler kaybolur. Devam edilsin mi?", "Yeniden üret", "Vazgeç"))
                return;
            MannequinAnimationBuilder.Build(AnimationFolder, ControllerPath);
        }

        /// <summary>Komut satırı (batchmode) girişi.</summary>
        public static void RebuildFromCommandLine()
        {
            Rebuild(regenerateClips: true);
            Debug.Log("[KOJI] Faz 04 sahnesi kuruldu.");
        }

        static void Rebuild(bool regenerateClips)
        {
            // 1) Faz 03 parkuru (aynı kurucu, değiştirilmeden).
            PrototypeLevelBuilder.RebuildFromCommandLine();

            var settings = LoadOrCreate<KojiPresentationSettings>(PresentationSettingsPath);
            var controllerAsset = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (controllerAsset == null || regenerateClips)
                controllerAsset = MannequinAnimationBuilder.Build(AnimationFolder, ControllerPath);
            var square = AssetDatabase.LoadAssetAtPath<Sprite>(PrototypeLevelBuilder.SquareSpritePath);
            var lineMaterial = AssetDatabase.LoadAssetAtPath<Material>(LineMaterialPath);
            if (lineMaterial == null) Debug.LogWarning("[KOJI] Şerit malzemesi bulunamadı: " + LineMaterialPath);

            var scene = EditorSceneManager.OpenScene(PrototypeLevelBuilder.ScenePath, OpenSceneMode.Single);

            KojiController koji = null;
            GameObject systems = null;
            foreach (var go in scene.GetRootGameObjects())
            {
                if (go.name == "Koji") koji = go.GetComponent<KojiController>();
                if (go.name == "GameSystems") systems = go;
                if (go.name == "ParallaxBackground") Object.DestroyImmediate(go);
            }
            if (koji == null || systems == null)
            {
                Debug.LogError("[KOJI] Faz 03 sahnesi bulunamadı (Koji / GameSystems).");
                return;
            }

            // 2) Maket Koji
            var mannequin = MannequinFactory.Build(koji, settings, square, controllerAsset, lineMaterial);
            var graybox = koji.transform.Find("Visual");
            var probe = systems.AddComponent<PerformanceProbe>();
            var switcher = koji.gameObject.AddComponent<KojiVisualSwitcher>();
            switcher.Bind(graybox != null ? graybox.gameObject : null, mannequin.Root, probe);
            probe.Bind(switcher);

            // 3) Parallax
            var camera = Camera.main;
            BackgroundBuilder.Build(camera, CameraReference, square);

            EditorUtility.SetDirty(koji.gameObject);
            EditorUtility.SetDirty(systems);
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

        internal static void EnsureFolder(string folder)
        {
            if (string.IsNullOrEmpty(folder) || AssetDatabase.IsValidFolder(folder)) return;
            string parent = Path.GetDirectoryName(folder)?.Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }
    }

    /// <summary>Maket pozlarından AnimationClip'leri ve Animator Controller'ı üretir.</summary>
    public static class MannequinAnimationBuilder
    {
        struct Key
        {
            public float time;
            public MannequinPose pose;
            public Key(float t, MannequinPose p) { time = t; pose = p; }
        }

        public static AnimatorController Build(string folder, string controllerPath)
        {
            Faz04SceneBuilder.EnsureFolder(folder);

            var run = Clip(folder, "Run", true,
                new Key(0f, MannequinPoses.RunContactA), new Key(0.25f, MannequinPoses.RunPassA),
                new Key(0.5f, MannequinPoses.RunContactB), new Key(0.75f, MannequinPoses.RunPassB),
                new Key(1f, MannequinPoses.RunContactA));
            var land = Clip(folder, "Land", false,
                new Key(0f, MannequinPoses.LandImpact), new Key(1f, MannequinPoses.RunContactA));
            var rise = Static(folder, "Rise", MannequinPoses.Rise);
            var apex = Static(folder, "Apex", MannequinPoses.Apex);
            var fall = Static(folder, "Fall", MannequinPoses.Fall);
            var flip = Clip(folder, "Flip", false,
                new Key(0f, MannequinPoses.Apex), new Key(0.22f, MannequinPoses.Tuck),
                new Key(0.72f, MannequinPoses.Tuck), new Key(1f, MannequinPoses.Apex));
            var rollStart = Clip(folder, "RollStart", false,
                new Key(0f, MannequinPoses.RunContactA), new Key(1f, MannequinPoses.Tuck));
            var rollActive = Static(folder, "RollActive", MannequinPoses.Tuck);
            var rollEnd = Clip(folder, "RollEnd", false,
                new Key(0f, MannequinPoses.Tuck), new Key(1f, MannequinPoses.RunContactA));
            var rollDrop = Static(folder, "RollDrop", MannequinPoses.Tuck);
            var dead = Static(folder, "Dead", MannequinPoses.Dead);

            if (File.Exists(controllerPath)) AssetDatabase.DeleteAsset(controllerPath);
            var controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            controller.AddParameter(KojiAnimationDriver.ProgressParameter, AnimatorControllerParameterType.Float);
            controller.AddParameter(KojiAnimationDriver.RunRateParameter, AnimatorControllerParameterType.Float);
            var sm = controller.layers[0].stateMachine;

            AnimatorState runState = null;
            void AddState(KojiAnimState s, AnimationClip clip, Vector2 pos)
            {
                var state = sm.AddState(KojiAnimStateResolver.StateName(s), new Vector3(pos.x, pos.y, 0f));
                state.motion = clip;
                state.writeDefaultValues = true;
                if (KojiAnimStateResolver.IsProgressDriven(s))
                {
                    state.timeParameterActive = true;
                    state.timeParameter = KojiAnimationDriver.ProgressParameter;
                }
                if (s == KojiAnimState.Run)
                {
                    state.speedParameterActive = true;
                    state.speedParameter = KojiAnimationDriver.RunRateParameter;
                    runState = state;
                }
            }

            // Geçiş (transition) yok: KojiAnimationDriver durumları doğrudan oynatır.
            AddState(KojiAnimState.Run, run, new Vector2(300, 0));
            AddState(KojiAnimState.Land, land, new Vector2(300, 70));
            AddState(KojiAnimState.Rise, rise, new Vector2(550, 0));
            AddState(KojiAnimState.Apex, apex, new Vector2(550, 70));
            AddState(KojiAnimState.Fall, fall, new Vector2(550, 140));
            AddState(KojiAnimState.Flip, flip, new Vector2(550, 210));
            AddState(KojiAnimState.RollStart, rollStart, new Vector2(800, 0));
            AddState(KojiAnimState.RollActive, rollActive, new Vector2(800, 70));
            AddState(KojiAnimState.RollEnd, rollEnd, new Vector2(800, 140));
            AddState(KojiAnimState.RollDrop, rollDrop, new Vector2(800, 210));
            AddState(KojiAnimState.Dead, dead, new Vector2(300, 210));
            sm.defaultState = runState;

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            Debug.Log("[KOJI] Maket animasyonları üretildi: " + folder);
            return controller;
        }

        static AnimationClip Static(string folder, string name, MannequinPose pose) =>
            Clip(folder, name, false, new Key(0f, pose), new Key(1f, pose));

        static AnimationClip Clip(string folder, string name, bool loop, params Key[] keys)
        {
            string path = $"{folder}/{name}.anim";
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (clip == null)
            {
                clip = new AnimationClip { name = name, frameRate = 60f };
                AssetDatabase.CreateAsset(clip, path);
            }
            clip.ClearCurves();

            SetPosition(clip, MannequinLayout.Hips, keys, p => p.hipsX, p => p.hipsY);
            SetRotation(clip, MannequinLayout.Torso, keys, p => p.torso);
            SetRotation(clip, MannequinLayout.Head, keys, p => p.head);
            SetRotation(clip, MannequinLayout.LegBack, keys, p => p.legBack);
            SetRotation(clip, MannequinLayout.LegFront, keys, p => p.legFront);
            SetRotation(clip, MannequinLayout.ArmBack, keys, p => p.armBack);
            SetRotation(clip, MannequinLayout.ArmFront, keys, p => p.armFront);

            var clipSettings = AnimationUtility.GetAnimationClipSettings(clip);
            clipSettings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, clipSettings);
            EditorUtility.SetDirty(clip);
            return clip;
        }

        static void SetPosition(AnimationClip clip, string path, Key[] keys, System.Func<MannequinPose, float> x,
            System.Func<MannequinPose, float> y)
        {
            Set(clip, path, "m_LocalPosition.x", keys, x);
            Set(clip, path, "m_LocalPosition.y", keys, y);
            Set(clip, path, "m_LocalPosition.z", keys, _ => 0f);
        }

        static void SetRotation(AnimationClip clip, string path, Key[] keys, System.Func<MannequinPose, float> z)
        {
            Set(clip, path, "localEulerAnglesRaw.x", keys, _ => 0f);
            Set(clip, path, "localEulerAnglesRaw.y", keys, _ => 0f);
            Set(clip, path, "localEulerAnglesRaw.z", keys, z);
        }

        static void Set(AnimationClip clip, string path, string property, Key[] keys,
            System.Func<MannequinPose, float> value)
        {
            var curve = new AnimationCurve();
            foreach (var k in keys) curve.AddKey(new Keyframe(k.time, value(k.pose)));
            for (int i = 0; i < curve.length; i++)
            {
                AnimationUtility.SetKeyLeftTangentMode(curve, i, AnimationUtility.TangentMode.ClampedAuto);
                AnimationUtility.SetKeyRightTangentMode(curve, i, AnimationUtility.TangentMode.ClampedAuto);
            }
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(path, typeof(Transform), property), curve);
        }
    }

    /// <summary>
    /// GEÇİCİ yer tutucu parallax katmanları (son Bamboo Forest sanatı değildir). Uzak dağlar, orta ve yakın bambu
    /// silüetleri; her döşemenin içeriği kendi sınırları içinde kalır, böylece tekrar ederken dikiş oluşmaz.
    /// </summary>
    public static class BackgroundBuilder
    {
        public static ParallaxBackground Build(Camera camera, Vector2 cameraReference, Sprite square)
        {
            var root = new GameObject("ParallaxBackground");
            var far = Layer(root.transform, "Far", 0.90f, 0.90f, 18f, -30, square, new Color(0.67f, 0.75f, 0.83f),
                BuildFar, 0.8f);
            var mid = Layer(root.transform, "Mid", 0.65f, 0.75f, 14f, -20, square, new Color(0.55f, 0.67f, 0.62f),
                BuildMid, 0.35f);
            var near = Layer(root.transform, "Near", 0.40f, 0.55f, 11f, -10, square, new Color(0.38f, 0.51f, 0.47f),
                BuildNear, 0.2f);

            var background = root.AddComponent<ParallaxBackground>();
            // Not: Editor'da Refresh çağrılmaz; döşeme kopyaları çalışma anında oluşturulur (sahneye kaydedilmez).
            background.Bind(camera, cameraReference, new[] { far, mid, near });
            return background;
        }

        delegate void TileContent(Transform tile, float width, Color color, int order, Sprite square);

        static ParallaxLayer Layer(Transform parent, string name, float followX, float followY, float width, int order,
            Sprite square, Color color, TileContent content, float baseTop)
        {
            const float bottom = -12f;
            var layerGo = new GameObject(name);
            layerGo.transform.SetParent(parent, false);
            layerGo.transform.position = Vector3.zero;

            var tile = new GameObject("Tile").transform;
            tile.SetParent(layerGo.transform, false);
            // Taban: döşeme genişliğinden biraz geniş (komşu döşemelerle arada kıl payı boşluk kalmaz).
            Box(tile, "Base", new Vector2(width * 0.5f, (bottom + baseTop) * 0.5f),
                new Vector2(width + 0.04f, baseTop - bottom), 0f, color, order, square);
            content(tile, width, color, order, square);

            var layer = layerGo.AddComponent<ParallaxLayer>();
            layer.Configure(followX, followY, width, tile, bottom);
            return layer;
        }

        static void BuildFar(Transform tile, float w, Color color, int order, Sprite square)
        {
            // Dağlar: 45° döndürülmüş kareler. (merkez x, boyut)
            (float x, float s)[] peaks = { (3.4f, 4.6f), (9.2f, 7.4f), (14.6f, 4.6f) };
            foreach (var (x, s) in peaks)
                Box(tile, "Peak", new Vector2(x, 0.8f), new Vector2(s, s), 45f, color, order, square);
        }

        static void BuildMid(Transform tile, float w, Color color, int order, Sprite square)
        {
            var rng = new System.Random(4);
            Color node = color * 0.88f; node.a = 1f;
            float[] xs = { 1.4f, 3.1f, 4.4f, 6.6f, 8.3f, 10.4f, 12.5f };
            foreach (float x in xs)
            {
                float h = 6f + (float)rng.NextDouble() * 3.5f;
                Stalk(tile, x, 0.22f, h, color, node, order, square);
                float leaf = 0.6f + (float)rng.NextDouble() * 0.3f;
                Box(tile, "Leaf", new Vector2(x - 0.35f, h - 0.4f), new Vector2(leaf, leaf * 0.45f), 30f, color, order, square);
                Box(tile, "Leaf", new Vector2(x + 0.35f, h - 0.9f), new Vector2(leaf, leaf * 0.45f), -30f, color, order, square);
            }
        }

        static void BuildNear(Transform tile, float w, Color color, int order, Sprite square)
        {
            var rng = new System.Random(9);
            Color node = color * 0.85f; node.a = 1f;
            float[] xs = { 1.6f, 4.8f, 7.2f, 9.6f };
            foreach (float x in xs)
            {
                float h = 9f + (float)rng.NextDouble() * 4f;
                Stalk(tile, x, 0.42f, h, color, node, order, square);
            }
            (float x, float s)[] bushes = { (3.2f, 1.5f), (8.4f, 1.8f) };
            foreach (var (x, s) in bushes)
                Box(tile, "Bush", new Vector2(x, 0.1f), new Vector2(s, s), 45f, color, order, square);
        }

        static void Stalk(Transform tile, float x, float width, float height, Color color, Color nodeColor, int order,
            Sprite square)
        {
            Box(tile, "Stalk", new Vector2(x, height * 0.5f - 0.5f), new Vector2(width, height + 1f), 0f, color, order,
                square);
            for (float y = 1.2f; y < height - 0.3f; y += 1.3f)
                Box(tile, "Node", new Vector2(x, y), new Vector2(width * 1.25f, 0.06f), 0f, nodeColor, order + 1, square);
        }

        static void Box(Transform parent, string name, Vector2 center, Vector2 size, float rotation, Color color,
            int order, Sprite square)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = center;
            go.transform.localRotation = Quaternion.Euler(0f, 0f, rotation);
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = square;
            sr.color = color;
            sr.sortingOrder = order;
        }
    }
}
