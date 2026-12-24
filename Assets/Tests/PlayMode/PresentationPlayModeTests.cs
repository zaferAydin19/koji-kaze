using System.Collections;
using System.Collections.Generic;
using System.IO;
using KojiKaze.Gameplay;
using KojiKaze.Player;
using KojiKaze.Player.Abilities;
using KojiKaze.Player.Input;
using KojiKaze.Presentation;
using KojiKaze.Scenery;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace KojiKaze.Tests
{
    /// <summary>
    /// Faz 04 sunum katmanı — Game sahnesi üzerinde gerçek zamanlama testleri.
    /// En önemli kural: animasyon hiçbir koşulda hareketin fiziksel başlangıcını geciktirmez.
    /// Testler üç görselle de çalışır: 3D Koji V001 (Game.unity'nin varsayılanı, prototip entegrasyonu 2026-12-24),
    /// skeletal rig ve Faz 04 maketi.
    /// </summary>
    [TestFixture(KojiVisualSwitcher.VisualMode.Model3D)]
    [TestFixture(KojiVisualSwitcher.VisualMode.Rig)]
    [TestFixture(KojiVisualSwitcher.VisualMode.Mannequin)]
    public sealed class PresentationPlayModeTests
    {
        readonly KojiVisualSwitcher.VisualMode visual;

        public PresentationPlayModeTests(KojiVisualSwitcher.VisualMode visual) => this.visual = visual;

        /// <summary>Girdi katmanından (-100) önce niyet verir: gerçek dokunuşla aynı kare sırası.</summary>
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

        /// <summary>Animator güncellendikten sonra (aynı karenin sonunda) çalışır.</summary>
        [DefaultExecutionOrder(1000)]
        sealed class FrameRecorder : MonoBehaviour
        {
            public Animator animator;
            public KojiController koji;
            public readonly List<(int frame, int stateHash, float vy, bool crouched, KojiState state)> log =
                new List<(int, int, float, bool, KojiState)>();

            void LateUpdate()
            {
                if (animator == null || koji == null) return;
                log.Add((Time.frameCount, animator.GetCurrentAnimatorStateInfo(0).shortNameHash,
                    koji.Motor.Velocity.y, koji.Motor.IsCrouched, koji.State));
            }

            public (int frame, int stateHash, float vy, bool crouched, KojiState state) At(int frame)
            {
                foreach (var e in log) if (e.frame == frame) return e;
                Assert.Fail($"Kare {frame} kaydedilmedi.");
                return default;
            }
        }

        LevelFlow flow;
        KojiController koji;
        KojiAnimationDriver driver;
        IntentInjector injector;
        FrameRecorder recorder;
        GameObject helpers;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Time.captureDeltaTime = 1f / 60f;
            yield return SceneManager.LoadSceneAsync("Game", LoadSceneMode.Additive);
            SceneManager.SetActiveScene(SceneManager.GetSceneByName("Game"));
            yield return null;

            flow = Object.FindAnyObjectByType<LevelFlow>();
            Assert.IsNotNull(flow, "Game sahnesi Faz 04 kurucusuyla kurulmuş olmalı.");
            koji = flow.Koji;
            var switcher = koji.GetComponent<KojiVisualSwitcher>();
            Assert.IsNotNull(switcher, "Görsel anahtarı sahnede olmalı.");
            switcher.SetMode(visual);
            yield return null;
            driver = koji.GetComponentInChildren<KojiAnimationDriver>(false);
            Assert.IsNotNull(driver, $"{visual} görselinin KojiAnimationDriver'ı etkin olmalı.");

            helpers = new GameObject("TestHelpers");
            injector = helpers.AddComponent<IntentInjector>();
            injector.koji = koji;
            recorder = helpers.AddComponent<FrameRecorder>();
            recorder.koji = koji;
            recorder.animator = driver.Animator;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.captureDeltaTime = 0f;
            if (helpers != null) Object.Destroy(helpers);
            var cam = Camera.main;
            if (cam != null) cam.ResetAspect();
            var scene = SceneManager.GetSceneByName("Game");
            if (scene.isLoaded) yield return SceneManager.UnloadSceneAsync(scene);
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
            yield return null; // sonraki kare: enjeksiyon → controller → driver → Animator → kayıt (LateUpdate)
            yield return null; // kaydın tamamlanması için o karenin sonunu geç
        }

        static int Hash(KojiAnimState s) => KojiAnimationDriver.StateId(s);

        // ------------------------------------------------------------------ Sahne

        [UnityTest]
        public IEnumerator Scene_HasSelectedVisualActive_AndGrayboxHidden()
        {
            var switcher = koji.GetComponent<KojiVisualSwitcher>();
            Assert.IsNotNull(switcher);
            Assert.IsTrue(switcher.HasRig, "Game.unity'de skeletal rig Koji olmalı.");
            Assert.IsTrue(switcher.Has3D, "Game.unity'de 3D Koji olmalı.");
            Assert.AreEqual(visual, switcher.Mode);
            Assert.IsTrue(driver.gameObject.activeInHierarchy);
            Assert.IsFalse(koji.transform.Find("Visual").gameObject.activeSelf);
            Assert.IsNotNull(driver.Animator.runtimeAnimatorController);
            // Maket: atkı + iki kafa bandı ucu şeridi. Rig: bant uçları çizili, yalnızca atkı şeridi.
            // 3D: şerit yok (saç ve bant kuyrukları KojiSpringChain ile; atkı kuyruğu V001'de yok).
            int expected = visual == KojiVisualSwitcher.VisualMode.Rig ? 1
                : visual == KojiVisualSwitcher.VisualMode.Model3D ? 0 : 3;
            Assert.AreEqual(expected, koji.GetComponentsInChildren<ClothChain>().Length, "Şerit sayısı.");
            Assert.IsNotNull(Object.FindAnyObjectByType<ParallaxBackground>());
            yield return null;
        }

        // ------------------------------------------------------------------ Aynı kare kuralı

        [UnityTest]
        public IEnumerator Tap_StartsPhysicalJump_AndRiseAnimation_InSameFrame()
        {
            yield return WaitUntilRunning();
            int jumpedFrame = -1;
            koji.Jumped += () => jumpedFrame = Time.frameCount;

            yield return Inject(IntentType.Tap);
            int f = injector.injectedFrame;
            Assert.AreEqual(f, jumpedFrame, "Zıplama dokunuşla aynı karede başlamalı.");
            var rec = recorder.At(f);
            Assert.Greater(rec.vy, 0f, "Fiziksel zıplama aynı karede başlamalı.");
            Assert.AreEqual(Hash(KojiAnimState.Rise), rec.stateHash, "Zıplama animasyonu aynı karede başlamalı.");
            Assert.AreEqual(KojiState.Running, recorder.At(f - 1).state, "Bir önceki karede koşuyordu.");
        }

        [UnityTest]
        public IEnumerator Tap_DuringLandingPose_JumpsInSameFrame()
        {
            yield return WaitUntilRunning();
            yield return Inject(IntentType.Tap);
            // İnişe kadar bekle, iniş pozunun 2. karesinde dokun.
            for (int i = 0; i < 120 && driver.CurrentState != KojiAnimState.Land; i++) yield return null;
            Assert.AreEqual(KojiAnimState.Land, driver.CurrentState, "İniş pozu görülmeli.");
            yield return null;
            Assert.AreEqual(KojiAnimState.Land, driver.CurrentState);

            yield return Inject(IntentType.Tap);
            var rec = recorder.At(injector.injectedFrame);
            Assert.Greater(rec.vy, 0f, "İniş animasyonu zıplamayı geciktirmemeli.");
            Assert.AreEqual(Hash(KojiAnimState.Rise), rec.stateHash);
        }

        [UnityTest]
        public IEnumerator SwipeDown_ShrinksCollider_AndStartsRollAnimation_InSameFrame()
        {
            yield return WaitUntilRunning();
            yield return Inject(IntentType.SwipeDown);
            var rec = recorder.At(injector.injectedFrame);
            Assert.IsTrue(rec.crouched, "Çarpışma alanı aynı karede küçülmeli.");
            Assert.AreEqual(KojiState.Rolling, rec.state);
            Assert.AreEqual(Hash(KojiAnimState.RollStart), rec.stateHash);
        }

        [UnityTest]
        public IEnumerator Tap_DuringRollActive_JumpsInSameFrame()
        {
            yield return WaitUntilRunning();
            yield return Inject(IntentType.SwipeDown);
            for (int i = 0; i < 30 && driver.CurrentState != KojiAnimState.RollActive; i++) yield return null;
            Assert.AreEqual(KojiAnimState.RollActive, driver.CurrentState);

            yield return Inject(IntentType.Tap);
            var rec = recorder.At(injector.injectedFrame);
            Assert.Greater(rec.vy, 0f);
            Assert.AreEqual(Hash(KojiAnimState.Rise), rec.stateHash);
        }

        [UnityTest]
        public IEnumerator SecondTap_StartsFlipAnimation_InSameFrame()
        {
            yield return WaitUntilRunning();
            yield return Inject(IntentType.Tap);
            for (int i = 0; i < 8; i++) yield return null;
            yield return Inject(IntentType.Tap);
            var rec = recorder.At(injector.injectedFrame);
            Assert.IsTrue(koji.Flip.IsFlipping);
            Assert.AreEqual(Hash(KojiAnimState.Flip), rec.stateHash);
        }

        // ------------------------------------------------------------------ Fizik bağımsızlığı

        [UnityTest]
        public IEnumerator Movement_IsIdentical_WithMannequinAndWithGraybox()
        {
            var switcher = koji.GetComponent<KojiVisualSwitcher>();
            var withMannequin = new List<Vector2>();
            var withGraybox = new List<Vector2>();

            switcher.SetMode(KojiVisualSwitcher.VisualMode.Mannequin);
            yield return RecordRun(withMannequin);
            switcher.SetMode(KojiVisualSwitcher.VisualMode.Graybox);
            yield return RecordRun(withGraybox);
            switcher.SetMode(KojiVisualSwitcher.VisualMode.Mannequin);

            Assert.AreEqual(withMannequin.Count, withGraybox.Count);
            float maxDiff = 0f;
            for (int i = 0; i < withMannequin.Count; i++)
                maxDiff = Mathf.Max(maxDiff, Vector2.Distance(withMannequin[i], withGraybox[i]));
            Debug.Log($"[KOJI-TEST] Maket/kutu hareket farkı: en fazla {maxDiff:E2} birim ({withMannequin.Count} fizik adımı)");
            Assert.Less(maxDiff, 1e-4f, "Görsel seçimi hareketi değiştirmemeli.");
        }

        IEnumerator RecordRun(List<Vector2> positions)
        {
            flow.Restart();
            yield return new WaitForFixedUpdate();
            // Zıplama (20), takla (40), yerde takla (110), yerde taklayken zıplama (125, dikenin üstünden).
            // Ölüm olmaz: ölümdeki yeniden başlama gerçek zamanlı beklediği için karşılaştırmayı bozardı.
            for (int step = 0; step < 200; step++)
            {
                if (step == 20 || step == 40 || step == 125)
                    koji.InjectIntent(new InputIntent(IntentType.Tap, Time.unscaledTime));
                if (step == 110) koji.InjectIntent(new InputIntent(IntentType.SwipeDown, Time.unscaledTime));
                yield return new WaitForFixedUpdate();
                positions.Add(koji.Motor.Position);
            }
        }

        // ------------------------------------------------------------------ Squash & stretch

        [UnityTest]
        public IEnumerator LandingSquash_MatchesFaz03GrayboxFrameByFrame()
        {
            var graybox = koji.transform.Find("Visual");
            graybox.gameObject.SetActive(true); // karşılaştırma için iki görsel birlikte
            var body = graybox.Find("Pivot/Body");
            float width = koji.Movement.bodySize.x;
            float height = koji.Movement.bodySize.y;

            yield return WaitUntilRunning();
            yield return Inject(IntentType.Tap);
            for (int i = 0; i < 120 && koji.State != KojiState.Running; i++) yield return null;
            Assert.AreEqual(KojiState.Running, koji.State);
            yield return null; // iniş karesinin LateUpdate'i (görsel katmanlar) tamamlansın

            float firstFrameSquash = 1f - driver.SquashScale.y;
            Assert.That(firstFrameSquash, Is.InRange(0.12f, 0.151f), "İniş karesinde ~%15 sıkışma.");
            for (int frame = 0; frame < 12; frame++)
            {
                float grayY = body.localScale.y / height;
                float grayX = body.localScale.x / width;
                Assert.AreEqual(grayY, driver.SquashScale.y, 1e-4f, $"kare {frame}: yükseklik oranı");
                Assert.AreEqual(grayX, driver.SquashScale.x, 1e-4f, $"kare {frame}: genişlik oranı");
                Assert.AreEqual(driver.SquashScale.y, driver.SquashLayer.localScale.y, 1e-6f);
                yield return null;
            }
            Assert.AreEqual(1f, driver.SquashScale.y, 1e-4f, "0,12 sn içinde normale dönmeli.");
            graybox.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------ Atkı ve kafa bandı

        [UnityTest]
        public IEnumerator Scarf_ReactsToMoves_StaysBehindAndAboveFloor()
        {
            if (visual == KojiVisualSwitcher.VisualMode.Model3D)
                Assert.Ignore("3D Koji V001 modelinde atkı kuyruğu yok (V002 tasarım işi). Saç ve bant yayları " +
                              "Koji3DR2PlayModeTests / Koji3DGamePlayModeTests'te test edilir.");
            var chains = koji.GetComponentsInChildren<ClothChain>();
            yield return WaitUntilRunning();
            var scarf = System.Array.Find(chains, c => c.Kind == ClothChain.ChainKind.Scarf);
            Assert.IsNotNull(scarf);

            float RelTipY() => scarf.Solver.Positions[scarf.Solver.Count - 1].y - scarf.Anchor.position.y;

            for (int i = 0; i < 30; i++) yield return null;
            float runTipY = RelTipY();

            yield return Inject(IntentType.Tap);
            float maxTipY = float.NegativeInfinity, minTipY = float.PositiveInfinity;
            for (int i = 0; i < 70; i++)
            {
                CheckChains(chains);
                maxTipY = Mathf.Max(maxTipY, RelTipY());
                minTipY = Mathf.Min(minTipY, RelTipY());
                if (i == 10) koji.InjectIntent(new InputIntent(IntentType.Tap, Time.unscaledTime)); // takla
                yield return null;
            }
            Assert.Greater(maxTipY - minTipY, 0.15f, "Atkı zıplama/taklaya tepki vermeli.");

            yield return WaitUntilRunning();
            yield return Inject(IntentType.SwipeDown);
            for (int i = 0; i < 40; i++) { CheckChains(chains); yield return null; }
            Debug.Log($"[KOJI-TEST] Atkı ucu (bağlantıya göre): koşu {runTipY:F2}, zıplama/takla aralığı {minTipY:F2}…{maxTipY:F2}");
        }

        void CheckChains(ClothChain[] chains)
        {
            bool grounded = koji.Motor.IsGrounded;
            float floor = koji.Motor.Position.y;
            foreach (var c in chains)
            {
                if (c.Solver == null) continue;
                float anchorX = c.Anchor.position.x;
                for (int k = 1; k < c.Solver.Count; k++)
                {
                    var p = c.Solver.Positions[k];
                    Assert.IsFalse(float.IsNaN(p.x) || float.IsNaN(p.y), c.name + " NaN");
                    Assert.LessOrEqual(p.x, anchorX + 0.06f, c.name + " Koji'nin önüne geçmemeli");
                    if (grounded) Assert.GreaterOrEqual(p.y, floor - 1e-3f, c.name + " zeminin altına geçmemeli");
                }
            }
        }

        [UnityTest]
        public IEnumerator Respawn_ResetsScarf_WithoutStreak()
        {
            yield return WaitUntilRunning();
            for (int i = 0; i < 60; i++) yield return null;
            koji.Die(DeathCause.Hazard);
            for (int i = 0; i < 60 && koji.State == KojiState.Dead; i++) yield return null;
            yield return null;
            yield return null;
            foreach (var c in koji.GetComponentsInChildren<ClothChain>())
            {
                var tip = c.Solver.Positions[c.Solver.Count - 1];
                Assert.Less(Vector2.Distance(tip, c.Anchor.position), 2f, c.name + " yeniden doğmada uzamamalı.");
            }
            if (visual == KojiVisualSwitcher.VisualMode.Model3D)
            {
                // 3D: şerit yok; saç (≤ 10°) ve bant (≤ 3 × 12°) yayları ışınlanmada savrulmamalı.
                var springs = koji.GetComponentsInChildren<KojiKaze.Presentation.Koji3D.KojiSpringChain>();
                Assert.AreEqual(5, springs.Length, "3 saç + 2 bant zinciri.");
                foreach (var sc in springs)
                    Assert.LessOrEqual(sc.TipDeflection(), sc.Bones[0].name.StartsWith("Hair_") ? 10.05f : 36.5f,
                        sc.Bones[0].name + " yeniden doğmada savrulmamalı.");
            }
        }

        // ------------------------------------------------------------------ Parallax ve ekran oranları

        [UnityTest]
        public IEnumerator Parallax_CoversScreen_During16x10_20x9_4x3Runs()
        {
            var cam = Camera.main;
            // Arka planı doğrudan bu testin yüklediği Game sahnesinden al (önceki sahneden kalan nesne karışmasın).
            ParallaxBackground background = null;
            foreach (var root in SceneManager.GetSceneByName("Game").GetRootGameObjects())
                if (background == null) background = root.GetComponent<ParallaxBackground>();
            Assert.IsNotNull(background, "ParallaxBackground yok");
            Assert.IsNotNull(background.Layers, "Layers null");
            for (int i = 0; i < background.Layers.Length; i++)
                Assert.IsTrue(background.Layers[i] != null, $"Katman {i} boş (scene: {background.gameObject.scene.name})");
            float[] aspects = { 16f / 10f, 20f / 9f, 4f / 3f };
            foreach (float aspect in aspects)
            {
                cam.aspect = aspect;
                flow.Restart();
                yield return null;
                for (int frame = 0; frame < 150; frame++)
                {
                    if (frame == 30 || frame == 90) koji.InjectIntent(new InputIntent(IntentType.Tap, Time.unscaledTime));
                    yield return null;
                    float halfW = cam.orthographicSize * cam.aspect;
                    float left = cam.transform.position.x - halfW, right = cam.transform.position.x + halfW;
                    foreach (var layer in background.Layers)
                    {
                        Assert.LessOrEqual(layer.CoveredLeft, left + 1e-3f, $"{layer.name} sol boşluk ({aspect:F2})");
                        Assert.GreaterOrEqual(layer.CoveredRight, right - 1e-3f, $"{layer.name} sağ boşluk ({aspect:F2})");
                        Assert.LessOrEqual(layer.CoveredBottom, cam.transform.position.y - cam.orthographicSize,
                            $"{layer.name} alt boşluk ({aspect:F2})");
                    }
                }
            }
            cam.ResetAspect();
        }

        // ------------------------------------------------------------------ Ekran görüntüleri (isteğe bağlı)

        /// <summary>
        /// Maket ve parallax'ın görüntülerini PNG olarak kaydeder (Logs/Faz04Screens). Otomatik test turunda çalışmaz;
        /// yalnızca adıyla seçildiğinde çalışır.
        /// </summary>
        [UnityTest, Explicit("Ekran görüntüsü üretir; yalnızca elle çalıştırılır.")]
        public IEnumerator Capture_Screenshots()
        {
            string folder = Path.Combine(Application.dataPath, "..", "Logs", "Faz04Screens", visual.ToString());
            Directory.CreateDirectory(folder);
            var cam = Camera.main;

            foreach (float aspect in new[] { 16f / 10f, 20f / 9f, 4f / 3f })
            {
                cam.aspect = aspect;
                flow.Restart();
                yield return WaitUntilRunning();
                for (int i = 0; i < 40; i++) yield return null;
                string tag = aspect > 2f ? "20x9" : aspect > 1.5f ? "16x10" : "4x3";
                yield return Shot(cam, folder, $"{tag}-genel-kosu", aspect, false);
                if (tag != "16x10") continue;

                yield return Shot(cam, folder, "16x10-yakin-01-kosu", aspect, true);
                yield return Inject(IntentType.Tap);
                for (int i = 0; i < 4; i++) yield return null;
                yield return Shot(cam, folder, "16x10-yakin-02-ziplama", aspect, true);
                for (int i = 0; i < 12; i++) yield return null;
                yield return Shot(cam, folder, "16x10-yakin-03-tepe", aspect, true);
                yield return Inject(IntentType.Tap);
                for (int i = 0; i < 9; i++) yield return null;
                yield return Shot(cam, folder, "16x10-yakin-04-takla", aspect, true);
                for (int i = 0; i < 120 && koji.State != KojiState.Running; i++) yield return null;
                yield return Shot(cam, folder, "16x10-yakin-05-inis", aspect, true);
                for (int i = 0; i < 3; i++) yield return null; // dikenden (x 18) önce yerde takla
                yield return Inject(IntentType.SwipeDown);
                for (int i = 0; i < 2; i++) yield return null;
                yield return Shot(cam, folder, "16x10-yakin-06-yerde-takla-baslangic", aspect, true);
                for (int i = 0; i < 10; i++) yield return null;
                yield return Shot(cam, folder, "16x10-yakin-07-yerde-takla-aktif", aspect, true);
                for (int i = 0; i < 9; i++) yield return null;
                yield return Shot(cam, folder, "16x10-yakin-08-yerde-takla-aktif2", aspect, true);
                for (int i = 0; i < 120 && driver.CurrentState != KojiAnimState.RollEnd; i++) yield return null;
                yield return null;
                yield return Shot(cam, folder, "16x10-yakin-09-yerde-takla-bitis", aspect, true);
                for (int i = 0; i < 30; i++) yield return null;
                yield return Inject(IntentType.Tap);
                for (int i = 0; i < 40 && driver.CurrentState != KojiAnimState.Fall; i++) yield return null;
                for (int i = 0; i < 6; i++) yield return null;
                yield return Shot(cam, folder, "16x10-yakin-10-dusus", aspect, true);
                koji.Die(DeathCause.Hazard);
                yield return null;
                yield return null;
                yield return Shot(cam, folder, "16x10-yakin-11-olum", aspect, true);
                for (int i = 0; i < 60 && koji.State == KojiState.Dead; i++) yield return null;
            }
            cam.ResetAspect();
            Debug.Log("[KOJI-TEST] Ekran görüntüleri: " + Path.GetFullPath(folder));
        }

        /// <summary>Tüm LateUpdate'lerden (animasyon, squash, atkı, parallax) sonra görüntü alır.</summary>
        [DefaultExecutionOrder(5000)]
        sealed class LateCapture : MonoBehaviour
        {
            public System.Action pending;

            void LateUpdate()
            {
                var action = pending;
                pending = null;
                action?.Invoke();
            }
        }

        IEnumerator Shot(Camera cam, string folder, string name, float aspect, bool closeUp)
        {
            var capture = helpers.GetComponent<LateCapture>();
            if (capture == null) capture = helpers.AddComponent<LateCapture>();
            capture.pending = () => Save(cam, folder, name, aspect, closeUp);
            yield return null;
        }

        void Save(Camera cam, string folder, string name, float aspect, bool closeUp)
        {
            int width = closeUp ? 800 : 1280;
            int height = Mathf.RoundToInt(width / (closeUp ? 1f : aspect));
            var rt = new RenderTexture(width, height, 24);
            var oldPos = cam.transform.position;
            float oldSize = cam.orthographicSize;
            float oldAspect = cam.aspect;
            if (closeUp)
            {
                var p = koji.transform.position;
                cam.transform.position = new Vector3(p.x - 0.2f, p.y + 0.9f, oldPos.z);
                cam.orthographicSize = 1.35f;
                cam.aspect = 1f;
            }
            cam.targetTexture = rt;
            if (!closeUp)
            {
                var bg = Object.FindAnyObjectByType<ParallaxBackground>();
                float hw = cam.orthographicSize * cam.aspect;
                string info = $"[KOJI-TEST] {name}: kamera x {cam.transform.position.x - hw:F2}…{cam.transform.position.x + hw:F2} (aspect {cam.aspect:F3})";
                if (bg != null)
                    foreach (var layer in bg.Layers)
                        info += $" | {layer.name}: {layer.CoveredLeft:F2}…{layer.CoveredRight:F2} döşeme {layer.ActiveTileCount}";
                Debug.Log(info);
            }
            cam.Render();
            var previous = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();
            RenderTexture.active = previous;
            cam.targetTexture = null;
            cam.transform.position = oldPos;
            cam.orthographicSize = oldSize;
            cam.aspect = oldAspect;
            File.WriteAllBytes(Path.Combine(folder, name + ".png"), tex.EncodeToPNG());
            Object.Destroy(tex);
            rt.Release();
            Object.Destroy(rt);
        }
    }
}
