using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using KojiKaze.Gameplay;
using KojiKaze.Player;
using KojiKaze.Player.Abilities;
using KojiKaze.Player.Input;
using KojiKaze.Presentation;
using KojiKaze.Presentation.Koji3D;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace KojiKaze.Tests.Koji3D
{
    /// <summary>
    /// R2 — Koji 3D test sahnesinde (Faz 03 parkuru + 3D görsel) oynanış eşlemesi, fizik ayrımı ve yay zinciri.
    /// Sahne Koji3DR2Setup ile kurulur; Game.unity kullanılmaz.
    /// </summary>
    public sealed class Koji3DR2PlayModeTests
    {
        const string ScenePath = "Assets/Scenes/Tests/Koji3DR2Test.unity";
        const string SceneName = "Koji3DR2Test";

        [DefaultExecutionOrder(-150)]
        sealed class IntentInjector : MonoBehaviour
        {
            public KojiController koji;
            public IntentType? pending;
            public int injectedFrame = -1;
            void Update()
            {
                if (!pending.HasValue) return;
                koji.InjectIntent(new InputIntent(pending.Value, Time.unscaledTime));
                pending = null;
                injectedFrame = Time.frameCount;
            }
        }

        public struct Rec
        {
            public int frame;
            public KojiAnimState anim;
            public int stateHash;
            public float progressParam;
            public KojiState state;
            public bool flipping;
            public float flipProgress;
            public RollPhase rollPhase;
            public float rollProgress;
            public Vector3 kojiPos;
            public Vector3 modelLocalPos;
            public Quaternion modelLocalRot;
            public float spinZ, squashY, lowestY;
            public float hairMax, bandMax;
            public Quaternion hair0;
            public float normalizedTime;
        }

        /// <summary>Animator, sürücü ve yay zincirlerinden sonra kaydeder.</summary>
        [DefaultExecutionOrder(1000)]
        sealed class FrameRecorder : MonoBehaviour
        {
            public KojiController koji;
            public KojiAnimationDriver driver;
            public Transform model;
            public Transform spin;
            public List<KojiSpringChain> hair, bands;
            public bool measureLowest;
            public SkinnedMeshRenderer smr;
            Mesh baked;
            void OnDestroy() { if (baked != null) Destroy(baked); }
            float LowestY()
            {
                if (!measureLowest || smr == null) return float.NaN;
                if (baked == null) baked = new Mesh();
                smr.BakeMesh(baked, true);
                var m = smr.transform.localToWorldMatrix;
                float min = float.MaxValue;
                foreach (var v in baked.vertices) min = Mathf.Min(min, koji.transform.InverseTransformPoint(m.MultiplyPoint3x4(v)).y);
                return min;
            }
            public readonly List<Rec> log = new List<Rec>();
            void LateUpdate()
            {
                if (koji == null || !koji.IsInitialized) return;
                var a = driver.Animator;
                var info = a.GetCurrentAnimatorStateInfo(0);
                log.Add(new Rec
                {
                    frame = Time.frameCount,
                    anim = driver.CurrentState,
                    stateHash = info.shortNameHash,
                    normalizedTime = info.normalizedTime,
                    progressParam = a.GetFloat(KojiAnimationDriver.ProgressParameter),
                    state = koji.State,
                    flipping = koji.Flip.IsFlipping,
                    flipProgress = koji.Flip.Progress,
                    rollPhase = koji.Roll.Phase,
                    rollProgress = koji.Roll.PhaseProgress,
                    kojiPos = koji.transform.position,
                    modelLocalPos = model.localPosition,
                    modelLocalRot = model.localRotation,
                    spinZ = Mathf.DeltaAngle(0f, spin.localEulerAngles.z),
                    squashY = spin.parent.localPosition.y,
                    lowestY = LowestY(),
                    hairMax = hair.Max(h => h.TipDeflection()),
                    bandMax = bands.Max(h => h.TipDeflection()),
                    hair0 = hair[0].Bones[hair[0].Bones.Length - 1].localRotation,
                });
            }
            public Rec At(int frame)
            {
                foreach (var e in log) if (e.frame == frame) return e;
                Assert.Fail($"Kare {frame} kaydedilmedi.");
                return default;
            }
        }

        LevelFlow flow;
        KojiController koji;
        KojiAnimationDriver driver;
        Transform model;
        List<KojiSpringChain> hair, bands;
        IntentInjector injector;
        FrameRecorder recorder;
        GameObject helpers;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Time.captureDeltaTime = 1f / 60f;
            Time.timeScale = 1f;
            yield return Load();
        }

        IEnumerator Load()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath,
                new LoadSceneParameters(LoadSceneMode.Additive));
#else
            Assert.Ignore("Yalnızca Editor'da çalışır.");
            yield break;
#endif
            var scene = SceneManager.GetSceneByName(SceneName);
            Assert.IsTrue(scene.isLoaded, "R2 test sahnesi yüklenmeli (önce Koji3DR2Setup).");
            SceneManager.SetActiveScene(scene);
            yield return null;
            flow = scene.GetRootGameObjects().Select(r => r.GetComponentInChildren<LevelFlow>(true)).First(f => f != null);
            koji = flow.Koji;
            var root = koji.transform.Find(Koji3DVisualFactory.RootName);
            Assert.IsNotNull(root, "3D görsel kökü yok.");
            driver = root.GetComponent<KojiAnimationDriver>();
            model = driver.Animator.transform;
            var springs = model.GetComponentsInChildren<KojiSpringChain>();
            hair = springs.Where(s => s.Bones[0].name.StartsWith("Hair_")).ToList();
            bands = springs.Where(s => s.Bones[0].name.StartsWith("BandTail")).ToList();

            helpers = new GameObject("TestHelpers");
            SceneManager.MoveGameObjectToScene(helpers, scene);
            injector = helpers.AddComponent<IntentInjector>();
            injector.koji = koji;
            recorder = helpers.AddComponent<FrameRecorder>();
            recorder.koji = koji; recorder.driver = driver; recorder.model = model;
            recorder.spin = root.Find("Squash/Spin"); recorder.hair = hair; recorder.bands = bands;
            recorder.smr = model.GetComponentInChildren<SkinnedMeshRenderer>();
        }

        IEnumerator Unload()
        {
            if (helpers != null) Object.Destroy(helpers);
            var scene = SceneManager.GetSceneByName(SceneName);
            if (scene.isLoaded) yield return SceneManager.UnloadSceneAsync(scene);
            flow = null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            yield return Unload();
            Time.captureDeltaTime = 0f;
        }

        IEnumerator WaitUntilRunning()
        {
            for (int i = 0; i < 240; i++)
            {
                if (koji.IsInitialized && koji.State == KojiState.Running && driver.CurrentState == KojiAnimState.Run) yield break;
                yield return null;
            }
            Assert.Fail("Koji koşu durumuna geçmedi.");
        }

        IEnumerator Inject(IntentType type)
        {
            injector.pending = type;
            yield return null;
            yield return null;
        }

        IEnumerator Frames(int n) { for (int i = 0; i < n; i++) yield return null; }

        static List<KojiAnimState> Sequence(IEnumerable<Rec> recs)
        {
            var seq = new List<KojiAnimState>();
            foreach (var r in recs) if (seq.Count == 0 || seq[seq.Count - 1] != r.anim) seq.Add(r.anim);
            return seq;
        }

        // ------------------------------------------------------------------ Sahne

        [UnityTest]
        public IEnumerator Scene_Has3DHumanoidVisual_WithSpringChains_AndAccessibleCustomBones()
        {
            var a = driver.Animator;
            Assert.IsNotNull(a.avatar); Assert.IsTrue(a.avatar.isHuman);
            Assert.IsFalse(a.applyRootMotion, "Kök hareketi kapalı olmalı (dünya konumunu fizik belirler).");
            Assert.AreEqual(AnimatorUpdateMode.Normal, a.updateMode, "Ölçekli zaman: duraklatmada animasyon durmalı.");
            Assert.AreEqual(3, hair.Count); Assert.AreEqual(2, bands.Count);
            foreach (var n in new[] { "Scabbard", "Hair_Top_2", "BandTail.R_3", "Head", "Chest" })
                Assert.IsNotNull(Koji3DVisualFactory.FindDeep(model, n), n);
            Assert.AreEqual(a.GetBoneTransform(HumanBodyBones.Head), Koji3DVisualFactory.FindDeep(model, "Head"));
            Assert.AreEqual(a.GetBoneTransform(HumanBodyBones.Chest), Koji3DVisualFactory.FindDeep(model, "Scabbard").parent,
                "Kın Humanoid Chest kemiğine bağlı kalmalı.");
            var smr = model.GetComponentInChildren<SkinnedMeshRenderer>();
            Assert.AreEqual("Universal Render Pipeline/Unlit", smr.sharedMaterial.shader.name);
            Assert.IsFalse(koji.transform.Find("Visual").gameObject.activeSelf, "Kutu görseli gizli olmalı.");
            yield return null;
        }

        // ------------------------------------------------------------------ Durum eşlemesi

        [UnityTest]
        public IEnumerator Run_UsesRunState_AtGameplayCadence()
        {
            yield return WaitUntilRunning();
            int start = Time.frameCount;
            yield return Frames(60);
            var recs = recorder.log.Where(r => r.frame > start).ToList();
            Assert.IsTrue(recs.All(r => r.anim == KojiAnimState.Run));
            float cycles = recs[recs.Count - 1].normalizedTime - recs[0].normalizedTime;
            float expected = driver.Animator.GetFloat(KojiAnimationDriver.RunRateParameter) * (recs.Count - 1) / 60f;
            Debug.Log($"[KOJI3D-TEST] Koşu: 1 sn'de {cycles:F2} döngü (RunRate {driver.Animator.GetFloat(KojiAnimationDriver.RunRateParameter):F2})");
            Assert.AreEqual(expected, cycles, 0.05f, "Koşu döngü hızı RunRate ile eşleşmeli.");
        }

        [UnityTest]
        public IEnumerator Jump_RiseApexFallLand_InOrder_ThenRun()
        {
            yield return WaitUntilRunning();
            yield return Inject(IntentType.Tap);
            int jumpFrame = injector.injectedFrame;
            for (int i = 0; i < 180; i++)
            {
                yield return null;
                if (Time.frameCount > jumpFrame + 5 && koji.State == KojiState.Running && driver.CurrentState == KojiAnimState.Run) break;
            }
            yield return null; // son karenin kaydı (LateUpdate)
            var recs = recorder.log.Where(r => r.frame >= jumpFrame).ToList();
            var seq = Sequence(recs);
            // İniş karesi (fizik vy'yi sıfırlar, controller yere değmeyi bir sonraki Update'te görür):
            // sürücü Fall → Apex geri dönüşünü engeller. Sızıntı olmamalı.
            int blip = 0;
            for (int i = 1; i < recs.Count; i++)
                if (recs[i].anim == KojiAnimState.Apex && recs.Take(i).Any(r => r.anim == KojiAnimState.Fall)) blip++;
            Debug.Log("[KOJI3D-TEST] Zıplama dizisi: " + string.Join(" → ", seq) +
                      $" ({recs.Count(r => r.anim == KojiAnimState.Rise)} Rise, {recs.Count(r => r.anim == KojiAnimState.Apex) - blip} Apex, " +
                      $"{recs.Count(r => r.anim == KojiAnimState.Fall)} Fall, {recs.Count(r => r.anim == KojiAnimState.Land)} Land kare; iniş öncesi Apex sızıntısı {blip} kare)");
            Assert.AreEqual(0, blip, "İniş anında Fall → Apex geri dönüşü olmamalı.");
            CollectionAssert.AreEqual(new[] { KojiAnimState.Rise, KojiAnimState.Apex, KojiAnimState.Fall, KojiAnimState.Land, KojiAnimState.Run }, seq);
            foreach (var r in recs)
                Assert.AreEqual(KojiAnimationDriver.StateId(r.anim), r.stateHash, $"Kare {r.frame}: Animator durumu sürücüyle aynı olmalı.");
            // Land, Progress parametresi ile (0→1) ilerler.
            var land = recs.Where(r => r.anim == KojiAnimState.Land).ToList();
            for (int i = 1; i < land.Count; i++) Assert.GreaterOrEqual(land[i].progressParam, land[i - 1].progressParam);
        }

        [UnityTest]
        public IEnumerator GroundRoll_PhasesInSync_WithGameplay()
        {
            yield return WaitUntilRunning();
            var rollLift = driver.GetComponent<KojiRollLift>();
            Assert.IsNotNull(rollLift, "3D görselde takla kaldırma bileşeni olmalı.");
            Assert.Greater(rollLift.PointCount, 0, "Kaldırma yoklama köşeleri kurulumda doldurulmalı.");
            recorder.measureLowest = true;
            yield return Inject(IntentType.SwipeDown);
            int f0 = injector.injectedFrame;
            for (int i = 0; i < 120 && !(koji.State == KojiState.Running && Time.frameCount > f0 + 5); i++) yield return null;
            yield return Frames(2);
            var recs = recorder.log.Where(r => r.frame >= f0).ToList();
            var seq = Sequence(recs);
            Debug.Log("[KOJI3D-TEST] Yerde takla dizisi: " + string.Join(" → ", seq) + " | kare: Start " +
                      recs.Count(r => r.anim == KojiAnimState.RollStart) + ", Active " + recs.Count(r => r.anim == KojiAnimState.RollActive) +
                      ", End " + recs.Count(r => r.anim == KojiAnimState.RollEnd));
            CollectionAssert.AreEqual(new[] { KojiAnimState.RollStart, KojiAnimState.RollActive, KojiAnimState.RollEnd, KojiAnimState.Run }, seq);
            foreach (var r in recs)
            {
                var expected = r.rollPhase == RollPhase.Start ? KojiAnimState.RollStart
                    : r.rollPhase == RollPhase.Active ? KojiAnimState.RollActive
                    : r.rollPhase == RollPhase.End ? KojiAnimState.RollEnd : KojiAnimState.Run;
                Assert.AreEqual(expected, r.anim, $"Kare {r.frame}: animasyon evresi oynanış evresiyle aynı karede olmalı.");
                if (r.anim == KojiAnimState.RollStart || r.anim == KojiAnimState.RollEnd)
                    Assert.AreEqual(r.rollProgress, r.progressParam, 1e-4f, $"Kare {r.frame}: poz ilerlemesi oynanışla aynı olmalı.");
                // Top pozu zemine girmesin diye yalnızca görsel kaldırma (R2 §6/2): evreyle aynı karede karışır.
                if (r.state != KojiState.Rolling)
                    Assert.AreEqual(0f, r.squashY, 1e-6f, $"Kare {r.frame}: takla dışında görsel kaldırma olmamalı.");
            }
            Assert.AreEqual(0f, recs.Last().squashY, 1e-6f, "Takla bitince görsel kaldırma sıfırlanmalı.");
            // Gerçek mesh (yay salınımı dahil): takla boyunca top zemine girmez; kaldırılan karelerde tam zemine değer.
            var rolling = recs.Where(r => r.state == KojiState.Rolling).ToList();
            var lifted = rolling.Where(r => r.squashY > 1e-4f).ToList();
            float sink = rolling.Min(r => r.lowestY);
            float floatUp = lifted.Count > 0 ? lifted.Max(r => r.lowestY) : 0f;
            Debug.Log($"[KOJI3D-TEST] Takla topu (mesh): {rolling.Count} takla karesi ({lifted.Count} kaldırılmış), " +
                      $"en alt nokta {sink:F4}..{rolling.Max(r => r.lowestY):F4}, kaldırılmış karelerde en yüksek {floatUp:F4}, " +
                      $"kaldırma {rolling.Min(r => r.squashY):F3}..{rolling.Max(r => r.squashY):F3}");
            Assert.Greater(lifted.Count, 10, "Takla sırasında kaldırma uygulanmalı.");
            Assert.GreaterOrEqual(sink, -0.005f, "Takla topu zemine girmemeli.");
            Assert.LessOrEqual(floatUp, 0.005f, "Kaldırılan karelerde top havada kalmamalı.");
        }

        [UnityTest]
        public IEnumerator Flip_MatchesGameplayDuration_AndFullTurn()
        {
            yield return WaitUntilRunning();
            yield return Inject(IntentType.Tap);
            yield return Frames(6);
            yield return Inject(IntentType.Tap);
            int f0 = injector.injectedFrame;
            for (int i = 0; i < 60 && (koji.Flip.IsFlipping || Time.frameCount <= f0 + 1); i++) yield return null;
            yield return Frames(2);
            var flipRecs = recorder.log.Where(r => r.frame >= f0 && r.flipping).ToList();
            Assert.IsNotEmpty(flipRecs, "Takla başlamadı.");
            foreach (var r in flipRecs)
            {
                Assert.AreEqual(KojiAnimState.Flip, r.anim, $"Kare {r.frame}");
                Assert.AreEqual(r.flipProgress, r.progressParam, 1e-4f, $"Kare {r.frame}: Flip pozu oynanış ilerlemesini izlemeli.");
            }
            float seconds = flipRecs.Count / 60f;
            float minSpin = flipRecs.Min(r => r.spinZ), maxSpin = flipRecs.Max(r => r.spinZ);
            var after = recorder.log.First(r => r.frame > flipRecs[flipRecs.Count - 1].frame);
            Debug.Log($"[KOJI3D-TEST] Takla: {flipRecs.Count} kare = {seconds:F3} sn (ayar {koji.Movement.flipDuration:F2} sn), " +
                      $"dönüş aralığı {minSpin:F0}..{maxSpin:F0}°, sonrası {after.anim} / {after.spinZ:F1}°");
            Assert.AreEqual(koji.Movement.flipDuration, seconds, 1.5f / 60f, "Takla süresi oynanışla aynı olmalı.");
            Assert.AreNotEqual(KojiAnimState.Flip, after.anim, "Takla bitince Flip durumundan çıkılmalı.");
            Assert.AreEqual(0f, after.spinZ, 0.5f, "Takla sonunda dönüş sıfırlanmalı.");
        }

        // ------------------------------------------------------------------ Fizik ayrımı

        [UnityTest]
        public IEnumerator Animations_DoNotMoveModel_OrPhysics()
        {
            // Bu testte her kare tam 1 fizik adımı: iki sahne yüklemesi arasında FixedUpdate evresi farkı ortadan kalkar.
            float fixedBefore = Time.fixedDeltaTime;
            Time.fixedDeltaTime = 1f / 60f;
            try
            {
            var visualRoot = koji.transform.Find(Koji3DVisualFactory.RootName);
            Assert.IsEmpty(visualRoot.GetComponentsInChildren<Collider2D>(true), "3D görselde 2D çarpışma alanı olmamalı.");
            Assert.IsEmpty(visualRoot.GetComponentsInChildren<Rigidbody2D>(true));
            Assert.IsEmpty(visualRoot.GetComponentsInChildren<Collider>(true));
            Assert.IsEmpty(visualRoot.GetComponentsInChildren<Rigidbody>(true));
            yield return AlignStart();
            recorder.log.Clear();
            var trace = new List<Vector3>();
            yield return ScriptedRun(trace);
            var recs = recorder.log.ToList();
            foreach (var r in recs)
            {
                Assert.Less(r.modelLocalPos.magnitude, 1e-4f, $"Kare {r.frame}: model kökü yerinde kalmalı.");
                Assert.Less(Quaternion.Angle(r.modelLocalRot, Quaternion.Euler(0f, Koji3DVisualFactory.FacingYaw, 0f)), 0.01f);
            }

            // Aynı girdi dizisi 3D görsel kapalıyken: Koji'nin konumları birebir aynı olmalı.
            yield return Unload();
            yield return Load();
            koji.transform.Find(Koji3DVisualFactory.RootName).gameObject.SetActive(false);
            recorder.enabled = false;
            yield return AlignStart();
            var bare = new List<Vector3>();
            yield return ScriptedRun(bare);
            Assert.AreEqual(trace.Count, bare.Count);
            float worst = 0f; int first = -1;
            for (int i = 0; i < trace.Count; i++)
            {
                float d = Vector3.Distance(trace[i], bare[i]);
                if (d > 1e-5f && first < 0) first = i;
                worst = Mathf.Max(worst, d);
            }
            Debug.Log($"[KOJI3D-TEST] Fizik izi 3D görselli/görselsiz: {trace.Count} kare, en büyük fark {worst:E2}" +
                      (first >= 0 ? $", ilk ayrışma kare {first}: {trace[first]} / {bare[first]}" : ""));
            Assert.Less(worst, 1e-5f, "3D görsel fiziği etkilememeli.");
            }
            finally { Time.fixedDeltaTime = fixedBefore; }
        }

        /// <summary>
        /// İki çalıştırmayı aynı fizik adımında başlatır: Koji'nin doğma noktasından 1,5 birim ilerisini ilk geçtiği kare.
        /// (Additive sahne yüklemesi farklı kare sayısında tamamlanabilir; kare sayısıyla hizalama güvenilir değildir.)
        /// </summary>
        IEnumerator AlignStart()
        {
            float x0 = KojiKaze.Gameplay.Prototype.GrayboxTestLevel.SpawnPoint.x;
            for (int i = 0; i < 300; i++)
            {
                if (koji.IsInitialized && koji.State == KojiState.Running && koji.transform.position.x >= x0 + 1.5f) yield break;
                yield return null;
            }
            Assert.Fail("Koji koşmaya başlamadı.");
        }

        IEnumerator ScriptedRun(List<Vector3> trace)
        {
            for (int i = 0; i < 150; i++)
            {
                if (i == 10 || i == 18 || i == 90) injector.pending = IntentType.Tap;
                if (i == 60) injector.pending = IntentType.SwipeDown;
                yield return null;
                trace.Add(koji.transform.position);
            }
        }

        // ------------------------------------------------------------------ Yay zinciri

        [UnityTest]
        public IEnumerator Springs_StayWithinLimits_WithoutJitter()
        {
            yield return WaitUntilRunning();
            int f0 = Time.frameCount;
            var trace = new List<Vector3>();
            yield return ScriptedRun(trace);
            var recs = recorder.log.Where(r => r.frame > f0).ToList();
            float hairMax = recs.Max(r => r.hairMax), bandMax = recs.Max(r => r.bandMax);
            float worstStep = 0f; string worstAt = "";
            for (int i = 1; i < recs.Count; i++)
            {
                float st = Quaternion.Angle(recs[i].hair0, recs[i - 1].hair0);
                if (st > worstStep) { worstStep = st; worstAt = $"{recs[i].anim}/{recs[i].state}"; }
            }
            // Titreşim: işaret değiştiren ardışık açı farkı sayısı (salınım) — kısa sürede çok fazlaysa titreşim vardır.
            int reversals = 0;
            for (int i = 2; i < recs.Count; i++)
            {
                float d1 = recs[i - 1].hairMax - recs[i - 2].hairMax, d2 = recs[i].hairMax - recs[i - 1].hairMax;
                if (d1 * d2 < 0f && Mathf.Abs(d1) > 0.2f && Mathf.Abs(d2) > 0.2f) reversals++;
            }
            Debug.Log($"[KOJI3D-TEST] Yay: saç en büyük {hairMax:F2}°, bant en büyük {bandMax:F2}°, saç uç kare adımı en büyük " +
                      $"{worstStep:F2}° ({worstAt}), belirgin yön değişimi {reversals} / {recs.Count} kare");
            Assert.LessOrEqual(hairMax, 10.05f, "Saç 10°'yi aşmamalı.");
            Assert.LessOrEqual(bandMax, 36.05f, "Bant ucu sınırı aşmamalı.");
            Assert.Less(worstStep, 5f, "Saç bir karede 5°'den fazla sıçramamalı (titreşim).");
            Assert.Less(reversals, recs.Count / 6, "Sürekli yön değiştiren titreşim olmamalı.");
            Assert.IsTrue(recs.All(r => !float.IsNaN(r.hairMax) && !float.IsNaN(r.bandMax)));
        }

        [UnityTest]
        public IEnumerator TimeScaleZero_FreezesAnimationSpringsAndPhysics()
        {
            yield return WaitUntilRunning();
            yield return Inject(IntentType.Tap); // havada, zincirler hareket halinde
            yield return Frames(4);
            Time.timeScale = 0f;
            yield return Frames(2);
            var a = recorder.log[recorder.log.Count - 1];
            yield return Frames(20);
            var b = recorder.log[recorder.log.Count - 1];
            Time.timeScale = 1f;
            Debug.Log($"[KOJI3D-TEST] Duraklatma: 20 karede Koji {Vector3.Distance(a.kojiPos, b.kojiPos):E1}, " +
                      $"saç {Quaternion.Angle(a.hair0, b.hair0):F4}°, poz zamanı {b.normalizedTime - a.normalizedTime:F4}");
            Assert.AreEqual(a.kojiPos, b.kojiPos, "Fizik durmalı.");
            Assert.AreEqual(a.normalizedTime, b.normalizedTime, 1e-6f, "Animasyon durmalı.");
            Assert.Less(Quaternion.Angle(a.hair0, b.hair0), 0.001f, "Saç zinciri durmalı.");
            Assert.Less(Mathf.Abs(a.bandMax - b.bandMax), 0.001f, "Bant zinciri durmalı.");
            Assert.AreEqual(a.anim, b.anim);
            yield return Frames(5);
            var c = recorder.log[recorder.log.Count - 1];
            Assert.AreNotEqual(b.kojiPos, c.kojiPos, "Devam edince fizik sürmeli.");
        }

        [UnityTest]
        public IEnumerator HitStop_FreezesBriefly_ThenResumesWithoutSpringKick()
        {
            yield return WaitUntilRunning();
            var overlay = Object.FindAnyObjectByType<Koji3DTestOverlay>();
            Assert.IsNotNull(overlay);
            yield return Frames(10);
            float before = recorder.log.Skip(recorder.log.Count - 10).Max(r => r.hairMax);
            overlay.HitStop();
            int f0 = Time.frameCount;
            yield return Frames(3);
            var frozen = recorder.log[recorder.log.Count - 1];
            Assert.AreEqual(0f, Time.timeScale);
            int frozenFrames = 0;
            for (int i = 0; i < 30 && overlay.HitStopActive; i++) { frozenFrames++; yield return null; }
            Assert.IsFalse(overlay.HitStopActive, "Hit-stop bitmeli.");
            Assert.AreEqual(1f, Time.timeScale);
            yield return Frames(20);
            var after = recorder.log.Where(r => r.frame > Time.frameCount - 20).ToList();
            float kick = after.Max(r => r.hairMax);
            Debug.Log($"[KOJI3D-TEST] Hit-stop: ~{frozenFrames + 3} kare donma, öncesi saç {before:F2}°, sonrası en büyük {kick:F2}°");
            Assert.LessOrEqual(kick, 10.05f);
            Assert.Less(kick, before + 4f, "Hit-stop sonrası zincirde ani tepme olmamalı (birikmiş zaman yok).");
            Assert.AreEqual(KojiState.Running, koji.State);
        }

        // ------------------------------------------------------------------ Performans (Editor ölçümü)

        [UnityTest]
        public IEnumerator Performance_SpringCost_AndMeshBudget()
        {
            yield return WaitUntilRunning();
            float spring = 0f, springWorst = 0f; int n = 0;
            var trace = new List<Vector3>();
            for (int i = 0; i < 2; i++)
            {
                trace.Clear();
                yield return ScriptedRun(trace);
            }
            for (int i = 0; i < 120; i++)
            {
                yield return null;
                spring += KojiSpringChain.LastFrameCostMs; springWorst = Mathf.Max(springWorst, KojiSpringChain.LastFrameCostMs); n++;
            }
            var smr = model.GetComponentInChildren<SkinnedMeshRenderer>();
            var mesh = smr.sharedMesh;
            long idx = 0; for (int i = 0; i < mesh.subMeshCount; i++) idx += mesh.GetIndexCount(i);
            long tris = idx / 3;
            Debug.Log($"[KOJI3D-TEST] Performans (Editor CPU): yay zincirleri ort. {spring / n:F3} ms/kare, en kötü {springWorst:F3} ms; " +
                      $"mesh {mesh.vertexCount} köşe, {tris} üçgen, {smr.bones.Length} kemik, {smr.sharedMaterials.Length} materyal, " +
                      $"en fazla {smr.quality} etki");
            // Takla kaldırması: yalnızca takla sırasında, kare başına bir kez.
            var rollLift = driver.GetComponent<KojiRollLift>();
            int influences = KojiRollLift.ActiveInfluences();
            var watch = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i < 200; i++) rollLift.LowestY(koji.transform, influences);
            watch.Stop();
            float liftMs = (float)watch.Elapsed.TotalMilliseconds / 200f;
            Debug.Log($"[KOJI3D-TEST] Takla kaldırması (Editor CPU): {liftMs:F3} ms/kare ({rollLift.PointCount} yoklama köşesi, {influences} kemik etkisi; yalnızca taklada)");
            Assert.Less(liftMs, 0.25f, "Takla kaldırması kare başına 0,25 ms'yi aşmamalı (Editor).");
            Assert.Less(spring / n, 0.25f, "5 yay zinciri kare başına 0,25 ms'yi aşmamalı (Editor).");
            Assert.AreEqual(1, smr.sharedMaterials.Length, "Tek materyal = tek çizim çağrısı.");
        }

        // ------------------------------------------------------------------ Görsel kayıt (elle çalıştırılır)

        [UnityTest, Explicit("Ekran görüntüsü üretir: -testFilter ile çalıştırın.")]
        public IEnumerator Capture_Screenshots()
        {
            string dir = Path.Combine(Application.dataPath, "../Logs/Koji3D/R2Screens");
            Directory.CreateDirectory(dir);
            var cam = Camera.main;
            yield return WaitUntilRunning();
            yield return Frames(7);
            Shot(cam, dir, "01_run_a"); yield return Frames(4); Shot(cam, dir, "02_run_b");
            yield return Inject(IntentType.Tap); yield return Frames(4); Shot(cam, dir, "03_rise");
            for (int i = 0; i < 60 && driver.CurrentState != KojiAnimState.Apex; i++) yield return null;
            Shot(cam, dir, "04_apex");
            yield return Inject(IntentType.Tap); yield return Frames(8); Shot(cam, dir, "05_flip_mid");
            for (int i = 0; i < 90 && driver.CurrentState != KojiAnimState.Fall; i++) yield return null;
            Shot(cam, dir, "06_fall");
            for (int i = 0; i < 90 && driver.CurrentState != KojiAnimState.Land; i++) yield return null;
            Shot(cam, dir, "07_land");
            for (int i = 0; i < 60 && driver.CurrentState != KojiAnimState.Run; i++) yield return null;
            yield return Frames(10);
            yield return Inject(IntentType.SwipeDown); Shot(cam, dir, "08_roll_start");
            yield return Frames(8); Shot(cam, dir, "09_roll_active");
            for (int i = 0; i < 60 && driver.CurrentState != KojiAnimState.RollEnd; i++) yield return null;
            Shot(cam, dir, "10_roll_end");
        }

        static void Shot(Camera cam, string dir, string name)
        {
            var rt = new RenderTexture(1280, 720, 24);
            var prev = cam.targetTexture;
            cam.targetTexture = rt;
            cam.Render();
            cam.targetTexture = prev;
            RenderTexture.active = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
            Object.Destroy(tex); rt.Release(); Object.Destroy(rt);
        }
    }
}
