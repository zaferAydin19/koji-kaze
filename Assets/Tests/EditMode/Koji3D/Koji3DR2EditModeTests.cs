using System.Collections.Generic;
using System.Linq;
using KojiKaze.EditorTools.Koji3D;
using KojiKaze.Presentation;
using KojiKaze.Presentation.Koji3D;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace KojiKaze.Tests.Koji3D
{
    /// <summary>R2 — Koji 3D V001 varlık testleri: Avatar, klipler, controller, döngü, zemin, Humanoid doğruluğu.</summary>
    public sealed class Koji3DR2EditModeTests
    {
        static readonly Dictionary<string, float> ExpectedLength = new Dictionary<string, float>
        {
            { "Run", 1f }, { "Rise", 0.5f }, { "Apex", 0.5f }, { "Fall", 0.5f }, { "Land", 0.5f }, { "Flip", 1f },
            { "GroundRollStart", 0.25f }, { "GroundRollActive", 0.5f }, { "GroundRollEnd", 0.25f },
        };
        static readonly string[] Probes = { "Hips", "Head", "Hand.R", "Hand.L", "Foot.R", "Foot.L", "Forearm.R", "LowerLeg.L" };

        static GameObject Model => AssetDatabase.LoadAssetAtPath<GameObject>(Koji3DR2Setup.ModelPath);

        [Test]
        public void ModelAvatar_IsHuman_AndCustomBonesStayInHierarchy()
        {
            var avatar = Koji3DR2Setup.ModelAvatar();
            Assert.IsNotNull(avatar); Assert.IsTrue(avatar.isValid); Assert.IsTrue(avatar.isHuman);
            var names = Koji3DVisualFactory.HairChains.Concat(Koji3DVisualFactory.BandChains).SelectMany(c => c)
                .Concat(new[] { "Scabbard" });
            foreach (var n in names)
                Assert.IsNotNull(Koji3DVisualFactory.FindDeep(Model.transform, n), $"Özel kemik Unity hiyerarşisinde olmalı: {n}");
            var scabbard = Koji3DVisualFactory.FindDeep(Model.transform, "Scabbard");
            Assert.AreEqual("Chest", scabbard.parent.name, "Kın Chest'e bağlı olmalı.");
            var importer = (ModelImporter)AssetImporter.GetAtPath(Koji3DR2Setup.ModelPath);
            Assert.IsFalse(importer.optimizeGameObjects, "Kemik nesneleri erişilebilir kalmalı (Optimize Game Objects kapalı).");
        }

        [Test]
        public void NineClips_AreHumanoid_WithExpectedLengthsAndLooping()
        {
            foreach (var name in Koji3DR2Setup.Clips)
            {
                var clip = Koji3DR2Setup.Clip(name);
                Assert.IsNotNull(clip, name);
                Assert.IsTrue(clip.humanMotion, $"{name} Humanoid olmalı.");
                Assert.AreEqual(ExpectedLength[name], clip.length, 0.5f / 24f, name);
                Assert.AreEqual(Koji3DR2Setup.LoopClips.Contains(name), clip.isLooping, $"{name} döngü ayarı");
                Debug.Log($"[KOJI3D-TEST] Klip {name}: {clip.length:F3} sn, {clip.length * 24f:F0} kare @24, döngü {clip.isLooping}");
            }
        }

        [Test]
        public void Clips_DoNotAnimateSpringBones_OrScabbard()
        {
            var forbidden = new[] { "Hair_", "BandTail", "Scabbard" };
            foreach (var name in Koji3DR2Setup.Clips)
            {
                var clip = Koji3DR2Setup.Clip(name);
                var bad = AnimationUtility.GetCurveBindings(clip).Where(b => forbidden.Any(f => b.path.Contains(f))).ToArray();
                Assert.IsEmpty(bad, $"{name}: yay zinciri kemiklerinde eğri olmamalı (yay bileşeninin üzerine yazar): " +
                                    string.Join(", ", bad.Select(b => b.path)));
            }
        }

        [Test]
        public void Controller_MatchesDriverStates_WithoutTransitions()
        {
            var c = AssetDatabase.LoadAssetAtPath<AnimatorController>(Koji3DR2Setup.ControllerPath);
            Assert.IsNotNull(c);
            var sm = c.layers[0].stateMachine;
            Assert.AreEqual(0, sm.anyStateTransitions.Length);
            foreach (KojiAnimState s in System.Enum.GetValues(typeof(KojiAnimState)))
            {
                var st = sm.states.Select(x => x.state).SingleOrDefault(x => x.name == KojiAnimStateResolver.StateName(s));
                Assert.IsNotNull(st, s.ToString());
                Assert.AreEqual(0, st.transitions.Length, s.ToString());
                Assert.AreEqual(Koji3DR2Setup.ClipFor(s), st.motion.name, s.ToString());
                Assert.AreEqual(KojiAnimStateResolver.IsProgressDriven(s), st.timeParameterActive, s.ToString());
            }
            var run = sm.states.Select(x => x.state).Single(x => x.name == "Run");
            Assert.AreEqual(KojiAnimationDriver.RunRateParameter, run.speedParameter);
        }

        // ------------------------------------------------------------------ örnekleme yardımcıları
        sealed class Rig : System.IDisposable
        {
            public readonly GameObject Go;
            public readonly SkinnedMeshRenderer Smr;
            readonly Mesh baked = new Mesh();
            public Rig(GameObject prefab, Avatar avatar)
            {
                Go = Object.Instantiate(prefab);
                var a = Go.GetComponent<Animator>() ?? Go.AddComponent<Animator>();
                a.avatar = avatar; a.applyRootMotion = false; a.Rebind();
                Smr = Go.GetComponentInChildren<SkinnedMeshRenderer>();
            }
            public Dictionary<string, Vector3> Sample(AnimationClip clip, float t)
            {
                clip.SampleAnimation(Go, t);
                return Probes.ToDictionary(p => p, p => Go.transform.InverseTransformPoint(Koji3DVisualFactory.FindDeep(Go.transform, p).position));
            }
            public float LowestVertexY()
            {
                Smr.BakeMesh(baked, true);
                var m = Smr.transform.localToWorldMatrix;
                float min = float.MaxValue;
                foreach (var v in baked.vertices) min = Mathf.Min(min, Go.transform.InverseTransformPoint(m.MultiplyPoint3x4(v)).y);
                return min;
            }
            public void Dispose() { Object.DestroyImmediate(baked); Object.DestroyImmediate(Go); }
        }

        [Test]
        public void Run_LoopIsSeamless()
        {
            var clip = Koji3DR2Setup.Clip("Run");
            using (var rig = new Rig(Model, Koji3DR2Setup.ModelAvatar()))
            {
                float L = clip.length, h = 1f / 24f;
                var a = rig.Sample(clip, 0f); var b = rig.Sample(clip, L);
                float seam = Probes.Max(p => Vector3.Distance(a[p], b[p]));
                // İvme: dikiş (L-h, L|0, h) ile döngü içindeki en büyük ivme karşılaştırılır.
                float Accel(float t0, float t1, float t2)
                {
                    var p0 = rig.Sample(clip, t0); var p1 = rig.Sample(clip, t1); var p2 = rig.Sample(clip, t2);
                    return Probes.Max(p => ((p2[p] - p1[p]) - (p1[p] - p0[p])).magnitude);
                }
                float seamAcc = Accel(L - h, 0f, h);
                float inner = 0f;
                for (int f = 1; f < 24; f++) inner = Mathf.Max(inner, Accel((f - 1) * h, f * h, (f + 1) * h));
                Debug.Log($"[KOJI3D-TEST] Run döngü dikişi: konum farkı {seam:F5}, dikiş ivmesi {seamAcc:F4}, döngü içi en büyük ivme {inner:F4}");
                Assert.Less(seam, 0.002f, "İlk ve son kare aynı poz olmalı.");
                Assert.LessOrEqual(seamAcc, inner * 1.05f + 1e-4f, "Dikişte hız sıçraması olmamalı.");
            }
        }

        [Test]
        public void Clips_KeepFeetOnOrAboveGround_AndModelInPlace()
        {
            using (var rig = new Rig(Model, Koji3DR2Setup.ModelAvatar()))
            {
                foreach (var name in new[] { "Run", "Rise", "Apex", "Fall", "Land", "Flip" })
                {
                    var clip = Koji3DR2Setup.Clip(name);
                    float min = float.MaxValue, maxHipsX = 0f;
                    for (int i = 0; i <= 12; i++)
                    {
                        float t = clip.length * i / 12f;
                        var p = rig.Sample(clip, t);
                        min = Mathf.Min(min, rig.LowestVertexY());
                        maxHipsX = Mathf.Max(maxHipsX, Mathf.Abs(p["Hips"].x));
                    }
                    Debug.Log($"[KOJI3D-TEST] {name}: en alçak köşe y {min:F4}, kalça yanal sapma {maxHipsX:F4}");
                    Assert.GreaterOrEqual(min, -0.01f, $"{name}: ayak zemine gömülmemeli.");
                    Assert.Less(maxHipsX, 0.02f, $"{name}: model yerinde oynamalı (yanal kayma yok).");
                }
                Assert.AreEqual(Vector3.zero, rig.Go.transform.position, "Klipler model kökünü taşımamalı.");
            }
        }

        /// <summary>
        /// Yerde takla kaldırması (KojiRollLift): top pozu ovaldir ve dönerken zemine girer. Bileşen en alt noktayı
        /// dış sınıra yakın yoklama köşelerinden deri ağırlıklarıyla hesaplar. Burada her takla pozunda ve her 2,5°'lik
        /// dönüşte yoklamanın en alt noktası, mesh'in tamamının en alt noktasıyla karşılaştırılır (4 ve 2 kemik etkisi;
        /// Android varsayılan kalitesi 2 kullanır). Yay salınımı dahil gerçek oyun: PlayMode GroundRoll testi.
        /// </summary>
        [Test]
        public void GroundRoll_LiftProbes_MatchFullMeshLowestPoint_AtEveryAngle()
        {
            var data = Koji3DR2Setup.RollData();
            Assert.Greater(data.Points.Length, 50, "Yoklama köşeleri olmalı.");
            Assert.Less(data.Points.Length, 3000, "Yoklama köşesi sayısı karede ucuz kalmalı.");
            Assert.AreEqual(data.Points.Length * KojiRollLift.MaxInfluences, data.InfluenceBone.Length);

            // Model kökte (editörde Humanoid SampleAnimation döndürülmüş ebeveyni hesaba katmaz). Koji düzlemi
            // (yaw -90) ve takla dönüşü, ölçüm çerçevesine konur: çerçeve⁻¹ = Rz(açı) · Ry(yaw).
            var koji = new GameObject("RollLiftProbe");
            var frame = new GameObject("RotatedKojiFrame").transform;
            var go = Object.Instantiate(Model);
            var baked = new Mesh();
            var savedWeights = QualitySettings.skinWeights;
            try
            {
                var animator = go.GetComponent<Animator>() ?? go.AddComponent<Animator>();
                animator.avatar = Koji3DR2Setup.ModelAvatar(); animator.Rebind();
                var smr = go.GetComponentInChildren<SkinnedMeshRenderer>();
                var lift = koji.AddComponent<KojiRollLift>();
                var bones = data.BoneNames.Select(n => Koji3DVisualFactory.FindDeep(go.transform, n)).ToArray();
                lift.Configure(null, null, bones, data.Bindposes, data.Points, data.InfluenceBone, data.InfluenceWeight);

                foreach (var (influences, setting) in new[] { (4, SkinWeights.FourBones), (2, SkinWeights.TwoBones) })
                {
                    QualitySettings.skinWeights = setting;
                    float worst = 0f;
                    foreach (var (clip, t) in Koji3DR2Setup.RollPoseSamples())
                    {
                        clip.SampleAnimation(go, t);
                        smr.BakeMesh(baked, true);
                        var m = smr.transform.localToWorldMatrix;
                        var world = baked.vertices.Select(v => m.MultiplyPoint3x4(v)).ToArray();
                        for (float deg = 0f; deg < 360f; deg += 2.5f)
                        {
                            frame.rotation = Quaternion.Euler(0f, -Koji3DVisualFactory.FacingYaw, 0f) * Quaternion.Euler(0f, 0f, -deg);
                            float full = float.MaxValue;
                            foreach (var w in world) full = Mathf.Min(full, frame.InverseTransformPoint(w).y);
                            float probe = lift.LowestY(frame, influences);
                            worst = Mathf.Max(worst, Mathf.Abs(probe - full));
                        }
                    }
                    Debug.Log($"[KOJI3D-TEST] Takla yoklaması ({influences} kemik etkisi): {data.Points.Length} köşe / " +
                              $"{data.BoneNames.Length} kemik; tüm pozlarda ve açılarda mesh en alt noktasından en büyük fark {worst:F5}");
                    Assert.Less(worst, 0.002f, $"{influences} kemik etkisi: yoklama, mesh'in en alt noktasını vermeli.");
                }
            }
            finally
            {
                QualitySettings.skinWeights = savedWeights;
                Object.DestroyImmediate(baked);
                Object.DestroyImmediate(frame.gameObject);
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(koji);
            }
        }

        [Test]
        public void Humanoid_MatchesGenericPlayback_ForAllClips()
        {
            var generic = AssetDatabase.LoadAssetAtPath<GameObject>(Koji3DR1Probe.GenericPath);
            var genAvatar = AssetDatabase.LoadAllAssetsAtPath(Koji3DR1Probe.GenericPath).OfType<Avatar>().First();
            var genClips = AssetDatabase.LoadAllAssetsAtPath(Koji3DR2Setup.GenericAnimPath).OfType<AnimationClip>()
                .Where(c => !c.name.StartsWith("__preview")).ToArray();
            Assert.IsNotEmpty(genClips, "Generic karşılaştırma kopyası yok: " + Koji3DR2Setup.GenericAnimPath);
            float worst = 0f;
            using (var hum = new Rig(Model, Koji3DR2Setup.ModelAvatar()))
            using (var gen = new Rig(generic, genAvatar))
            {
                foreach (var name in Koji3DR2Setup.Clips)
                {
                    var ch = Koji3DR2Setup.Clip(name);
                    var cg = genClips.First(c => c.name.EndsWith("|" + name) || c.name == name);
                    float e = 0f;
                    for (int i = 0; i <= 8; i++)
                    {
                        float t = ch.length * i / 8f;
                        var a = hum.Sample(ch, t); var b = gen.Sample(cg, t);
                        e = Mathf.Max(e, Probes.Max(p => Vector3.Distance(a[p], b[p])));
                    }
                    Debug.Log($"[KOJI3D-TEST] Humanoid - Generic ({name}): en büyük kemik farkı {e:F4} birim");
                    worst = Mathf.Max(worst, e);
                }
            }
            Assert.Less(worst, 0.01f, "Humanoid oynatma Blender pozundan (Generic) 1 cm'den fazla sapmamalı.");
        }
    }
}
