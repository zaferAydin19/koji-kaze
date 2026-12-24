using System.IO;
using System.Linq;
using System.Security.Cryptography;
using KojiKaze.Gameplay;
using KojiKaze.Gameplay.Prototype;
using KojiKaze.Player;
using KojiKaze.Player.Input;
using KojiKaze.Presentation;
using KojiKaze.Presentation.Koji3D;
using KojiKaze.EditorTools.FrameByFrame;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace KojiKaze.EditorTools.Koji3D
{
    /// <summary>
    /// R2 — Koji 3D V001 animasyon prototipi kurulumu. Game.unity'ye dokunmaz.
    /// 1. Animasyon FBX'ini ve dokuyu kopyalar (üzerine yazmaz), Humanoid olarak içe aktarır (Avatar = model FBX'i).
    /// 2. Unlit materyali ve Animator Controller'ı (KojiAnimationDriver durum adları) üretir.
    /// 3. Ayrı test sahnesini Faz 03 parkuruyla kurar: Assets/Scenes/Tests/Koji3DR2Test.unity
    /// Komut satırı: -executeMethod KojiKaze.EditorTools.Koji3D.Koji3DR2Setup.SetupFromCommandLine | BuildApkFromCommandLine
    /// </summary>
    public static class Koji3DR2Setup
    {
        public const string ExportFolder = "ArtSource/Koji3D/V001/Export";
        public const string ModelPath = Koji3DR1Probe.HumanoidPath;
        /// <summary>
        /// Animasyon kaynağı. v2 (2026-12-24): kaymasız koşu döngüsü; diğer 8 klip v1 ile aynı. v1 dosyası
        /// (Koji3D_V001_Anims.fbx) ArtSource'ta değiştirilmeden durur.
        /// </summary>
        public const string AnimSource = ExportFolder + "/Koji3D_V001_Anims_v2.fbx";
        public const string TextureSource = ExportFolder + "/Koji3D_V001_Color.png";
        public const string AnimFolder = "Assets/Animation/Koji3D";
        public const string AnimPath = AnimFolder + "/Koji3D_V001_Anims.fbx";
        public const string ControllerPath = AnimFolder + "/Koji3D.controller";
        /// <summary>Yalnızca testler için: aynı kliplerin Generic kopyası (Humanoid hedeflemesinin doğruluğu ölçülür).</summary>
        public const string GenericAnimPath = Koji3DR1Probe.Folder + "/_R1Test/Koji3D_V001_Anims_Generic.fbx";
        public const string TexturePath = Koji3DR1Probe.Folder + "/Koji3D_V001_Color.png";
        public const string MaterialPath = Koji3DR1Probe.Folder + "/Koji3D_V001_Unlit.mat";
        public const string ScenePath = "Assets/Scenes/Tests/Koji3DR2Test.unity";
        public const string ApkPath = "Builds/Android/KojiKaze-Koji3D-R2.apk";
        public const string UnlitShader = "Universal Render Pipeline/Unlit";

        /// <summary>Blender klip adları. Sıra: rapor ve testler için.</summary>
        public static readonly string[] Clips =
            { "Run", "Rise", "Apex", "Fall", "Land", "Flip", "GroundRollStart", "GroundRollActive", "GroundRollEnd" };
        public static readonly string[] LoopClips = { "Run", "GroundRollActive" };

        /// <summary>KojiAnimationDriver durumu → klip. RollDrop ve Dead için R2'de ayrı klip yok (rapor: bilinen sorun).</summary>
        public static string ClipFor(KojiAnimState s)
        {
            switch (s)
            {
                case KojiAnimState.RollStart: return "GroundRollStart";
                case KojiAnimState.RollActive: return "GroundRollActive";
                case KojiAnimState.RollEnd: return "GroundRollEnd";
                case KojiAnimState.RollDrop: return "GroundRollActive";
                case KojiAnimState.Dead: return "Fall";
                default: return s.ToString();
            }
        }

        /// <summary>
        /// Unity'deki animasyon FBX kopyalarını (Humanoid + Generic karşılaştırma) AnimSource ile açıkça değiştirir ve
        /// içe aktarma ayarlarını yeniden uygular. Klip adları aynı kaldığı için controller ve sahneler bağlı kalır.
        /// Import() kopyaların üzerine kendiliğinden yazmaz; bu adım yalnızca bilerek çağrılır.
        /// </summary>
        public static void ReplaceAnimationsFromCommandLine()
        {
            bool ok = File.Exists(AnimSource);
            if (ok)
            {
                foreach (var dst in new[] { AnimPath, GenericAnimPath })
                {
                    File.Copy(AnimSource, dst, true);
                    Debug.Log($"[KOJI3D-R2] Animasyon kopyası değiştirildi: {AnimSource} → {dst}");
                }
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                ok = Import(); // controller yeniden kurulmaz: GUID ve sahne bağlantıları korunur
            }
            else Fail("Kaynak yok: " + AnimSource);
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }

        public static void SetupFromCommandLine()
        {
            bool ok = Import() && BuildController() != null && BuildMaterial() != null && BuildScene();
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }

        public static void BuildApkFromCommandLine()
        {
            var report = FrameTestSceneBuilder.BuildApk(ScenePath, ApkPath, "Koji 3D R2");
            if (Application.isBatchMode)
                EditorApplication.Exit(report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded ? 0 : 1);
        }

        // ------------------------------------------------------------------ 1. İçe aktarma
        public static bool Import()
        {
            if (!CopyIfMissing(AnimSource, AnimPath) || !CopyIfMissing(TextureSource, TexturePath)) return false;
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            var tex = (TextureImporter)AssetImporter.GetAtPath(TexturePath);
            tex.textureType = TextureImporterType.Default;
            tex.sRGBTexture = true;
            tex.mipmapEnabled = true;
            tex.maxTextureSize = 2048;
            tex.alphaSource = TextureImporterAlphaSource.None;
            tex.SaveAndReimport();

            var avatar = ModelAvatar();
            if (avatar == null || !avatar.isHuman) return Fail("Model FBX'inde Humanoid Avatar yok (önce R1 Probe).");

            var mi = (ModelImporter)AssetImporter.GetAtPath(AnimPath);
            mi.globalScale = 1f; mi.useFileScale = true; mi.bakeAxisConversion = true;
            mi.importAnimation = true; mi.importCameras = false; mi.importLights = false; mi.importBlendShapes = false;
            mi.materialImportMode = ModelImporterMaterialImportMode.None;
            mi.animationType = ModelImporterAnimationType.Human;
            mi.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
            mi.sourceAvatar = avatar;
            mi.animationCompression = ModelImporterAnimationCompression.Off;
            mi.resampleCurves = true;
            mi.SaveAndReimport();

            mi = (ModelImporter)AssetImporter.GetAtPath(AnimPath);
            var clips = mi.defaultClipAnimations.Select(c =>
            {
                string name = c.takeName.Contains("|") ? c.takeName.Substring(c.takeName.LastIndexOf('|') + 1) : c.takeName;
                c.name = name;
                c.loopTime = LoopClips.Contains(name);
                c.loopPose = false;            // döngü Blender'da kusursuz kuruldu; Unity'nin poz karıştırması gerekmez
                c.lockRootRotation = true; c.keepOriginalOrientation = true;
                c.lockRootHeightY = true; c.keepOriginalPositionY = true;
                c.lockRootPositionXZ = true; c.keepOriginalPositionXZ = true;
                c.heightFromFeet = false; c.mirror = false;
                return c;
            }).ToArray();
            mi.clipAnimations = clips;
            mi.SaveAndReimport();
            Debug.Log($"[KOJI3D-R2] Animasyon FBX'i içe aktarıldı: {string.Join(", ", clips.Select(c => c.name))}");

            if (!CopyIfMissing(AnimSource, GenericAnimPath)) return false;
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var gi = (ModelImporter)AssetImporter.GetAtPath(GenericAnimPath);
            gi.globalScale = 1f; gi.useFileScale = true; gi.bakeAxisConversion = true;
            gi.importCameras = false; gi.importLights = false; gi.importBlendShapes = false;
            gi.materialImportMode = ModelImporterMaterialImportMode.None;
            gi.animationType = ModelImporterAnimationType.Generic;
            gi.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
            gi.animationCompression = ModelImporterAnimationCompression.Off;
            gi.optimizeGameObjects = false;
            gi.SaveAndReimport();
            return true;
        }

        public static Avatar ModelAvatar() =>
            AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<Avatar>().FirstOrDefault();

        public static AnimationClip Clip(string name) =>
            AssetDatabase.LoadAllAssetsAtPath(AnimPath).OfType<AnimationClip>().FirstOrDefault(c => c.name == name);

        /// <summary>
        /// Yerde takla kaldırma verisi (KojiRollLift). Takla pozları (GroundRollStart, GroundRollActive,
        /// GroundRollEnd örnekleri) Koji düzleminde (x = −model z, y = model y) 72 yönde incelenir; her yönde dış sınıra
        /// <see cref="RollProbeMargin"/> kadar yakın köşeler yoklama noktası olur (yay salınımı payı dahil). Her nokta
        /// için mesh uzayı konumu ve 4 deri etkisi (ağırlığa göre azalan) saklanır.
        /// </summary>
        public static Koji3DVisualFactory.RollData RollData()
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            var go = Object.Instantiate(model);
            var baked = new Mesh();
            try
            {
                var animator = go.GetComponent<Animator>() ?? go.AddComponent<Animator>();
                animator.avatar = ModelAvatar(); animator.applyRootMotion = false; animator.Rebind();
                var smr = go.GetComponentInChildren<SkinnedMeshRenderer>();
                var mesh = smr.sharedMesh;
                var verts = mesh.vertices;
                var weights = mesh.boneWeights;
                var binds = mesh.bindposes;
                var smrBones = smr.bones;

                var keep = new System.Collections.Generic.HashSet<int>();
                foreach (var (clip, t) in RollPoseSamples())
                {
                    clip.SampleAnimation(go, t);
                    smr.BakeMesh(baked, true);
                    var m = smr.transform.localToWorldMatrix;
                    var pts = baked.vertices.Select(v => go.transform.InverseTransformPoint(m.MultiplyPoint3x4(v)))
                        .Select(p => new Vector2(-p.z, p.y)).ToArray();
                    for (int k = 0; k < 72; k++)
                    {
                        float a = k * 5f * Mathf.Deg2Rad;
                        var down = new Vector2(Mathf.Sin(a), Mathf.Cos(a)); // a kadar dönünce yükseklik = bu yönle iç çarpım
                        float best = float.PositiveInfinity;
                        for (int v = 0; v < pts.Length; v++) best = Mathf.Min(best, Vector2.Dot(down, pts[v]));
                        for (int v = 0; v < pts.Length; v++)
                            if (Vector2.Dot(down, pts[v]) <= best + RollProbeMargin) keep.Add(v);
                    }
                }

                var used = new System.Collections.Generic.Dictionary<int, int>(); // smr kemik dizini → veri dizini
                var names = new System.Collections.Generic.List<string>();
                var bindList = new System.Collections.Generic.List<Matrix4x4>();
                var points = new System.Collections.Generic.List<Vector3>();
                var ib = new System.Collections.Generic.List<int>();
                var iw = new System.Collections.Generic.List<float>();
                foreach (var v in keep.OrderBy(x => x))
                {
                    var w = weights[v];
                    var inf = new[] { (w.boneIndex0, w.weight0), (w.boneIndex1, w.weight1), (w.boneIndex2, w.weight2), (w.boneIndex3, w.weight3) }
                        .OrderByDescending(x => x.Item2).ToArray();
                    points.Add(verts[v]);
                    foreach (var (bi, bw) in inf)
                    {
                        if (!used.TryGetValue(bi, out int slot))
                        {
                            slot = names.Count; used[bi] = slot;
                            names.Add(smrBones[bi].name); bindList.Add(binds[bi]);
                        }
                        ib.Add(slot); iw.Add(bw);
                    }
                }
                Debug.Log($"[KOJI3D-R2] Takla kaldırma verisi: {points.Count} yoklama köşesi (toplam {verts.Length}), {names.Count} kemik");
                return new Koji3DVisualFactory.RollData
                {
                    BoneNames = names.ToArray(), Bindposes = bindList.ToArray(), Points = points.ToArray(),
                    InfluenceBone = ib.ToArray(), InfluenceWeight = iw.ToArray(),
                };
            }
            finally
            {
                Object.DestroyImmediate(baked);
                Object.DestroyImmediate(go);
            }
        }

        /// <summary>Yoklama seçimi için dış sınır payı: yay zincirli saç/bant salınımının uçları kaydırabileceği mesafe.</summary>
        public const float RollProbeMargin = 0.05f;

        /// <summary>Takla pozu örnekleri: Start (0..1), Active (sabit poz, tüm kareler), End (0..1).</summary>
        public static System.Collections.Generic.List<(AnimationClip, float)> RollPoseSamples()
        {
            var list = new System.Collections.Generic.List<(AnimationClip, float)>();
            var start = Clip("GroundRollStart"); var active = Clip("GroundRollActive"); var end = Clip("GroundRollEnd");
            for (int i = 0; i <= 6; i++) list.Add((start, start.length * i / 6f));
            for (int i = 0; i <= 12; i++) list.Add((active, active.length * i / 12f));
            for (int i = 0; i <= 6; i++) list.Add((end, end.length * i / 6f));
            return list;
        }

        /// <summary>Verilen takla pozundaki tüm köşeler, Koji düzleminde; yalnızca testler için.</summary>
        public static Vector2[] RollPosePoints(AnimationClip clip, float t)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            var go = Object.Instantiate(model);
            var baked = new Mesh();
            try
            {
                var animator = go.GetComponent<Animator>() ?? go.AddComponent<Animator>();
                animator.avatar = ModelAvatar(); animator.applyRootMotion = false; animator.Rebind();
                var smr = go.GetComponentInChildren<SkinnedMeshRenderer>();
                clip.SampleAnimation(go, t);
                smr.BakeMesh(baked, true);
                var m = smr.transform.localToWorldMatrix;
                return baked.vertices.Select(v => go.transform.InverseTransformPoint(m.MultiplyPoint3x4(v)))
                    .Select(p => new Vector2(-p.z, p.y)).ToArray();
            }
            finally
            {
                Object.DestroyImmediate(baked);
                Object.DestroyImmediate(go);
            }
        }

        // ------------------------------------------------------------------ 2. Materyal ve controller
        public static Material BuildMaterial()
        {
            var shader = Shader.Find(UnlitShader);
            if (shader == null) { Fail("Shader yok: " + UnlitShader); return null; }
            var mat = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, MaterialPath); }
            mat.shader = shader;
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(TexturePath);
            mat.SetTexture("_BaseMap", tex);
            mat.mainTexture = tex;
            mat.SetColor("_BaseColor", Color.white);
            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssets();
            return mat;
        }

        public static AnimatorController BuildController()
        {
            if (File.Exists(ControllerPath)) AssetDatabase.DeleteAsset(ControllerPath);
            var controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            controller.AddParameter(KojiAnimationDriver.ProgressParameter, AnimatorControllerParameterType.Float);
            controller.AddParameter(KojiAnimationDriver.RunRateParameter, AnimatorControllerParameterType.Float);
            var sm = controller.layers[0].stateMachine;
            int i = 0;
            AnimatorState run = null;
            foreach (KojiAnimState s in System.Enum.GetValues(typeof(KojiAnimState)))
            {
                var clip = Clip(ClipFor(s));
                if (clip == null) { Fail("Klip yok: " + ClipFor(s)); return null; }
                var state = sm.AddState(KojiAnimStateResolver.StateName(s), new Vector3(300 + 250 * (i / 6), 70 * (i % 6), 0));
                i++;
                state.motion = clip;
                state.writeDefaultValues = true;
                state.iKOnFeet = false;
                if (KojiAnimStateResolver.IsProgressDriven(s))
                {
                    state.timeParameterActive = true;
                    state.timeParameter = KojiAnimationDriver.ProgressParameter;
                }
                if (s == KojiAnimState.Run)
                {
                    state.speedParameterActive = true;
                    state.speedParameter = KojiAnimationDriver.RunRateParameter;
                    run = state;
                }
            }
            sm.defaultState = run; // geçiş yok: sürücü durumları doğrudan oynatır
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            return controller;
        }

        // ------------------------------------------------------------------ 3. Test sahnesi
        public static bool BuildScene()
        {
            if (File.Exists(ScenePath)) AssetDatabase.DeleteAsset(ScenePath); // yalnızca bu kurucunun kendi sahnesi
            var movement = AssetDatabase.LoadAssetAtPath<KojiMovementSettings>(PrototypeLevelBuilder.MovementSettingsPath);
            var input = AssetDatabase.LoadAssetAtPath<KojiInputSettings>(PrototypeLevelBuilder.InputSettingsPath);
            var square = AssetDatabase.LoadAssetAtPath<Sprite>(PrototypeLevelBuilder.SquareSpritePath);
            var presentation = AssetDatabase.LoadAssetAtPath<KojiPresentationSettings>(Faz04SceneBuilder.PresentationSettingsPath);
            if (movement == null || input == null || square == null || presentation == null)
                return Fail("Faz 03/04 ayar dosyaları bulunamadı (salt okunur kullanılır, oluşturulmaz).");
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (model == null || controller == null || material == null) return Fail("Model, controller veya materyal yok.");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5.5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.78f, 0.84f, 0.90f);
            cam.nearClipPlane = 0.1f; cam.farClipPlane = 100f;
            camGo.transform.position = new Vector3(6f, 2.75f, -10f);
            var follow = camGo.AddComponent<CameraFollow>();

            var systems = new GameObject("GameSystems");
            systems.AddComponent<GameBootstrap>().Bind(movement);
            var flow = systems.AddComponent<LevelFlow>();
            systems.AddComponent<DebugOverlay>().Bind(flow);
            systems.AddComponent<PerformanceProbe>();
            systems.AddComponent<Koji3DTestOverlay>();

            var spawn = new GameObject("SpawnPoint").transform;
            spawn.position = GrayboxTestLevel.SpawnPoint;
            var levelRoot = new GameObject("GrayboxLevel").transform;
            GrayboxTestLevel.Build(levelRoot, square, flow);

            var koji = GrayboxFactory.CreateKoji(GrayboxTestLevel.SpawnPoint, movement, input, square);
            var graybox = koji.transform.Find("Visual");
            if (graybox != null) graybox.gameObject.SetActive(false); // yalnızca 3D görsel (kutu görseli gizli)

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
            Koji3DVisualFactory.Build(koji, presentation, instance, controller, ModelAvatar(), material,
                RollData());

            follow.Target = koji.transform;
            flow.Bind(koji, spawn, follow);
            BackgroundBuilder.Build(cam, new Vector2(6f, 2.75f), square);

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            bool saved = EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[KOJI3D-R2] Test sahnesi: {ScenePath} (kaydedildi: {saved})");
            return saved;
        }

        static bool CopyIfMissing(string src, string dst)
        {
            if (!File.Exists(src)) return Fail("Kaynak yok: " + src);
            Directory.CreateDirectory(Path.GetDirectoryName(dst));
            if (File.Exists(dst))
            {
                if (Hash(src) == Hash(dst)) return true;
                return Fail($"{dst} var ve kaynaktan farklı; üzerine yazılmadı.");
            }
            File.Copy(src, dst);
            return true;
        }

        static string Hash(string path)
        {
            using (var sha = SHA256.Create())
            using (var s = File.OpenRead(path))
                return System.BitConverter.ToString(sha.ComputeHash(s));
        }

        static bool Fail(string message)
        {
            Debug.LogError("[KOJI3D-R2] " + message);
            return false;
        }
    }
}
