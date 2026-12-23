using System.Linq;
using KojiKaze.EditorTools;
using KojiKaze.EditorTools.FrameByFrame;
using KojiKaze.Player;
using KojiKaze.Presentation;
using KojiKaze.Presentation.SpriteFrames;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace KojiKaze.Tests
{
    /// <summary>
    /// G2 — kare kare altyapısı (yer tutucu karelerle). Standart, kareler, klipler, controller ve atlas paketlemesi.
    /// Önkoşul: G2 kurulumu (KOJI KAZE > Frame-by-Frame (G2) > Rebuild …) çalıştırılmış olmalı.
    /// </summary>
    public sealed class FrameByFrameEditModeTests
    {
        static KojiMovementSettings Movement =>
            AssetDatabase.LoadAssetAtPath<KojiMovementSettings>(PrototypeLevelBuilder.MovementSettingsPath);

        // ------------------------------------------------------------------ Standart

        [Test]
        public void Standard_PivotAndRotationCenters_MatchMovementSettings()
        {
            Assert.AreEqual(new Vector2(405f, 10f), SpriteFrameStandard.PivotPixels);
            Assert.AreEqual(0.6174f, SpriteFrameStandard.PivotNormalized.x, 1e-4f);
            Assert.AreEqual(0.0167f, SpriteFrameStandard.PivotNormalized.y, 1e-4f);

            var m = Movement;
            Assert.IsNotNull(m);
            var flip = SpriteFrameStandard.FlipCenter(m.bodySize.y);
            var roll = SpriteFrameStandard.RollCenter(m.RollHeight);
            Assert.AreEqual(405f, flip.x); Assert.AreEqual(364f, flip.y, 0.5f, "Flip merkezi (ART_PIPELINE §11.2)");
            Assert.AreEqual(405f, roll.x); Assert.AreEqual(477f, roll.y, 0.5f, "GroundRoll merkezi (§11.2)");
        }

        [Test]
        public void FlipKeyTimes_ReproduceEaseInOut_WithEqualAngleFrames()
        {
            var t = SpriteFrameMath.EaseInOutKeyTimes(8);
            float[] doc = { 0f, 0.221f, 0.326f, 0.416f, 0.5f, 0.584f, 0.674f, 0.779f };
            for (int k = 0; k < 8; k++)
            {
                Assert.AreEqual(doc[k], t[k], 1e-3f, $"kare {k}");
                Assert.AreEqual(k / 8f, SpriteFrameMath.EaseInOut(t[k]), 1e-4f);
            }
            Assert.AreEqual(0, SpriteFrameMath.IndexAt(t, 0f));
            Assert.AreEqual(0, SpriteFrameMath.IndexAt(t, 0.220f));
            Assert.AreEqual(1, SpriteFrameMath.IndexAt(t, 0.222f));
            Assert.AreEqual(7, SpriteFrameMath.IndexAt(t, 1f));
            Assert.AreEqual(3, SpriteFrameMath.LoopIndexAt(8, 2.4f));
            Assert.AreEqual(8f / (Mathf.PI * 0.8f), SpriteFrameMath.RollRate(8f, 0.8f), 1e-5f);
        }

        // ------------------------------------------------------------------ Kareler

        [Test]
        public void PlaceholderFrames_ShareCanvasPivotAndScale_AndStayInsideCanvas()
        {
            var frames = FrameRegistrationChecker.AnalyzeAll(PlaceholderFrameGenerator.FrameRoot, SpriteFrameStandard.FramePrefixPlaceholder);
            Assert.AreEqual(45, frames.Count, "Run 8 + Land 3 + Rise/Apex/Fall 6 + Flip 8 + RollStart 2 + RollActive 8 + RollEnd 2 + Slash 6 + Dead 2");
            foreach (var f in frames)
            {
                Assert.IsFalse(f.Empty, f.Path);
                Assert.AreEqual(SpriteFrameStandard.CanvasWidth, f.Width, f.Path);
                Assert.AreEqual(SpriteFrameStandard.CanvasHeight, f.Height, f.Path);
                Assert.IsFalse(f.TouchesEdge, f.Path + " tuvalden taşmamalı");

                var importer = (TextureImporter)AssetImporter.GetAtPath(f.Path);
                Assert.AreEqual(SpriteFrameStandard.PixelsPerUnit, importer.spritePixelsPerUnit, f.Path);
                Assert.IsFalse(importer.mipmapEnabled, f.Path);
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(f.Path);
                Assert.AreEqual(SpriteFrameStandard.PivotPixels.x, sprite.pivot.x, 1f, f.Path + " pivot x (≤ 1 px)");
                Assert.AreEqual(SpriteFrameStandard.PivotPixels.y, sprite.pivot.y, 1f, f.Path + " pivot y (≤ 1 px)");
                Assert.AreEqual(SpriteFrameStandard.CanvasWidth, sprite.rect.width, f.Path);
                Assert.AreEqual(SpriteFrameStandard.CanvasHeight, sprite.rect.height, f.Path);
            }
        }

        [Test]
        public void GroundClips_SoleOnGroundLine_WithinOnePixel()
        {
            foreach (var spec in SpriteFrameStandard.Clips.Where(c => c.GroundContact))
                for (int k = 0; k < spec.Frames; k++)
                {
                    var f = FrameRegistrationChecker.Analyze(PlaceholderFrameGenerator.FramePath(spec.FrameFolder, k));
                    Assert.LessOrEqual(Mathf.Abs(f.SoleDeviation), 1, $"{spec.Name} kare {k}: taban y={f.SoleY}");
                }
        }

        [Test]
        public void FlipAndRollFrames_AreDrawnAroundTheirRotationCenters()
        {
            var m = Movement;
            var flip = SpriteFrameStandard.FlipCenter(m.bodySize.y);
            var roll = SpriteFrameStandard.RollCenter(m.RollHeight);
            float rollR = m.RollHeight * 0.5f * SpriteFrameStandard.PixelsPerUnit;
            for (int k = 0; k < 8; k++)
            {
                // Top (karakter) yarıçapı sabit: dönüş merkezi etrafındaki kutunun dikey merkezi değişmez.
                var r = FrameRegistrationChecker.Analyze(PlaceholderFrameGenerator.FramePath("RollActive", k));
                Assert.AreEqual(SpriteFrameStandard.GroundY, r.SoleY, 1, "Top zemine oturur");
                Assert.LessOrEqual(r.Bounds.yMin, roll.y - rollR + 1f, "Top yarıçapı");
                var f = FrameRegistrationChecker.Analyze(PlaceholderFrameGenerator.FramePath("Flip", k));
                Assert.Less(f.SoleY, SpriteFrameStandard.GroundY, "Takla havada");
                Assert.IsFalse(f.TouchesEdge);
            }
            Assert.AreEqual(364f, flip.y, 0.5f);
        }

        // ------------------------------------------------------------------ Klipler ve controller

        [Test]
        public void Clips_ContainOnlySpriteCurve_NoTransformCurves_NoEvents()
        {
            foreach (var spec in SpriteFrameStandard.Clips)
            {
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>($"{G2FrameTestSetup.ClipFolder}/{spec.Name}.anim");
                Assert.IsNotNull(clip, spec.Name);
                Assert.AreEqual(0, AnimationUtility.GetCurveBindings(clip).Length, spec.Name + ": Transform/float eğrisi olmamalı");
                var refs = AnimationUtility.GetObjectReferenceCurveBindings(clip);
                Assert.AreEqual(1, refs.Length, spec.Name);
                Assert.AreEqual("", refs[0].path, spec.Name + ": eğri yalnızca sprite nesnesinde");
                Assert.AreEqual(typeof(SpriteRenderer), refs[0].type);
                Assert.AreEqual("m_Sprite", refs[0].propertyName);
                Assert.AreEqual(0, AnimationUtility.GetAnimationEvents(clip).Length, spec.Name + ": Animation Event olmamalı");

                var keys = AnimationUtility.GetObjectReferenceCurve(clip, refs[0]);
                Assert.AreEqual(spec.Frames + 1, keys.Length, spec.Name);
                var times = spec.KeyTimes();
                for (int k = 0; k < spec.Frames; k++)
                {
                    Assert.AreEqual(times[k] * spec.Length, keys[k].time, 1e-4f, $"{spec.Name} kare {k} zamanı");
                    Assert.AreEqual(SpriteFrameStandard.FrameName(SpriteFrameStandard.FramePrefixPlaceholder, spec.FrameFolder, k), keys[k].value.name);
                }
                Assert.AreEqual(spec.Length - 1f / SpriteClipBuilder.FrameRate, keys[spec.Frames].time, 1e-4f, spec.Name + " son anahtar");
                Assert.AreEqual(keys[spec.Frames - 1].value, keys[spec.Frames].value, spec.Name + " son anahtar son kareyi tutar");
                Assert.AreEqual(spec.Length, clip.length, 1e-4f, spec.Name + " klip uzunluğu");
                Assert.AreEqual(spec.Timing == SpriteClipTiming.Loop, AnimationUtility.GetAnimationClipSettings(clip).loopTime, spec.Name);
            }
        }

        [Test]
        public void Controller_HasEveryDriverState_NoTransitions_AndCorrectParameters()
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(G2FrameTestSetup.ControllerPath);
            Assert.IsNotNull(controller);
            CollectionAssert.AreEquivalent(new[] { "Progress", "RunRate", "RollRate" }, controller.parameters.Select(p => p.name).ToArray());

            var root = controller.layers[0].stateMachine;
            Assert.AreEqual(0, root.anyStateTransitions.Length);
            Assert.AreEqual(0, root.entryTransitions.Length);
            var subs = root.stateMachines.Select(s => s.stateMachine).ToArray();
            CollectionAssert.AreEquivalent(new[] { "Jump", "GroundRoll" }, subs.Select(s => s.name).ToArray());

            var all = root.states.Select(s => (s.state, group: (string)null))
                .Concat(subs.SelectMany(sm => sm.states.Select(s => (s.state, group: sm.name)))).ToList();
            foreach (var s in all) Assert.AreEqual(0, s.state.transitions.Length, s.state.name + ": geçiş oku olmamalı");

            foreach (KojiAnimState v in System.Enum.GetValues(typeof(KojiAnimState)))
            {
                string name = KojiAnimStateResolver.StateName(v);
                var found = all.FirstOrDefault(s => s.state.name == name);
                Assert.IsNotNull(found.state, name + " durumu yok");
                Assert.AreEqual(KojiAnimStateResolver.GroupName(v), found.group, name + " alt durum makinesi");
                Assert.AreEqual(KojiAnimStateResolver.IsProgressDriven(v), found.state.timeParameterActive, name + " ilerleme");
            }
            Assert.AreEqual("RunRate", all.First(s => s.state.name == "Run").state.speedParameter);
            Assert.AreEqual("RollRate", all.First(s => s.state.name == "RollActive").state.speedParameter);
            Assert.AreEqual("RollRate", all.First(s => s.state.name == "RollDrop").state.speedParameter);
            Assert.IsNotNull(all.FirstOrDefault(s => s.state.name == "Slash").state, "Slash klibi hazır (yetenek henüz yok)");
        }

        // ------------------------------------------------------------------ Atlas

        [Test]
        public void Atlases_PackedByUnity_FitTwoThousandFortyEight_OnePagePerClipGroup()
        {
            var reports = SpriteAtlasBuilder.PackAndReport(G2FrameTestSetup.AtlasFolder);
            Debug.Log("[KOJI-TEST] Atlas paketleme raporu (Unity, Android):\n" + SpriteAtlasBuilder.Format(reports));
            Assert.AreEqual(6, reports.Count);
            foreach (var r in reports)
            {
                Assert.AreEqual(r.ExpectedSprites, r.Sprites, r.Name + ": bütün kareler atlasta");
                Assert.AreEqual(1, r.Pages, r.Name + ": klip grubu tek sayfaya sığmalı (§11.6)");
                foreach (var p in r.PageSizes)
                {
                    Assert.LessOrEqual(p.x, SpriteAtlasBuilder.MaxAtlasSize, r.Name);
                    Assert.LessOrEqual(p.y, SpriteAtlasBuilder.MaxAtlasSize, r.Name);
                }
                Assert.LessOrEqual(r.MemoryAndroidBytes, (long)(1.79f * 1024 * 1024), r.Name + ": ≤ 2048² ASTC 6×6");
            }
        }
    }
}
