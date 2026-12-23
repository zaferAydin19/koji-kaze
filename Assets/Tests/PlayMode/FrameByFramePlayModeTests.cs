using System.Collections;
using System.Collections.Generic;
using KojiKaze.Gameplay;
using KojiKaze.Player;
using KojiKaze.Player.Abilities;
using KojiKaze.Player.Input;
using KojiKaze.Presentation;
using KojiKaze.Presentation.SpriteFrames;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace KojiKaze.Tests
{
    /// <summary>
    /// G2 — kare kare sprite Koji, ayrı test sahnesinde (Assets/Scenes/Tests/FrameByFrameTest.unity; Game.unity değil).
    /// Kurallar: fizik görselden bağımsız, durum değişimi aynı karede, pivot sabit, dönüş karelerde (kodla döndürme yok),
    /// klip hızı/ilerlemesi oyun süreleriyle senkron, zaman ölçeği animasyonu durdurur ama girdiyi kaybettirmez.
    /// </summary>
    public sealed class FrameByFramePlayModeTests
    {
        const string ScenePath = "Assets/Scenes/Tests/FrameByFrameTest.unity";
        const string SceneName = "FrameByFrameTest";
        const string Prefix = SpriteFrameStandard.FramePrefixPlaceholder;
        const float OnePixel = 1f / SpriteFrameStandard.PixelsPerUnit;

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
            public int stateHash;
            public float normalizedTime;
            public string spriteName;
            public Vector2 spritePivot;
            public Vector2 spriteSize;
            public KojiState state;
            public bool flipping;
            public float flipProgress;
            public RollPhase rollPhase;
            public float rollProgress;
            public Vector3 rendererPos;
            public Vector3 kojiPos;
            public float rendererRotZ;
            public float squashY;
            public float vy;
            public bool crouched;
        }

        /// <summary>Animator güncellendikten sonra (aynı karenin sonunda) kaydeder.</summary>
        [DefaultExecutionOrder(1000)]
        sealed class FrameRecorder : MonoBehaviour
        {
            public Animator animator;
            public SpriteRenderer renderer;
            public KojiController koji;
            public Transform squash;
            public readonly List<Rec> log = new List<Rec>();

            void LateUpdate()
            {
                if (animator == null || koji == null || !animator.isActiveAndEnabled) return;
                var info = animator.GetCurrentAnimatorStateInfo(0);
                var s = renderer.sprite;
                log.Add(new Rec
                {
                    frame = Time.frameCount,
                    stateHash = info.shortNameHash,
                    normalizedTime = info.normalizedTime,
                    spriteName = s != null ? s.name : null,
                    spritePivot = s != null ? s.pivot : Vector2.zero,
                    spriteSize = s != null ? s.rect.size : Vector2.zero,
                    state = koji.State,
                    flipping = koji.Flip.IsFlipping,
                    flipProgress = koji.Flip.Progress,
                    rollPhase = koji.Roll.Phase,
                    rollProgress = koji.Roll.PhaseProgress,
                    rendererPos = renderer.transform.position,
                    kojiPos = koji.transform.position,
                    rendererRotZ = Mathf.DeltaAngle(0f, renderer.transform.eulerAngles.z),
                    squashY = squash.localScale.y,
                    vy = koji.Motor.Velocity.y,
                    crouched = koji.Motor.IsCrouched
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
        KojiVisualSwitcher switcher;
        KojiAnimationDriver driver;
        SpriteRenderer spriteRenderer;
        GameObject spriteRoot;
        IntentInjector injector;
        FrameRecorder recorder;
        GameObject helpers;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Time.captureDeltaTime = 1f / 60f;
            Time.timeScale = 1f;
#if UNITY_EDITOR
            var op = UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath,
                new LoadSceneParameters(LoadSceneMode.Additive));
            yield return op;
#else
            Assert.Ignore("Yalnızca Editor'da çalışır.");
#endif
            var scene = SceneManager.GetSceneByName(SceneName);
            Assert.IsTrue(scene.isLoaded, "G2 test sahnesi yüklenmeli (önce G2 kurulumu).");
            SceneManager.SetActiveScene(scene);
            yield return null;

            foreach (var root in scene.GetRootGameObjects())
            {
                if (flow == null) flow = root.GetComponentInChildren<LevelFlow>(true);
            }
            Assert.IsNotNull(flow);
            koji = flow.Koji;
            switcher = koji.GetComponent<KojiVisualSwitcher>();
            Assert.IsNotNull(switcher);
            switcher.SetMode(KojiVisualSwitcher.VisualMode.Sprite);
            spriteRoot = koji.transform.Find(KojiSpriteFactory.RootName).gameObject;
            driver = spriteRoot.GetComponent<KojiAnimationDriver>();
            spriteRenderer = spriteRoot.GetComponentInChildren<SpriteRenderer>(true);

            helpers = new GameObject("TestHelpers");
            SceneManager.MoveGameObjectToScene(helpers, scene);
            injector = helpers.AddComponent<IntentInjector>();
            injector.koji = koji;
            recorder = helpers.AddComponent<FrameRecorder>();
            recorder.koji = koji;
            recorder.animator = driver.Animator;
            recorder.renderer = spriteRenderer;
            recorder.squash = driver.SquashLayer;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            Time.captureDeltaTime = 0f;
            if (helpers != null) Object.Destroy(helpers);
            var scene = SceneManager.GetSceneByName(SceneName);
            if (scene.isLoaded) yield return SceneManager.UnloadSceneAsync(scene);
            flow = null;
        }

        IEnumerator WaitUntilRunning()
        {
            for (int i = 0; i < 240; i++)
            {
                if (koji.State == KojiState.Running && driver.CurrentState == KojiAnimState.Run) yield break;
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

        static int Hash(KojiAnimState s) => KojiAnimationDriver.StateId(s);
        static string Folder(Rec r) => SpriteFrameMath.FolderFromName(r.spriteName, Prefix);
        static int Index(Rec r) => SpriteFrameMath.FrameIndexFromName(r.spriteName);

        // ------------------------------------------------------------------ Kurulum

        [UnityTest]
        public IEnumerator SpriteMode_UsesSingleSpriteRenderer_NoClothChain_NoCodeRotation()
        {
            Assert.AreEqual(KojiVisualSwitcher.VisualMode.Sprite, switcher.Mode);
            Assert.IsTrue(spriteRoot.activeInHierarchy);
            Assert.IsFalse(koji.transform.Find("Visual").gameObject.activeSelf, "Kutu görseli gizli");
            Assert.IsFalse(koji.transform.Find("Presentation").gameObject.activeSelf, "Maket gizli");

            Assert.AreEqual(1, spriteRoot.GetComponentsInChildren<SpriteRenderer>(true).Length, "Tek SpriteRenderer");
            Assert.AreEqual(0, spriteRoot.GetComponentsInChildren<ClothChain>(true).Length, "Sprite Koji'de ClothChain yok");
            Assert.AreEqual(0, spriteRoot.GetComponentsInChildren<LineRenderer>(true).Length);
            Assert.AreEqual(0, spriteRoot.GetComponentsInChildren<Collider2D>(true).Length, "Görselde çarpışma bileşeni yok");
            Assert.AreEqual(0, koji.GetComponentsInChildren<ClothChain>(false).Length, "Sprite modunda çalışan ClothChain yok");
            Assert.IsFalse(driver.CodeRotation);
            Assert.IsFalse(driver.Animator.applyRootMotion);
            Assert.AreEqual(AnimatorUpdateMode.Normal, driver.Animator.updateMode);
            yield return null;
        }

        // ------------------------------------------------------------------ Fizik bağımsızlığı

        [UnityTest]
        public IEnumerator Movement_IsIdentical_InMannequinGrayboxAndSpriteModes()
        {
            var runs = new Dictionary<KojiVisualSwitcher.VisualMode, List<Vector2>>();
            foreach (var mode in new[] { KojiVisualSwitcher.VisualMode.Mannequin, KojiVisualSwitcher.VisualMode.Graybox, KojiVisualSwitcher.VisualMode.Sprite })
            {
                switcher.SetMode(mode);
                var list = new List<Vector2>();
                yield return RecordRun(list);
                runs[mode] = list;
            }
            switcher.SetMode(KojiVisualSwitcher.VisualMode.Sprite);

            var reference = runs[KojiVisualSwitcher.VisualMode.Graybox];
            foreach (var kv in runs)
            {
                Assert.AreEqual(reference.Count, kv.Value.Count, kv.Key.ToString());
                float maxDiff = 0f;
                for (int i = 0; i < reference.Count; i++) maxDiff = Mathf.Max(maxDiff, Vector2.Distance(reference[i], kv.Value[i]));
                Debug.Log($"[KOJI-TEST] {kv.Key} / kutu hareket farkı: en fazla {maxDiff:E2} birim ({reference.Count} fizik adımı)");
                Assert.Less(maxDiff, 1e-4f, kv.Key + ": görsel seçimi hareketi değiştirmemeli");
            }
        }

        IEnumerator RecordRun(List<Vector2> positions)
        {
            flow.Restart();
            yield return new WaitForFixedUpdate();
            for (int step = 0; step < 200; step++)
            {
                if (step == 20 || step == 40 || step == 125)
                    koji.InjectIntent(new InputIntent(IntentType.Tap, Time.unscaledTime));
                if (step == 110) koji.InjectIntent(new InputIntent(IntentType.SwipeDown, Time.unscaledTime));
                yield return new WaitForFixedUpdate();
                positions.Add(koji.Motor.Position);
            }
        }

        // ------------------------------------------------------------------ Aynı kare kuralı

        [UnityTest]
        public IEnumerator StateChanges_HappenInSameFrame_WithNewClipsFirstFrame()
        {
            yield return WaitUntilRunning();

            yield return Inject(IntentType.Tap);
            var jump = recorder.At(injector.injectedFrame);
            Assert.Greater(jump.vy, 0f, "Fiziksel zıplama aynı karede");
            Assert.AreEqual(Hash(KojiAnimState.Rise), jump.stateHash, "Rise aynı karede");
            Assert.AreEqual("Rise", Folder(jump), "Rise karesi aynı karede görünür");
            Assert.AreEqual(0, Index(jump));

            for (int i = 0; i < 8; i++) yield return null;
            yield return Inject(IntentType.Tap);
            var flip = recorder.At(injector.injectedFrame);
            Assert.IsTrue(flip.flipping);
            Assert.AreEqual(Hash(KojiAnimState.Flip), flip.stateHash, "Flip aynı karede");
            Assert.AreEqual("Flip", Folder(flip));

            for (int i = 0; i < 150 && driver.CurrentState != KojiAnimState.Land; i++) yield return null;
            Assert.AreEqual(KojiAnimState.Land, driver.CurrentState);
            yield return null; // test eşyordamı Update'ten sonra, kaydedici LateUpdate'te çalışır
            var land = recorder.At(driver.StateChangedFrame);
            Assert.AreEqual(Hash(KojiAnimState.Land), land.stateHash, "Land aynı karede");
            Assert.AreEqual("Land", Folder(land));

            yield return WaitUntilRunning();
            yield return Inject(IntentType.SwipeDown);
            var roll = recorder.At(injector.injectedFrame);
            Assert.IsTrue(roll.crouched, "Çarpışma alanı aynı karede küçülür");
            Assert.AreEqual(Hash(KojiAnimState.RollStart), roll.stateHash, "RollStart aynı karede");
            Assert.AreEqual("RollStart", Folder(roll));
        }

        // ------------------------------------------------------------------ Pivot ve konum

        [UnityTest]
        public IEnumerator PivotAndPosition_StayFixed_AcrossEveryFrame()
        {
            // Güvenli rota (GrayboxLevelRunTests betiği): başta yerde takla, x=15'te zıplama (Spike_1, x=18) + takla,
            // Low_1'den (x=30) önce kayıt biter.
            flow.Restart();
            yield return WaitUntilRunning();
            recorder.log.Clear();
            int deaths = 0;
            koji.Died += _ => deaths++;
            koji.InjectIntent(new InputIntent(IntentType.SwipeDown, Time.unscaledTime));
            int jumpFrame = -1;
            for (int i = 0; i < 400 && koji.transform.position.x < 26f; i++)
            {
                if (jumpFrame < 0 && koji.transform.position.x >= 15f && koji.State == KojiState.Running)
                {
                    koji.InjectIntent(new InputIntent(IntentType.Tap, Time.unscaledTime));
                    jumpFrame = i;
                }
                if (jumpFrame >= 0 && i == jumpFrame + 12)
                    koji.InjectIntent(new InputIntent(IntentType.Tap, Time.unscaledTime));
                yield return null;
            }
            Assert.AreEqual(0, deaths, "Rota ölümsüz tamamlanmalı");

            var clipsSeen = new HashSet<string>();
            float maxPivotDev = 0f, maxPosDev = 0f, maxRot = 0f;
            foreach (var r in recorder.log)
            {
                clipsSeen.Add(Folder(r));
                maxPivotDev = Mathf.Max(maxPivotDev, (r.spritePivot - SpriteFrameStandard.PivotPixels).magnitude);
                Assert.AreEqual(new Vector2(SpriteFrameStandard.CanvasWidth, SpriteFrameStandard.CanvasHeight), r.spriteSize, r.spriteName);
                maxPosDev = Mathf.Max(maxPosDev, ((Vector2)(r.rendererPos - r.kojiPos)).magnitude);
                maxRot = Mathf.Max(maxRot, Mathf.Abs(r.rendererRotZ));
            }
            Debug.Log($"[KOJI-TEST] {recorder.log.Count} kare, klipler: {string.Join(",", clipsSeen)}; pivot sapması {maxPivotDev:F3} px, " +
                      $"konum sapması {maxPosDev / OnePixel:F3} px, en büyük sprite dönüşü {maxRot:F3}°");
            CollectionAssert.IsSubsetOf(new[] { "Run", "Rise", "Flip", "Land", "RollStart", "RollActive", "RollEnd" }, clipsSeen);
            Assert.LessOrEqual(maxPivotDev, 1f, "Pivot sapması ≤ 1 px");
            Assert.LessOrEqual(maxPosDev, OnePixel, "Sprite Koji'nin konumundan ≤ 1 px");
            Assert.AreEqual(0f, maxRot, 1e-4f, "Sprite kodla döndürülmez (dönüş karelerde)");
            Assert.AreEqual(0f, driver.SpinAngle);
        }

        // ------------------------------------------------------------------ Zamanlama

        [UnityTest]
        public IEnumerator RunRate_ControlsRunClipSpeed()
        {
            var presentation = GetPresentationSettings();
            float originalStride = presentation.runStrideLength;
            try
            {
                foreach (float stride in new[] { originalStride, originalStride * 2f })
                {
                    presentation.runStrideLength = stride;
                    flow.Restart();
                    yield return WaitUntilRunning();
                    for (int i = 0; i < 12; i++) yield return null; // iniş pozu biter
                    recorder.log.Clear();
                    for (int i = 0; i < 90; i++) yield return null;

                    var run = recorder.log.FindAll(r => r.stateHash == Hash(KojiAnimState.Run));
                    Assert.GreaterOrEqual(run.Count, 80);
                    float rate = (run[run.Count - 1].normalizedTime - run[0].normalizedTime) / ((run.Count - 1) / 60f);
                    float expected = koji.Movement.runSpeed / stride;
                    Debug.Log($"[KOJI-TEST] RunRate: adım {stride:F2} → beklenen {expected:F3} döngü/sn, ölçülen {rate:F3}");
                    Assert.AreEqual(expected, rate, expected * 0.01f, "Koşu klibi hızı = RunRate");
                    CheckLoopFrames(run, 8);
                }
            }
            finally
            {
                presentation.runStrideLength = originalStride;
            }
        }

        static void CheckLoopFrames(List<Rec> recs, int frames)
        {
            int checkedFrames = 0;
            foreach (var r in recs)
            {
                float f = (r.normalizedTime - Mathf.Floor(r.normalizedTime)) * frames;
                if (Mathf.Abs(f - Mathf.Round(f)) < 0.01f) continue; // kare sınırında yuvarlama
                Assert.AreEqual(SpriteFrameMath.LoopIndexAt(frames, r.normalizedTime), Index(r), $"{r.spriteName} @ {r.normalizedTime:F4}");
                checkedFrames++;
            }
            Assert.Greater(checkedFrames, recs.Count / 2);
        }

        [UnityTest]
        public IEnumerator FlipFrames_FollowFlipProgress_AndCoverFullTurnInFlipDuration()
        {
            yield return WaitUntilRunning();
            yield return Inject(IntentType.Tap);
            for (int i = 0; i < 8; i++) yield return null;
            recorder.log.Clear();
            yield return Inject(IntentType.Tap);
            for (int i = 0; i < 40; i++) yield return null;

            var keyTimes = SpriteFrameStandard.Find("Flip").KeyTimes();
            var flipRecs = recorder.log.FindAll(r => r.stateHash == Hash(KojiAnimState.Flip));
            Assert.Greater(flipRecs.Count, 10);
            var shown = new HashSet<int>();
            foreach (var r in flipRecs)
            {
                Assert.IsTrue(r.flipping, "Flip klibi yalnızca takla sürerken");
                Assert.AreEqual("Flip", Folder(r));
                int expected = SpriteFrameMath.IndexAt(keyTimes, r.flipProgress);
                bool nearKey = System.Array.Exists(keyTimes, t => Mathf.Abs(t - r.flipProgress) < 1e-3f);
                if (!nearKey) Assert.AreEqual(expected, Index(r), $"ilerleme {r.flipProgress:F3}");
                shown.Add(Index(r));
            }
            float duration = flipRecs.Count / 60f;
            Debug.Log($"[KOJI-TEST] Flip: {flipRecs.Count} kare ({duration:F3} sn, ayar {koji.Movement.flipDuration:F2} sn), gösterilen kareler {string.Join(",", shown)}");
            Assert.AreEqual(8, shown.Count, "Bütün dönüş kareleri takla süresi içinde gösterilir");
            Assert.AreEqual(koji.Movement.flipDuration, duration, 1.5f / 60f, "Flip klibi takla süresiyle senkron");
            var after = recorder.log.Find(r => r.frame > flipRecs[flipRecs.Count - 1].frame);
            Assert.IsFalse(after.flipping);
            Assert.AreNotEqual(Hash(KojiAnimState.Flip), after.stateHash, "Takla bitince Flip klibi biter");
        }

        [UnityTest]
        public IEnumerator GroundRollFrames_FollowPhases_AndRollRateMatchesDistance()
        {
            yield return WaitUntilRunning();
            recorder.log.Clear();
            yield return Inject(IntentType.SwipeDown);
            for (int i = 0; i < 40; i++) yield return null;

            var m = koji.Movement;
            float expectedRate = SpriteFrameMath.RollRate(m.runSpeed, m.RollHeight);
            var start = recorder.log.FindAll(r => r.stateHash == Hash(KojiAnimState.RollStart));
            var active = recorder.log.FindAll(r => r.stateHash == Hash(KojiAnimState.RollActive));
            var end = recorder.log.FindAll(r => r.stateHash == Hash(KojiAnimState.RollEnd));
            Assert.Greater(start.Count, 0); Assert.Greater(active.Count, 10); Assert.Greater(end.Count, 0);

            void CheckProgress(List<Rec> recs, string clip, RollPhase phase)
            {
                var keys = SpriteFrameStandard.Find(clip).KeyTimes();
                foreach (var r in recs)
                {
                    Assert.AreEqual(phase, r.rollPhase);
                    Assert.AreEqual(clip, Folder(r));
                    bool nearKey = System.Array.Exists(keys, t => Mathf.Abs(t - r.rollProgress) < 1e-3f);
                    if (!nearKey) Assert.AreEqual(SpriteFrameMath.IndexAt(keys, r.rollProgress), Index(r), $"{clip} ilerleme {r.rollProgress:F3}");
                }
            }
            CheckProgress(start, "RollStart", RollPhase.Start);
            CheckProgress(end, "RollEnd", RollPhase.End);

            foreach (var r in active) { Assert.AreEqual(RollPhase.Active, r.rollPhase); Assert.AreEqual("RollActive", Folder(r)); }
            float rate = (active[active.Count - 1].normalizedTime - active[0].normalizedTime) / ((active.Count - 1) / 60f);
            float activeSeconds = active.Count / 60f;
            Debug.Log($"[KOJI-TEST] GroundRoll: başlangıç {start.Count}, aktif {active.Count} ({activeSeconds:F3} sn, ayar {m.rollActiveDuration:F2}), " +
                      $"bitiş {end.Count} kare; RollRate beklenen {expectedRate:F3} tur/sn, ölçülen {rate:F3}");
            Assert.AreEqual(expectedRate, rate, expectedRate * 0.01f, "Yuvarlanma döngüsü kat edilen mesafeyle eşleşir");
            Assert.AreEqual(m.rollActiveDuration, activeSeconds, 1.5f / 60f, "RollActive aktif aşama süresiyle senkron");
            CheckLoopFrames(active, 8);
            Assert.AreEqual(0f, driver.SpinAngle, "Kodla yuvarlanma dönüşü yok");
        }

        // ------------------------------------------------------------------ Squash & stretch

        [UnityTest]
        public IEnumerator LandingSquash_OnSingleSprite_KeepsFeetFixed()
        {
            yield return WaitUntilRunning();
            yield return Inject(IntentType.Tap);
            for (int i = 0; i < 120 && koji.State != KojiState.Running; i++) yield return null;
            yield return null;
            var r = recorder.log[recorder.log.Count - 1];
            Assert.That(1f - r.squashY, Is.InRange(0.12f, 0.151f), "İniş karesinde ~%15 sıkışma (destekleyici efekt)");
            Assert.AreEqual(driver.SquashScale.y, r.squashY, 1e-6f);
            Assert.LessOrEqual(((Vector2)(r.rendererPos - r.kojiPos)).magnitude, OnePixel, "Ayaklar yerinde (pivot ayak ortası)");
            for (int i = 0; i < 12; i++) yield return null;
            Assert.AreEqual(1f, driver.SquashLayer.localScale.y, 1e-4f);
        }

        // ------------------------------------------------------------------ Hit-stop / zaman ölçeği

        [UnityTest]
        public IEnumerator TimeScaleZero_FreezesAnimationAndPhysics_InputIsNotLost()
        {
            yield return WaitUntilRunning();
            for (int i = 0; i < 15; i++) yield return null;
            int jumpedFrame = -1;
            koji.Jumped += () => jumpedFrame = Time.frameCount;

            Time.timeScale = 0f;
            yield return null;
            recorder.log.Clear();
            for (int i = 0; i < 10; i++) yield return null;
            var frozen = recorder.log.ToArray();
            for (int i = 1; i < frozen.Length; i++)
            {
                Assert.AreEqual(frozen[0].normalizedTime, frozen[i].normalizedTime, 1e-6f, "Animasyon durur");
                Assert.AreEqual(frozen[0].spriteName, frozen[i].spriteName, "Kare değişmez");
                Assert.AreEqual(frozen[0].kojiPos, frozen[i].kojiPos, "Fizik durur");
            }

            // Hit-stop sırasında gelen dokunuş kaybolmaz.
            yield return Inject(IntentType.Tap);
            Assert.AreEqual(injector.injectedFrame, jumpedFrame, "Dokunuş hit-stop sırasında da işlenir");
            var posDuring = koji.transform.position;
            for (int i = 0; i < 5; i++) yield return null;
            Assert.AreEqual(posDuring, koji.transform.position, "Hit-stop sürerken konum değişmez");

            Time.timeScale = 1f;
            for (int i = 0; i < 6; i++) yield return null;
            Assert.Greater(koji.transform.position.y, posDuring.y, "Hit-stop bitince zıplama devam eder");
            Assert.AreEqual(KojiState.Airborne, koji.State);
        }

        [UnityTest]
        public IEnumerator SlowTimeScale_SlowsAnimation_Proportionally()
        {
            yield return WaitUntilRunning();
            for (int i = 0; i < 15; i++) yield return null;
            Time.timeScale = 0.25f;
            yield return null;
            recorder.log.Clear();
            for (int i = 0; i < 60; i++) yield return null;
            Time.timeScale = 1f;
            var run = recorder.log.FindAll(r => r.stateHash == Hash(KojiAnimState.Run));
            Assert.GreaterOrEqual(run.Count, 55);
            float ratePerRealSecond = (run[run.Count - 1].normalizedTime - run[0].normalizedTime) / ((run.Count - 1) / 60f);
            float expected = 0.25f * koji.Movement.runSpeed / GetPresentationSettings().runStrideLength;
            Debug.Log($"[KOJI-TEST] Zaman ölçeği 0,25: koşu klibi {ratePerRealSecond:F3} döngü/gerçek sn (beklenen {expected:F3})");
            Assert.AreEqual(expected, ratePerRealSecond, expected * 0.02f);
        }

        KojiPresentationSettings GetPresentationSettings()
        {
            var field = typeof(KojiAnimationDriver).GetField("settings",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            return (KojiPresentationSettings)field.GetValue(driver);
        }
    }
}
