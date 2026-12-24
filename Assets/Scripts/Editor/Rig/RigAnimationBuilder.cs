using System.Collections.Generic;
using System.IO;
using KojiKaze.Presentation;
using KojiKaze.Presentation.Mannequin;
using KojiKaze.Presentation.Rig;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace KojiKaze.EditorTools.Rig
{
    /// <summary>
    /// GEÇİCİ (2026-12-24): Skeletal rig Koji'nin klipleri ve Animator Controller'ı. Pozlar maket pozlarından
    /// (MannequinPoses: zamanlama ve açılar cihazda denenmiş) türetilir, diz ve dirsek bükümleri eklenir.
    ///
    /// Açı kuralı (maketle aynı): uzuv aşağıyı gösterirken 0°, + açı ucu ileri (sağa) taşır; gövde için − öne eğilmedir.
    /// Diz: + değer baldırı geriye büker. Dirsek: + değer ön kolu ileri büker. Ayak ve el çizildiği açıyı korur.
    ///
    /// Durum adları, ilerleme parametreleri ve doğrudan oynatma (geçiş yok) maket controller'ıyla aynıdır;
    /// KojiAnimationDriver değişmeden çalışır. Takla ve yerde takla dönüşü sürücünün Spin katmanındadır.
    /// Profil PSD'si geldiğinde aynı üretici yeni dinlenme açılarıyla yeniden çalıştırılır.
    /// </summary>
    public static class RigAnimationBuilder
    {
        public const string Folder = "Assets/Animation/Koji/Rig";
        public const string ControllerPath = Folder + "/KojiRig.controller";

        /// <summary>Maket kalça yüksekliği değişimini rig'e çeviren oran (profil rig kalçası ≈ 0,53 / maket 0,68 birim).</summary>
        const float HipsTravel = 0.78f;

        public struct Pose
        {
            public MannequinPose body;
            public float kneeBack, kneeFront, elbowBack, elbowFront;

            public Pose(MannequinPose body, float kneeBack, float kneeFront, float elbowBack, float elbowFront)
            {
                this.body = body;
                this.kneeBack = kneeBack;
                this.kneeFront = kneeFront;
                this.elbowBack = elbowBack;
                this.elbowFront = elbowFront;
            }
        }

        // _R = kameraya yakın (maketteki "Front"), _L = uzak ("Back").
        public static readonly Pose RunContactA = new Pose(MannequinPoses.RunContactA, 45f, 12f, 75f, 60f);
        public static readonly Pose RunPassA = new Pose(MannequinPoses.RunPassA, 95f, 18f, 70f, 70f);
        public static readonly Pose RunContactB = new Pose(MannequinPoses.RunContactB, 12f, 45f, 60f, 75f);
        public static readonly Pose RunPassB = new Pose(MannequinPoses.RunPassB, 18f, 95f, 70f, 70f);
        public static readonly Pose Rise = new Pose(MannequinPoses.Rise, 25f, 75f, 70f, 45f);
        public static readonly Pose Apex = new Pose(MannequinPoses.Apex, 60f, 55f, 50f, 40f);
        public static readonly Pose Fall = new Pose(MannequinPoses.Fall, 30f, 20f, 30f, 25f);
        public static readonly Pose LandImpact = new Pose(MannequinPoses.LandImpact, 70f, 65f, 40f, 40f);
        public static readonly Pose Tuck = new Pose(MannequinPoses.Tuck, 150f, 150f, 70f, 60f);
        public static readonly Pose Dead = new Pose(MannequinPoses.Dead, 20f, 25f, 20f, 20f);

        struct Key
        {
            public float time;
            public Pose pose;
            public Key(float t, Pose p) { time = t; pose = p; }
        }

        /// <summary>Prefab'dan okunan dinlenme verisi (yol, yerel açı, dünya açısı, yerel konum).</summary>
        sealed class RestPose
        {
            public readonly Dictionary<string, string> Paths = new Dictionary<string, string>();
            public readonly Dictionary<string, float> Local = new Dictionary<string, float>();
            public readonly Dictionary<string, float> World = new Dictionary<string, float>();
            public Vector2 RootPosition;

            public RestPose(GameObject prefab)
            {
                foreach (var b in KojiRigDefinition.Bones)
                {
                    var t = RigJointExerciser.FindDeep(prefab.transform, KojiRigDefinition.ObjectName(b.Name));
                    if (t == null) throw new System.InvalidOperationException("Rig kemiği yok: " + b.Name);
                    Paths[b.Name] = KojiRigFactory.RigInstanceName + "/" + AnimationUtility.CalculateTransformPath(t, prefab.transform);
                    Local[b.Name] = t.localEulerAngles.z;
                    World[b.Name] = t.eulerAngles.z;
                    if (b.Name == "Root") RootPosition = t.localPosition;
                }
            }
        }

        public static AnimatorController Build(GameObject rigPrefab)
        {
            EnsureFolder(Folder);
            var rest = new RestPose(rigPrefab);

            var run = Clip(rest, "Run", true,
                new Key(0f, RunContactA), new Key(0.25f, RunPassA), new Key(0.5f, RunContactB), new Key(0.75f, RunPassB),
                new Key(1f, RunContactA));
            var land = Clip(rest, "Land", false, new Key(0f, LandImpact), new Key(1f, RunContactA));
            var rise = Clip(rest, "Rise", false, new Key(0f, Rise), new Key(1f, Rise));
            var apex = Clip(rest, "Apex", false, new Key(0f, Apex), new Key(1f, Apex));
            var fall = Clip(rest, "Fall", false, new Key(0f, Fall), new Key(1f, Fall));
            var flip = Clip(rest, "Flip", false,
                new Key(0f, Apex), new Key(0.22f, Tuck), new Key(0.72f, Tuck), new Key(1f, Apex));
            var rollStart = Clip(rest, "RollStart", false, new Key(0f, RunContactA), new Key(1f, Tuck));
            var rollActive = Clip(rest, "RollActive", false, new Key(0f, Tuck), new Key(1f, Tuck));
            var rollEnd = Clip(rest, "RollEnd", false, new Key(0f, Tuck), new Key(1f, RunContactA));
            var rollDrop = Clip(rest, "RollDrop", false, new Key(0f, Tuck), new Key(1f, Tuck));
            var dead = Clip(rest, "Dead", false, new Key(0f, Dead), new Key(1f, Dead));

            if (File.Exists(ControllerPath)) AssetDatabase.DeleteAsset(ControllerPath);
            var controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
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

            // Geçiş yok: KojiAnimationDriver durumları doğrudan oynatır (aynı kare tepki).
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
            Debug.Log("[KOJI-RIG] Rig klipleri üretildi: " + Folder);
            return controller;
        }

        /// <summary>Bir pozun kemik yerel açıları (derece). Test ve önizleme için de kullanılır.</summary>
        static Dictionary<string, float> Angles(RestPose rest, Pose p)
        {
            var a = new Dictionary<string, float>();
            var m = p.body;

            float spine = rest.Local["Spine"] + m.torso;
            a["Spine"] = spine;
            a["Neck"] = rest.Local["Neck"] + m.head * 0.5f;
            a["Head"] = rest.Local["Head"] + m.head * 0.5f;

            // Bacaklar: kalça (Hips) dönmez; uyluk dünya açısı = −90 + bacak açısı.
            float hipsWorld = rest.World["Hips"];
            Leg(a, rest, "R", hipsWorld, m.legFront, p.kneeFront);
            Leg(a, rest, "L", hipsWorld, m.legBack, p.kneeBack);

            // Kollar gövdeye bağlıdır: gövdeye göre −90 + kol açısı (gövde eğilince kol da eğilir).
            float spineWorldRest = rest.World["Spine"];
            a["UpperArm_R"] = -90f + m.armFront - spineWorldRest;
            a["Forearm_R"] = p.elbowFront;
            a["UpperArm_L"] = -90f + m.armBack - spineWorldRest;
            a["Forearm_L"] = p.elbowBack;
            return a;
        }

        static void Leg(Dictionary<string, float> a, RestPose rest, string side, float hipsWorld, float swing, float knee)
        {
            float thighWorld = -90f + swing;
            float shinWorld = thighWorld - knee;
            a["Thigh_" + side] = thighWorld - hipsWorld;
            a["Shin_" + side] = -knee;
            // Ayakkabı çizildiği dünya açısını korur (düz basar).
            a["Foot_" + side] = rest.World["Foot_" + side] - shinWorld;
        }

        static Vector2 RootPosition(RestPose rest, Pose p)
        {
            var m = p.body;
            float scale = HipsTravel / KojiRigFactory.RigScale;
            return rest.RootPosition + new Vector2(m.hipsX * scale, (m.hipsY - MannequinPoses.StandHipsY) * scale);
        }

        static AnimationClip Clip(RestPose rest, string name, bool loop, params Key[] keys)
        {
            string path = $"{Folder}/{name}.anim";
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (clip == null)
            {
                clip = new AnimationClip { name = name, frameRate = 60f };
                AssetDatabase.CreateAsset(clip, path);
            }
            clip.ClearCurves();

            var perKey = new List<Dictionary<string, float>>();
            foreach (var k in keys) perKey.Add(Angles(rest, k.pose));

            foreach (var bone in perKey[0].Keys)
            {
                var curve = new AnimationCurve();
                float previous = rest.Local[bone];
                for (int i = 0; i < keys.Length; i++)
                {
                    // Bir önceki değere en yakın eşdeğer açı: ara değerleme kısa yoldan döner.
                    float v = previous + Mathf.DeltaAngle(previous, perKey[i][bone]);
                    curve.AddKey(new Keyframe(keys[i].time, v));
                    previous = v;
                }
                SetCurve(clip, rest.Paths[bone], "localEulerAnglesRaw.z", curve);
                SetCurve(clip, rest.Paths[bone], "localEulerAnglesRaw.x", Constant(keys, 0f));
                SetCurve(clip, rest.Paths[bone], "localEulerAnglesRaw.y", Constant(keys, 0f));
            }

            var px = new AnimationCurve();
            var py = new AnimationCurve();
            foreach (var k in keys)
            {
                var pos = RootPosition(rest, k.pose);
                px.AddKey(new Keyframe(k.time, pos.x));
                py.AddKey(new Keyframe(k.time, pos.y));
            }
            SetCurve(clip, rest.Paths["Root"], "m_LocalPosition.x", px);
            SetCurve(clip, rest.Paths["Root"], "m_LocalPosition.y", py);
            SetCurve(clip, rest.Paths["Root"], "m_LocalPosition.z", Constant(keys, 0f));

            var clipSettings = AnimationUtility.GetAnimationClipSettings(clip);
            clipSettings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, clipSettings);
            EditorUtility.SetDirty(clip);
            return clip;
        }

        static void EnsureFolder(string folder)
        {
            if (string.IsNullOrEmpty(folder) || AssetDatabase.IsValidFolder(folder)) return;
            string parent = Path.GetDirectoryName(folder)?.Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }

        static AnimationCurve Constant(Key[] keys, float value)
        {
            var c = new AnimationCurve();
            foreach (var k in keys) c.AddKey(new Keyframe(k.time, value));
            return c;
        }

        static void SetCurve(AnimationClip clip, string path, string property, AnimationCurve curve)
        {
            for (int i = 0; i < curve.length; i++)
            {
                AnimationUtility.SetKeyLeftTangentMode(curve, i, AnimationUtility.TangentMode.ClampedAuto);
                AnimationUtility.SetKeyRightTangentMode(curve, i, AnimationUtility.TangentMode.ClampedAuto);
            }
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(path, typeof(Transform), property), curve);
        }
    }
}
