using System.Collections;
using System.Collections.Generic;
using System.IO;
using KojiKaze.Gameplay;
using KojiKaze.Player;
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
    /// G3 — gerçek Run kareleriyle test sahnesi (Assets/Scenes/Tests/FrameByFrameG3.unity). Sahne, gerçek kareler gelip
    /// G3 kurulumu çalıştırılana kadar yoktur; o zamana kadar bu testler atlanır (Ignore).
    /// </summary>
    public sealed class G3RealRunPlayModeTests
    {
        const string ScenePath = "Assets/Scenes/Tests/FrameByFrameG3.unity";
        const string SceneName = "FrameByFrameG3";

        LevelFlow flow;
        KojiController koji;
        KojiVisualSwitcher switcher;
        KojiAnimationDriver driver;
        SpriteRenderer spriteRenderer;
        GameObject spriteRoot;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            if (!File.Exists(ScenePath)) Assert.Ignore("G3 test sahnesi henüz yok (gerçek Run kareleri bekleniyor).");
            Time.captureDeltaTime = 1f / 60f;
            Time.timeScale = 1f;
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath,
                new LoadSceneParameters(LoadSceneMode.Additive));
#endif
            var scene = SceneManager.GetSceneByName(SceneName);
            Assert.IsTrue(scene.isLoaded);
            SceneManager.SetActiveScene(scene);
            yield return null;
            foreach (var root in scene.GetRootGameObjects())
                if (flow == null) flow = root.GetComponentInChildren<LevelFlow>(true);
            koji = flow.Koji;
            switcher = koji.GetComponent<KojiVisualSwitcher>();
            switcher.SetMode(KojiVisualSwitcher.VisualMode.Sprite);
            spriteRoot = koji.transform.Find(KojiSpriteFactory.RootName).gameObject;
            driver = spriteRoot.GetComponent<KojiAnimationDriver>();
            spriteRenderer = spriteRoot.GetComponentInChildren<SpriteRenderer>(true);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            Time.captureDeltaTime = 0f;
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

        [UnityTest]
        public IEnumerator SpriteKoji_SingleRenderer_NoClothChain_NoCodeRotation()
        {
            Assert.AreEqual(1, spriteRoot.GetComponentsInChildren<SpriteRenderer>(true).Length);
            Assert.AreEqual(0, spriteRoot.GetComponentsInChildren<ClothChain>(true).Length);
            Assert.AreEqual(0, spriteRoot.GetComponentsInChildren<Collider2D>(true).Length);
            Assert.IsFalse(driver.CodeRotation);
            yield return null;
        }

        [UnityTest]
        public IEnumerator RunShowsRealFrames_InSyncWithRunRate_PivotFixed()
        {
            yield return WaitUntilRunning();
            for (int i = 0; i < 12; i++) yield return null;
            var shown = new HashSet<int>();
            float t0 = -1f, t1 = 0f;
            int n = 0;
            for (int i = 0; i < 90; i++)
            {
                yield return new WaitForEndOfFrame();
                var info = driver.Animator.GetCurrentAnimatorStateInfo(0);
                if (info.shortNameHash != KojiAnimationDriver.StateId(KojiAnimState.Run)) continue;
                var s = spriteRenderer.sprite;
                StringAssert.StartsWith("Koji_Run_", s.name, "Run gerçek kareleri gösterir");
                Assert.AreEqual(SpriteFrameStandard.PivotPixels.x, s.pivot.x, 1f);
                Assert.AreEqual(SpriteFrameStandard.PivotPixels.y, s.pivot.y, 1f);
                Assert.LessOrEqual(((Vector2)(spriteRenderer.transform.position - koji.transform.position)).magnitude, 1f / SpriteFrameStandard.PixelsPerUnit);
                float f = (info.normalizedTime - Mathf.Floor(info.normalizedTime)) * 8f;
                if (Mathf.Abs(f - Mathf.Round(f)) > 0.01f)
                    Assert.AreEqual(SpriteFrameMath.LoopIndexAt(8, info.normalizedTime), SpriteFrameMath.FrameIndexFromName(s.name), s.name);
                shown.Add(SpriteFrameMath.FrameIndexFromName(s.name));
                if (t0 < 0f) t0 = info.normalizedTime;
                t1 = info.normalizedTime;
                n++;
            }
            float rate = (t1 - t0) / ((n - 1) / 60f);
            float expected = koji.Movement.runSpeed / 1.9f;
            Debug.Log($"[KOJI-TEST] G3 Run: {n} kare, gösterilen {string.Join(",", shown)}, hız {rate:F3} (beklenen {expected:F3})");
            Assert.AreEqual(8, shown.Count);
            Assert.AreEqual(expected, rate, expected * 0.01f);
        }

        [UnityTest]
        public IEnumerator Movement_IsIdentical_InAllVisualModes()
        {
            var runs = new List<List<Vector2>>();
            foreach (var mode in new[] { KojiVisualSwitcher.VisualMode.Graybox, KojiVisualSwitcher.VisualMode.Mannequin, KojiVisualSwitcher.VisualMode.Sprite })
            {
                switcher.SetMode(mode);
                flow.Restart();
                yield return new WaitForFixedUpdate();
                var list = new List<Vector2>();
                for (int step = 0; step < 200; step++)
                {
                    if (step == 20 || step == 40 || step == 125) koji.InjectIntent(new InputIntent(IntentType.Tap, Time.unscaledTime));
                    if (step == 110) koji.InjectIntent(new InputIntent(IntentType.SwipeDown, Time.unscaledTime));
                    yield return new WaitForFixedUpdate();
                    list.Add(koji.Motor.Position);
                }
                runs.Add(list);
            }
            for (int m = 1; m < runs.Count; m++)
            for (int i = 0; i < runs[0].Count; i++)
                Assert.Less(Vector2.Distance(runs[0][i], runs[m][i]), 1e-4f, $"mod {m}, adım {i}");
        }
    }
}
