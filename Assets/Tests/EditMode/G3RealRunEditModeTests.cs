using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using KojiKaze.EditorTools.FrameByFrame;
using KojiKaze.Presentation.SpriteFrames;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.TestTools;

namespace KojiKaze.Tests
{
    /// <summary>
    /// G3 — gerçek Run kareleri için araçlar. Araç testleri her zaman çalışır; gerçek karelere bağlı testler kareler
    /// gelene kadar atlanır (Ignore). Testler görsel üretmez; dışa aktarma testi küçük sayı dizileriyle yapılır.
    /// </summary>
    public sealed class G3RealRunEditModeTests
    {
        static bool RealRunPresent =>
            G3RealRunSetup.MasterFrames.HasAll("Run", 8) || G3RealRunSetup.RealFrames.HasAll("Run", 8);

        static bool G3Built => File.Exists(G3RealRunSetup.ControllerPath) && File.Exists(G3RealRunSetup.TestScenePath);

        // ------------------------------------------------------------------ Araçlar (kare gerekmez)

        [Test]
        public void Halve_PadsOddHeightAtBottom_AndUsesPremultipliedAlpha()
        {
            // 2 × 3 (alttan yukarı): alt satır opak kırmızı, orta satır yarı saydam beyaz + saydam siyah, üst satır saydam.
            var src = new[]
            {
                new Color32(255, 0, 0, 255), new Color32(255, 0, 0, 255),
                new Color32(255, 255, 255, 128), new Color32(0, 0, 0, 0),
                new Color32(0, 0, 0, 0), new Color32(0, 0, 0, 0),
            };
            var dst = MasterFrameExporter.Halve(src, 2, 3, out int w, out int h);
            Assert.AreEqual(1, w);
            Assert.AreEqual(2, h, "Tek yükseklik alta 1 saydam satırla tamamlanır");
            // Alt çıktı = [ek saydam satır + kırmızı satır] → kırmızı, alfa %50.
            Assert.AreEqual(new Color32(255, 0, 0, 128), dst[0]);
            // Üst çıktı = [yarı beyaz + saydam siyah + 2 saydam] → renk beyaz kalır (siyah karışmaz), alfa ≈ %12,5.
            Assert.AreEqual(255, dst[1].r); Assert.AreEqual(255, dst[1].g); Assert.AreEqual(255, dst[1].b);
            Assert.AreEqual(32, dst[1].a);
        }

        [Test]
        public void Halve_MapsMasterSoleAndPivot_ToUnityStandard()
        {
            // Ana tuval ölçüsünde sayı dizisi: x 800–820, y 1100–1179 (üstten) opak blok = ayak; görsel değildir.
            int W = MasterFrameExporter.MasterWidth, H = MasterFrameExporter.MasterHeight;
            var src = new Color32[W * H];
            for (int yTop = 1100; yTop <= MasterFrameExporter.MasterSoleRow; yTop++)
            for (int x = 800; x <= 820; x++)
                src[(H - 1 - yTop) * W + x] = new Color32(10, 10, 10, 255);
            var dst = MasterFrameExporter.Halve(src, W, H, out int w, out int h);
            Assert.AreEqual(SpriteFrameStandard.CanvasWidth, w);
            Assert.AreEqual(SpriteFrameStandard.CanvasHeight, h);

            int lowestTop = -1, minX = int.MaxValue, maxX = -1;
            for (int y = 0; y < h && lowestTop < 0; y++)
            for (int x = 0; x < w; x++)
                if (dst[y * w + x].a >= FrameRegistrationChecker.OpaqueAlpha) { lowestTop = h - 1 - y; break; }
            for (int x = 0; x < w; x++)
                if (dst[(h - 1 - lowestTop) * w + x].a >= FrameRegistrationChecker.OpaqueAlpha) { minX = Mathf.Min(minX, x); maxX = Mathf.Max(maxX, x); }
            Assert.AreEqual(SpriteFrameStandard.GroundY, lowestTop + 1, "Ana tuval taban satırı 1179 → Unity zemini 590");
            Assert.AreEqual(SpriteFrameStandard.PivotX, (minX + maxX + 1) / 2, "Ana tuval x 810 → Unity pivotu 405");
        }

        [Test]
        public void Sources_OnlyRunIsReal_OtherClipsUsePlaceholders()
        {
            Assert.AreEqual(G3RealRunSetup.RealFrameRoot, G3RealRunSetup.SourceFor("Run").Root);
            Assert.AreEqual("Koji_", G3RealRunSetup.SourceFor("Run").Prefix);
            foreach (var spec in SpriteFrameStandard.Clips.Where(c => c.Atlas != "Run"))
                Assert.AreEqual(PlaceholderFrameGenerator.FrameRoot, G3RealRunSetup.SourceFor(spec.FrameFolder).Root, spec.Name);

            var targets = G3RealRunSetup.AtlasTargets();
            Assert.AreEqual(6, targets.Count);
            Assert.AreEqual("Assets/Art/Characters/Koji/Atlases/KojiAtlas_Run.spriteatlasv2", targets.Single(t => t.Group == "Run").Path);
            foreach (var t in targets.Where(t => t.Group != "Run"))
            {
                StringAssert.StartsWith(G2FrameTestSetup.AtlasFolder + "/KojiPH_Atlas_", t.Path, "G2 yer tutucu atlası olduğu gibi kullanılır");
                Assert.IsTrue(File.Exists(t.Path), t.Path);
            }
        }

        [Test]
        public void ExpectedFileNames_FollowStandard()
        {
            CollectionAssert.AreEqual(
                Enumerable.Range(0, 8).Select(k => $"ArtSource/Koji/Frames/Run/Koji_Run_{k:00}.png").ToArray(),
                G3RealRunSetup.ExpectedFiles(G3RealRunSetup.MasterFrames).ToArray());
            CollectionAssert.AreEqual(
                Enumerable.Range(0, 8).Select(k => $"Assets/Art/Characters/Koji/Frames/Run/Koji_Run_{k:00}.png").ToArray(),
                G3RealRunSetup.ExpectedFiles(G3RealRunSetup.RealFrames).ToArray());
        }

        [Test]
        public void Preflight_WithoutRealFrames_FailsWithExpectedPaths_AndCreatesNothing()
        {
            if (RealRunPresent) Assert.Ignore("Gerçek Run kareleri mevcut.");
            var p = G3RealRunSetup.Check();
            Assert.IsFalse(p.Ok);
            Assert.IsNull(p.Source);
            Assert.IsTrue(p.Errors.Any(e => e.Contains("ArtSource/Koji/Frames/Run/Koji_Run_00..07.png") &&
                                            e.Contains("Assets/Art/Characters/Koji/Frames/Run/Koji_Run_00..07.png")), p.Format());
            LogAssert.Expect(LogType.Error, new Regex("Kurulum yapılmadı"));
            Assert.IsFalse(G3RealRunSetup.Run(), "Kare yokken kurulum yapılmaz");
            Assert.IsFalse(File.Exists(G3RealRunSetup.ControllerPath));
            Assert.IsFalse(File.Exists(G3RealRunSetup.TestScenePath));
            Assert.IsFalse(Directory.Exists(G3RealRunSetup.AtlasFolder));
        }

        // ------------------------------------------------------------------ Gerçek kareler (gelince)

        [Test]
        public void RealRunFrames_PassPreflight()
        {
            if (!RealRunPresent) Assert.Ignore("Gerçek Run kareleri henüz yok.");
            var p = G3RealRunSetup.Check();
            Debug.Log("[KOJI-TEST]\n" + p.Format());
            Assert.IsTrue(p.Ok, p.Format());
        }

        [Test]
        public void RealRunFrames_ImportedWithStandardSettings()
        {
            if (!G3Built) Assert.Ignore("G3 kurulumu henüz yapılmadı.");
            foreach (var path in G3RealRunSetup.ExpectedFiles(G3RealRunSetup.RealFrames))
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                Assert.AreEqual(SpriteFrameStandard.PixelsPerUnit, importer.spritePixelsPerUnit, path);
                Assert.IsFalse(importer.mipmapEnabled, path);
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                Assert.AreEqual(SpriteFrameStandard.PivotPixels.x, sprite.pivot.x, 1f, path);
                Assert.AreEqual(SpriteFrameStandard.PivotPixels.y, sprite.pivot.y, 1f, path);
            }
        }

        [Test]
        public void G3Controller_RunUsesRealFrames_OthersUsePlaceholders_NoTransitions()
        {
            if (!G3Built) Assert.Ignore("G3 kurulumu henüz yapılmadı.");
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(G3RealRunSetup.ControllerPath);
            foreach (var spec in SpriteFrameStandard.Clips)
            {
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>($"{G3RealRunSetup.ClipFolder}/{spec.Name}.anim");
                Assert.IsNotNull(clip, spec.Name);
                Assert.AreEqual(0, AnimationUtility.GetAnimationEvents(clip).Length, spec.Name);
                Assert.AreEqual(0, AnimationUtility.GetCurveBindings(clip).Length, spec.Name);
                var keys = AnimationUtility.GetObjectReferenceCurve(clip, SpriteClipBuilder.SpriteBinding);
                string prefix = spec.Atlas == "Run" ? "Koji_" : "KojiPH_";
                foreach (var key in keys) StringAssert.StartsWith(prefix + spec.FrameFolder + "_", key.value.name, spec.Name);
                Assert.AreEqual(spec.Length, clip.length, 1e-4f, spec.Name);
            }
            var root = controller.layers[0].stateMachine;
            Assert.AreEqual(0, root.anyStateTransitions.Length);
            Assert.AreEqual("RunRate", root.states.Single(s => s.state.name == "Run").state.speedParameter);
        }

        [Test]
        public void G3RunAtlas_OnePage_WithinMemoryBudget()
        {
            if (!G3Built) Assert.Ignore("G3 kurulumu henüz yapılmadı.");
            var reports = SpriteAtlasBuilder.PackAndReport(G3RealRunSetup.AtlasTargets());
            Debug.Log("[KOJI-TEST] G3 atlas raporu:\n" + SpriteAtlasBuilder.Format(reports));
            var run = reports.Single(r => r.Name == "KojiAtlas_Run");
            Assert.AreEqual(8, run.Sprites);
            Assert.AreEqual(1, run.Pages, "Run tek sayfaya sığmalı");
            Assert.LessOrEqual(run.MemoryAndroidBytes, (long)(1.79f * 1024 * 1024));
        }
    }
}
