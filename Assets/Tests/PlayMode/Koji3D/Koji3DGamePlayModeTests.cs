using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using KojiKaze.Gameplay;
using KojiKaze.Player;
using KojiKaze.Player.Input;
using KojiKaze.Presentation;
using KojiKaze.Presentation.Koji3D;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace KojiKaze.Tests.Koji3D
{
    /// <summary>
    /// 3D Koji V001 — Game.unity prototip entegrasyonu: varsayılan görsel, diğer görsellerin korunması, fizik
    /// bağımsızlığı, kamera/sıralama, ayak kayması, yay sınırları ve ölüm durumu (gerçek oyun sahnesinde).
    /// Aynı kare kuralı testleri PresentationPlayModeTests'te 3D modu için de çalışır.
    /// </summary>
    public sealed class Koji3DGamePlayModeTests
    {
        /// <summary>Animator, sürücü, yay zincirleri ve takla kaldırmasından sonra ölçer.</summary>
        [DefaultExecutionOrder(1000)]
        sealed class VisualRecorder : MonoBehaviour
        {
            public KojiController koji;
            public KojiAnimationDriver driver;
            public Transform footL, footR;
            public SkinnedMeshRenderer smr;
            public List<KojiSpringChain> hair, bands;
            public Camera cam;
            public bool record;

            public readonly List<float> plantedFootSpeed = new List<float>();
            bool prevRun;
            public float hairMax, bandMax, worstCenterOffset, worstOutside;
            public int frames, framesOutside;
            Vector3 prevL, prevR; bool hasPrev;

            void LateUpdate()
            {
                if (!record || koji == null || !koji.IsInitialized) { hasPrev = false; return; }
                frames++;
                hairMax = Mathf.Max(hairMax, hair.Max(h => h.TipDeflection()));
                bandMax = Mathf.Max(bandMax, bands.Max(b => b.TipDeflection()));

                // Ayak kayması: koşarken yere basan ayağın (ayak bileği zemin yüksekliğinde, iki karede de) dünya hızı;
                // ideali 0. Zemin = Koji'nin taban çizgisi.
                var l = footL.position; var r = footR.position;
                float ground = koji.transform.position.y + PlantedAnkleHeight;
                // Run'a girilen ilk kare dışarıda: Animator yeni pozu bir sonraki değerlendirmede uygular, o karede tüm
                // model bir kare eski pozla ilerler (geçiş karesi, ayak kayması değil).
                bool inRun = koji.State == KojiState.Running && driver.CurrentState == KojiAnimState.Run;
                if (hasPrev && inRun && prevRun && Time.deltaTime > 0f)
                {
                    if (l.y < ground && prevL.y < ground) plantedFootSpeed.Add(Mathf.Abs(l.x - prevL.x) / Time.deltaTime);
                    if (r.y < ground && prevR.y < ground) plantedFootSpeed.Add(Mathf.Abs(r.x - prevR.x) / Time.deltaTime);
                }
                prevL = l; prevR = r; hasPrev = true; prevRun = inRun;

                // Kamera çerçevesi ve yerleşim: model ekranda ve Koji'nin üstünde.
                var b2 = smr.bounds;
                float halfH = cam.orthographicSize, halfW = halfH * cam.aspect;
                var c = cam.transform.position;
                float outside = Mathf.Max(0f, Mathf.Max(c.x - halfW - b2.min.x, b2.max.x - (c.x + halfW)),
                    Mathf.Max(c.y - halfH - b2.min.y, b2.max.y - (c.y + halfH)));
                if (outside > 0f) framesOutside++;
                worstOutside = Mathf.Max(worstOutside, outside);
                worstCenterOffset = Mathf.Max(worstCenterOffset, Mathf.Abs(b2.center.x - koji.transform.position.x));
            }
        }

        /// <summary>Ayak bileği kemiğinin dinlenme yüksekliği (0,09) + 0,01 pay: altındaysa ayak yerde sayılır.</summary>
        const float PlantedAnkleHeight = 0.10f;

        LevelFlow flow;
        KojiController koji;
        KojiVisualSwitcher switcher;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Time.captureDeltaTime = 1f / 60f;
            Time.timeScale = 1f;
            yield return SceneManager.LoadSceneAsync("Game", LoadSceneMode.Additive);
            SceneManager.SetActiveScene(SceneManager.GetSceneByName("Game"));
            yield return null;
            flow = Object.FindAnyObjectByType<LevelFlow>();
            Assert.IsNotNull(flow, "Game sahnesi yüklenmeli.");
            koji = flow.Koji;
            switcher = koji.GetComponent<KojiVisualSwitcher>();
            Assert.IsNotNull(switcher);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.captureDeltaTime = 0f;
            Time.timeScale = 1f;
            var scene = SceneManager.GetSceneByName("Game");
            if (scene.isLoaded) yield return SceneManager.UnloadSceneAsync(scene);
        }

        Transform Root3D => koji.transform.Find(Koji3DVisualFactory.RootName);

        // ------------------------------------------------------------------ Sahne

        [UnityTest]
        public IEnumerator Game_Defaults3D_AndKeepsOtherVisuals()
        {
            Assert.AreEqual(KojiVisualSwitcher.VisualMode.Model3D, switcher.Mode, "Game.unity varsayılan görseli 3D olmalı.");
            Assert.IsTrue(switcher.Has3D); Assert.IsTrue(switcher.HasRig, "2D rig korunmalı.");
            var root = Root3D;
            Assert.IsNotNull(root); Assert.IsTrue(root.gameObject.activeInHierarchy);
            Assert.IsFalse(koji.transform.Find("Visual").gameObject.activeSelf, "Kutu görseli gizli olmalı.");
            var drivers = koji.GetComponentsInChildren<KojiAnimationDriver>(true);
            Assert.GreaterOrEqual(drivers.Length, 3, "Maket, rig ve 3D sürücüleri sahnede olmalı.");
            Assert.AreEqual(1, drivers.Count(d => d.isActiveAndEnabled), "Yalnızca seçili görselin sürücüsü çalışmalı.");

            // 3D görsel oynanışa dokunmaz.
            Assert.IsEmpty(root.GetComponentsInChildren<Collider2D>(true)); Assert.IsEmpty(root.GetComponentsInChildren<Collider>(true));
            Assert.IsEmpty(root.GetComponentsInChildren<Rigidbody2D>(true)); Assert.IsEmpty(root.GetComponentsInChildren<Rigidbody>(true));
            var animator = root.GetComponentInChildren<Animator>();
            Assert.IsFalse(animator.applyRootMotion);
            Assert.AreEqual(AnimatorUpdateMode.Normal, animator.updateMode, "Ölçekli zaman (duraklatma/hit-stop).");

            // Yön, ölçek, sıralama: diğer görsellerle aynı katman sırası.
            var model = animator.transform;
            Assert.AreEqual(Koji3DVisualFactory.FacingYaw, Mathf.DeltaAngle(0f, model.localEulerAngles.y), 0.01f);
            Assert.AreEqual(Vector3.one, model.localScale);
            var group = root.GetComponentInChildren<SortingGroup>();
            Assert.IsNotNull(group);
            var otherGroups = koji.GetComponentsInChildren<SortingGroup>(true).Where(g => !g.transform.IsChildOf(root)).ToArray();
            Debug.Log($"[KOJI3D-GAME] Sıralama: 3D SortingGroup {group.sortingLayerName}/{group.sortingOrder}; diğer görseller: " +
                      string.Join(", ", otherGroups.Select(g => $"{g.name} {g.sortingLayerName}/{g.sortingOrder}")));
            foreach (var g in otherGroups)
                Assert.AreEqual(g.sortingLayerID, group.sortingLayerID, $"{g.name}: aynı sıralama katmanı.");
            yield return null;
        }

        [UnityTest]
        public IEnumerator Switcher_CyclesAllVisuals_OneActiveAtATime()
        {
            var seen = new List<KojiVisualSwitcher.VisualMode>();
            for (int i = 0; i < 6; i++)
            {
                seen.Add(switcher.Mode);
                yield return null;
                int active = koji.GetComponentsInChildren<KojiAnimationDriver>(false).Length;
                Assert.AreEqual(switcher.Mode == KojiVisualSwitcher.VisualMode.Graybox ? 0 : 1, active, $"{switcher.Mode}: etkin sürücü sayısı.");
                Assert.AreEqual(switcher.Mode == KojiVisualSwitcher.VisualMode.Model3D, Root3D.gameObject.activeSelf);
                switcher.Toggle();
            }
            Debug.Log("[KOJI3D-GAME] Görsel döngüsü: " + string.Join(" → ", seen.Select(KojiVisualSwitcher.Label)));
            CollectionAssert.IsSubsetOf(new[] { KojiVisualSwitcher.VisualMode.Model3D, KojiVisualSwitcher.VisualMode.Rig,
                KojiVisualSwitcher.VisualMode.Mannequin, KojiVisualSwitcher.VisualMode.Graybox }, seen);
            switcher.SetMode(KojiVisualSwitcher.VisualMode.Model3D);
        }

        // ------------------------------------------------------------------ Fizik bağımsızlığı

        [UnityTest]
        public IEnumerator Movement_IsIdentical_With3D_Rig_Mannequin_AndGraybox()
        {
            var runs = new Dictionary<KojiVisualSwitcher.VisualMode, List<Vector2>>();
            foreach (var mode in new[] { KojiVisualSwitcher.VisualMode.Graybox, KojiVisualSwitcher.VisualMode.Model3D,
                         KojiVisualSwitcher.VisualMode.Rig, KojiVisualSwitcher.VisualMode.Mannequin })
            {
                switcher.SetMode(mode);
                var list = new List<Vector2>();
                yield return ScriptedRun(list);
                runs[mode] = list;
            }
            switcher.SetMode(KojiVisualSwitcher.VisualMode.Model3D);
            var reference = runs[KojiVisualSwitcher.VisualMode.Graybox];
            foreach (var kv in runs)
            {
                Assert.AreEqual(reference.Count, kv.Value.Count);
                float maxDiff = 0f;
                for (int i = 0; i < reference.Count; i++) maxDiff = Mathf.Max(maxDiff, Vector2.Distance(reference[i], kv.Value[i]));
                Debug.Log($"[KOJI3D-GAME] Hareket farkı {KojiVisualSwitcher.Label(kv.Key)} / Kutu: en fazla {maxDiff:E2} ({reference.Count} fizik adımı)");
                Assert.Less(maxDiff, 1e-4f, $"{kv.Key}: görsel seçimi hareketi değiştirmemeli.");
            }
        }

        /// <summary>Zıplama (20), takla (40), yerde takla (110), yerde taklayken zıplama (125); ölüm yok.</summary>
        IEnumerator ScriptedRun(List<Vector2> positions, int steps = 200)
        {
            flow.Restart();
            yield return new WaitForFixedUpdate();
            for (int step = 0; step < steps; step++)
            {
                if (step == 20 || step == 40 || step == 125) koji.InjectIntent(new InputIntent(IntentType.Tap, Time.unscaledTime));
                if (step == 110) koji.InjectIntent(new InputIntent(IntentType.SwipeDown, Time.unscaledTime));
                yield return new WaitForFixedUpdate();
                positions?.Add(koji.Motor.Position);
            }
        }

        // ------------------------------------------------------------------ Görsel ölçümler (gerçek oyun sahnesi)

        [UnityTest]
        public IEnumerator Visual_StaysOnScreen_FeetSlide_AndSpringsWithinLimits()
        {
            var root = Root3D;
            var driver = root.GetComponent<KojiAnimationDriver>();
            var anim = driver.Animator;
            var springs = anim.GetComponentsInChildren<KojiSpringChain>();
            var rec = new GameObject("VisualRecorder").AddComponent<VisualRecorder>();
            SceneManager.MoveGameObjectToScene(rec.gameObject, SceneManager.GetSceneByName("Game"));
            rec.koji = koji; rec.driver = driver; rec.cam = Camera.main;
            rec.footL = anim.GetBoneTransform(HumanBodyBones.LeftFoot); rec.footR = anim.GetBoneTransform(HumanBodyBones.RightFoot);
            rec.smr = anim.GetComponentInChildren<SkinnedMeshRenderer>();
            rec.hair = springs.Where(s => s.Bones[0].name.StartsWith("Hair_")).ToList();
            rec.bands = springs.Where(s => s.Bones[0].name.StartsWith("BandTail")).ToList();
            rec.record = true;
            yield return ScriptedRun(null, 240);
            rec.record = false;

            float runSpeed = koji.Movement.runSpeed;
            var slide = rec.plantedFootSpeed;
            float mean = slide.Average(), p90 = slide.OrderBy(x => x).ElementAt((int)(slide.Count * 0.9f));
            Debug.Log($"[KOJI3D-GAME] Ayak kayması (koşu, yere basan ayak dünya hızı): ort. {mean:F2} br/sn, %90 {p90:F2} br/sn " +
                      $"(koşu hızı {runSpeed:F1}; ort. %{100f * mean / runSpeed:F0}) · {slide.Count} yerde ayak örneği");
            Assert.Greater(slide.Count, 10, "Koşuda yere basan ayak görülmeli.");
            Assert.Less(mean, runSpeed * 0.10f, "Yere basan ayak kaymamalı (koşu hızının %10'undan az).");
            Assert.Less(p90, runSpeed * 0.25f, "Yere basan ayak, örneklerin %90'ında koşu hızının %25'inden yavaş olmalı.");
            Debug.Log($"[KOJI3D-GAME] Yay (oyun): saç en büyük {rec.hairMax:F2}°, bant {rec.bandMax:F2}° · kamera: {rec.framesOutside}/{rec.frames} " +
                      $"karede ekran dışı (en fazla {rec.worstOutside:F3}), model merkezi Koji'den en fazla {rec.worstCenterOffset:F3} br");
            Assert.LessOrEqual(rec.hairMax, 10.05f, "Saç 10° sınırında kalmalı.");
            Assert.LessOrEqual(rec.bandMax, 37f, "Bant sınırda kalmalı (3 × 12°).");
            Assert.AreEqual(0, rec.framesOutside, "3D model kamera çerçevesinde kalmalı.");
            Assert.Less(rec.worstCenterOffset, 0.6f, "Model Koji'nin oynanış konumunda olmalı.");
            Object.Destroy(rec.gameObject);
        }

        [UnityTest]
        public IEnumerator Death_UsesPlaceholderFall_TintsRed_AndClearsOnRespawn()
        {
            var root = Root3D;
            var driver = root.GetComponent<KojiAnimationDriver>();
            var tint = root.GetComponent<Koji3DStateTint>();
            for (int i = 0; i < 240 && koji.State != KojiState.Running; i++) yield return null;
            koji.Die(DeathCause.Hazard);
            yield return null; yield return null;
            Assert.AreEqual(KojiState.Dead, koji.State);
            Assert.AreEqual(KojiAnimState.Dead, driver.CurrentState);
            Assert.AreEqual(KojiAnimationDriver.StateId(KojiAnimState.Dead), driver.Animator.GetCurrentAnimatorStateInfo(0).shortNameHash);
            var motion = driver.Animator.GetCurrentAnimatorClipInfo(0);
            Assert.IsNotEmpty(motion);
            Debug.Log($"[KOJI3D-GAME] Ölüm: durum Dead → klip {motion[0].clip.name} (geçici eşleme), kırmızı ton {tint.IsTinted}");
            Assert.AreEqual("Fall", motion[0].clip.name, "Dead geçici olarak Fall klibini kullanır.");
            Assert.IsTrue(tint.IsTinted, "Ölümde kırmızı ton olmalı.");
            // LevelFlow gerçek zamanla (0,5 sn) bekler; kare sayısı değil süre beklenir.
            float t0 = Time.realtimeSinceStartup;
            while (koji.State == KojiState.Dead && Time.realtimeSinceStartup - t0 < 3f) yield return null;
            yield return null;
            Assert.AreNotEqual(KojiState.Dead, koji.State, "Yeniden başlama olmalı.");
            Assert.IsFalse(tint.IsTinted, "Yeniden başlayınca ton kalkmalı.");
        }

        /// <summary>
        /// Entegrasyon öncesi/sonrası karşılaştırma için: varsayılan görselle senaryolu koşunun fizik izini yazar
        /// (Logs/Koji3D/game_trace_&lt;etiket&gt;.txt; etiket KOJI_TRACE_LABEL ortam değişkeni).
        /// </summary>
        [UnityTest, Explicit("Fizik izi dökümü: -testFilter ile çalıştırın.")]
        public IEnumerator Physics_TraceDump()
        {
            var list = new List<Vector2>();
            yield return ScriptedRun(list, 300);
            string label = System.Environment.GetEnvironmentVariable("KOJI_TRACE_LABEL") ?? "current";
            string dir = Path.Combine(Application.dataPath, "../Logs/Koji3D");
            Directory.CreateDirectory(dir);
            File.WriteAllLines(Path.Combine(dir, $"game_trace_{label}.txt"),
                new[] { $"# mode {KojiVisualSwitcher.Label(switcher.Mode)}" }.Concat(
                    list.Select(p => p.x.ToString("R", System.Globalization.CultureInfo.InvariantCulture) + " " +
                                     p.y.ToString("R", System.Globalization.CultureInfo.InvariantCulture))));
        }

        // ------------------------------------------------------------------ Görsel kayıt (elle çalıştırılır)

        [UnityTest, Explicit("Game.unity ekran görüntüleri: -testFilter ile çalıştırın.")]
        public IEnumerator Capture_GameScreenshots()
        {
            string dir = Path.Combine(Application.dataPath, "../Logs/Koji3D/GameScreens");
            Directory.CreateDirectory(dir);
            var cam = Camera.main;
            var driver = Root3D.GetComponent<KojiAnimationDriver>();
            for (int i = 0; i < 240 && driver.CurrentState != KojiAnimState.Run; i++) yield return null;
            for (int i = 0; i < 7; i++) yield return null;
            Shot(cam, dir, "01_run_a"); for (int i = 0; i < 4; i++) yield return null; Shot(cam, dir, "02_run_b");
            koji.InjectIntent(new InputIntent(IntentType.Tap, Time.unscaledTime));
            for (int i = 0; i < 4; i++) yield return null; Shot(cam, dir, "03_rise");
            for (int i = 0; i < 60 && driver.CurrentState != KojiAnimState.Apex; i++) yield return null; Shot(cam, dir, "04_apex");
            koji.InjectIntent(new InputIntent(IntentType.Tap, Time.unscaledTime));
            for (int i = 0; i < 8; i++) yield return null; Shot(cam, dir, "05_flip_mid");
            for (int i = 0; i < 90 && driver.CurrentState != KojiAnimState.Fall; i++) yield return null; Shot(cam, dir, "06_fall");
            for (int i = 0; i < 90 && driver.CurrentState != KojiAnimState.Land; i++) yield return null; Shot(cam, dir, "07_land");
            for (int i = 0; i < 20; i++) yield return null;
            koji.InjectIntent(new InputIntent(IntentType.SwipeDown, Time.unscaledTime));
            yield return null; yield return null; Shot(cam, dir, "08_roll_start");
            for (int i = 0; i < 8; i++) yield return null; Shot(cam, dir, "09_roll_active");
            for (int i = 0; i < 60 && driver.CurrentState != KojiAnimState.RollEnd; i++) yield return null; Shot(cam, dir, "10_roll_end");
            for (int i = 0; i < 20; i++) yield return null;
            koji.Die(DeathCause.Hazard);
            for (int i = 0; i < 3; i++) yield return null; Shot(cam, dir, "11_dead");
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
