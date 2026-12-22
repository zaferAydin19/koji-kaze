using System.Collections;
using System.Collections.Generic;
using KojiKaze.Gameplay;
using KojiKaze.Player;
using KojiKaze.Player.Input;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace KojiKaze.Tests
{
    /// <summary>
    /// Game sahnesindeki graybox test parkurunun baştan sona hatasız geçilebildiğini doğrular
    /// (adalet kontrol listesi: "tasarımcı en az bir kez hatasız bitirebiliyor mu?").
    /// Girdiler, Koji belirli x konumlarına geldiğinde verilir.
    /// </summary>
    public sealed class GrayboxLevelRunTests
    {
        enum Action { Tap, Swipe }

        // (x konumu, hareket) — GrayboxTestLevel'deki engel sırasına göre.
        static readonly List<(float x, Action action)> Script = new List<(float, Action)>
        {
            (15.0f, Action.Tap),    // Spike_1 (18)
            (28.0f, Action.Swipe),  // Low_1 (30)
            (39.0f, Action.Tap),    // Spike_2 (42)
            (48.0f, Action.Swipe),  // Low_2 (50)
            (58.0f, Action.Tap),    // çukur (60–63,5)
            (71.0f, Action.Tap),    // platform (74–84, yükseklik 1,4)
            (94.5f, Action.Swipe),  // tünel (96–106) — OD-31 otomatik uzama
            (113.0f, Action.Tap),   // Spike_3 (116)
            (121.0f, Action.Tap),   // Spike_4 (124)
            (122.0f, Action.Tap),   //   + havada takla (flip)
            (131.0f, Action.Tap),   // Spike_5 (134)
            (141.0f, Action.Swipe), // Low_3 (143)
        };

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.captureDeltaTime = 0f;
            var scene = SceneManager.GetSceneByName("Game");
            if (scene.isLoaded) yield return SceneManager.UnloadSceneAsync(scene);
        }

        [UnityTest]
        public IEnumerator GameScene_ScriptedRun_ReachesFinishWithoutDying()
        {
            Time.captureDeltaTime = 1f / 60f;
            yield return SceneManager.LoadSceneAsync("Game", LoadSceneMode.Additive);
            SceneManager.SetActiveScene(SceneManager.GetSceneByName("Game"));
            yield return null;

            var flow = Object.FindAnyObjectByType<LevelFlow>();
            Assert.IsNotNull(flow, "Game sahnesinde LevelFlow olmalı. Önce seviye kurucuyu çalıştırın.");
            var koji = flow.Koji;
            Assert.IsNotNull(koji);

            int deaths = 0;
            string deathInfo = "";
            koji.Died += cause => { deaths++; deathInfo = $"{cause} @ x={koji.transform.position.x:F2}"; };
            int flips = 0;
            koji.Flipped += () => flips++;

            int next = 0;
            int steps = 0;
            while (flow.Completions == 0 && deaths == 0 && steps < 60 * 40)
            {
                float x = koji.Motor.Position.x;
                while (next < Script.Count && x >= Script[next].x)
                {
                    var type = Script[next].action == Action.Tap ? IntentType.Tap : IntentType.SwipeDown;
                    koji.InjectIntent(new InputIntent(type, Time.unscaledTime));
                    next++;
                }
                yield return new WaitForFixedUpdate();
                steps++;
            }

            Time.captureDeltaTime = 0f;
            Debug.Log($"[KOJI-TEST] Parkur koşusu: {steps / 60f:F1} sn, bitiş {flow.Completions}, ölüm {deaths} {deathInfo}, takla {flips}, FPS hedefi {Application.targetFrameRate}, fizik {1f / Time.fixedDeltaTime:F0} Hz");
            Assert.AreEqual(0, deaths, "Parkur senaryosu ölmeden tamamlanmalı: " + deathInfo);
            Assert.AreEqual(1, flow.Completions);
            Assert.AreEqual(1, flips);
            Assert.AreEqual(60, Application.targetFrameRate);
        }
    }
}
