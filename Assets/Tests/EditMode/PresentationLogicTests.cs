using KojiKaze.Player;
using KojiKaze.Player.Abilities;
using KojiKaze.Presentation;
using KojiKaze.Scenery;
using NUnit.Framework;
using UnityEngine;

namespace KojiKaze.Tests
{
    /// <summary>Faz 04 sunum katmanının saf mantık testleri (sahne gerektirmez).</summary>
    public sealed class PresentationLogicTests
    {
        const float Dt = 1f / 60f;

        // ------------------------------------------------------------------ Durum eşlemesi

        [Test]
        public void Resolver_MapsGameStatesToAnimationStates()
        {
            const float apex = 1.5f;
            Assert.AreEqual(KojiAnimState.Run, KojiAnimStateResolver.Resolve(KojiState.Running, RollPhase.None, false, 0f, apex, false));
            Assert.AreEqual(KojiAnimState.Land, KojiAnimStateResolver.Resolve(KojiState.Running, RollPhase.None, false, 0f, apex, true));
            Assert.AreEqual(KojiAnimState.Rise, KojiAnimStateResolver.Resolve(KojiState.Airborne, RollPhase.None, false, 8f, apex, false));
            Assert.AreEqual(KojiAnimState.Apex, KojiAnimStateResolver.Resolve(KojiState.Airborne, RollPhase.None, false, 0.5f, apex, false));
            Assert.AreEqual(KojiAnimState.Fall, KojiAnimStateResolver.Resolve(KojiState.Airborne, RollPhase.None, false, -6f, apex, false));
            Assert.AreEqual(KojiAnimState.Flip, KojiAnimStateResolver.Resolve(KojiState.Airborne, RollPhase.None, true, 8f, apex, false));
            Assert.AreEqual(KojiAnimState.RollDrop, KojiAnimStateResolver.Resolve(KojiState.Rolling, RollPhase.Dropping, false, 0f, apex, false));
            Assert.AreEqual(KojiAnimState.RollStart, KojiAnimStateResolver.Resolve(KojiState.Rolling, RollPhase.Start, false, 0f, apex, false));
            Assert.AreEqual(KojiAnimState.RollActive, KojiAnimStateResolver.Resolve(KojiState.Rolling, RollPhase.Active, false, 0f, apex, false));
            Assert.AreEqual(KojiAnimState.RollEnd, KojiAnimStateResolver.Resolve(KojiState.Rolling, RollPhase.End, false, 0f, apex, false));
            Assert.AreEqual(KojiAnimState.Dead, KojiAnimStateResolver.Resolve(KojiState.Dead, RollPhase.Active, true, 3f, apex, true));
        }

        // ------------------------------------------------------------------ Squash & stretch

        [Test]
        public void Squash_MatchesFaz03Formula_15Percent_RecoversIn012Seconds()
        {
            var settings = ScriptableObject.CreateInstance<KojiPresentationSettings>();
            Assert.AreEqual(0.15f, settings.landSquashAmount, 1e-6f, "Varsayılan iniş sıkışması %15 olmalı.");
            Assert.AreEqual(0.12f, settings.landSquashRecoverTime, 1e-6f, "Varsayılan geri dönüş 0,12 sn olmalı.");
            Assert.AreEqual(0f, settings.jumpStretchAmount, 1e-6f, "Zıplama stretch'i varsayılan olarak kapalı olmalı.");

            var squash = new SquashStretch();
            squash.TriggerLand();

            // Faz 03 KojiGrayboxVisual: landSquash = MoveTowards(landSquash, 0, dt / 0.12); squash = landSquash * 0.15
            float reference = 1f;
            for (int frame = 0; frame < 12; frame++)
            {
                reference = Mathf.MoveTowards(reference, 0f, Dt / 0.12f);
                float expected = reference * 0.15f;
                Vector2 scale = squash.Tick(Dt, KojiState.Running, settings);
                Assert.AreEqual(1f + expected, scale.x, 1e-5f, $"kare {frame}: genişlik");
                Assert.AreEqual(1f - expected, scale.y, 1e-5f, $"kare {frame}: yükseklik");
            }

            Vector2 after = squash.Tick(Dt, KojiState.Running, settings);
            Assert.AreEqual(Vector2.one, after, "0,12 sn sonunda ölçek normale dönmeli.");
            Object.DestroyImmediate(settings);
        }

        [Test]
        public void Squash_IsNotShownInAir_AndStretchIsOffByDefault()
        {
            var settings = ScriptableObject.CreateInstance<KojiPresentationSettings>();
            var squash = new SquashStretch();
            squash.TriggerLand();
            squash.TriggerJump();
            Assert.AreEqual(Vector2.one, squash.Tick(Dt, KojiState.Airborne, settings));

            settings.jumpStretchAmount = 0.1f;
            squash.TriggerJump();
            Vector2 s = squash.Tick(Dt, KojiState.Airborne, settings);
            Assert.Greater(s.y, 1f, "Açıldığında zıplama stretch'i dikey uzatmalı.");
            Assert.Less(s.x, 1f);
            Object.DestroyImmediate(settings);
        }

        // ------------------------------------------------------------------ Atkı / kafa bandı zinciri

        [Test]
        public void Scarf_WhileRunning_TrailsBehind_WithBoundedLength()
        {
            var cfg = ClothChainSettings.DefaultScarf();
            Assert.That(cfg.points, Is.InRange(6, 10), "Atkı 6–10 noktalı olmalı.");
            var solver = new ClothChainSolver(cfg);
            Vector2 anchor = new Vector2(0f, 1.1f);
            solver.Reset(anchor);

            for (int i = 0; i < 180; i++)
            {
                anchor.x += 8f * Dt; // koşu hızı
                solver.Step(anchor, Dt, 0f);
            }

            var p = solver.Positions;
            float length = 0f;
            for (int i = 1; i < p.Length; i++)
            {
                float seg = Vector2.Distance(p[i], p[i - 1]);
                Assert.That(seg, Is.InRange(cfg.segmentLength - 1e-4f, cfg.segmentLength * (1f + cfg.maxStretch) + 1e-4f));
                Assert.LessOrEqual(p[i].x, anchor.x + cfg.behindMargin + 1e-4f, "Atkı Koji'nin önüne geçmemeli.");
                length += seg;
            }
            Assert.Less(p[p.Length - 1].x, anchor.x - cfg.RestLength * 0.6f, "Koşarken atkı arkaya doğru uzanmalı.");
            Assert.LessOrEqual(length, cfg.RestLength * (1f + cfg.maxStretch) + 1e-3f);
        }

        [Test]
        public void Chain_NeverGoesBelowFloor_AndStaysFinite()
        {
            var cfg = ClothChainSettings.DefaultScarf();
            var solver = new ClothChainSolver(cfg);
            Vector2 anchor = new Vector2(0f, 0.1f); // yerde takla: bağlantı zemine çok yakın
            solver.Reset(anchor);
            for (int i = 0; i < 240; i++)
            {
                anchor.x += 8f * Dt;
                anchor.y = 0.1f + 0.3f * Mathf.Sin(i * 0.4f);
                solver.Step(anchor, Dt, 0f);
                for (int k = 1; k < solver.Count; k++)
                {
                    var q = solver.Positions[k];
                    Assert.IsFalse(float.IsNaN(q.x) || float.IsNaN(q.y));
                    Assert.GreaterOrEqual(q.y, cfg.floorOffset - 1e-4f, "Zincir zeminin altına geçmemeli.");
                }
            }
        }

        [Test]
        public void Chain_TeleportedAnchor_ResetsInsteadOfStretching()
        {
            var cfg = ClothChainSettings.DefaultScarf();
            var solver = new ClothChainSolver(cfg);
            solver.Reset(new Vector2(150f, 1f));
            solver.Step(new Vector2(0f, 1f), Dt, null); // yeniden doğma
            foreach (var q in solver.Positions)
                Assert.Less(Vector2.Distance(q, new Vector2(0f, 1f)), cfg.RestLength * 1.2f);
        }

        [Test]
        public void HeadbandTails_AreShorter_AndMoveLessThanScarf()
        {
            var scarfCfg = ClothChainSettings.DefaultScarf();
            var tailCfg = ClothChainSettings.DefaultHeadbandTail();
            Assert.Less(tailCfg.RestLength, scarfCfg.RestLength * 0.5f, "Kafa bandı uçları kısa olmalı.");

            float scarfMotion = TipMotion(scarfCfg);
            float tailMotion = TipMotion(tailCfg);
            Assert.Less(tailMotion, scarfMotion * 0.5f,
                $"Kafa bandı uçları daha küçük hareket etmeli (uç: {tailMotion:F3}, atkı: {scarfMotion:F3}).");
        }

        static float TipMotion(ClothChainSettings cfg)
        {
            // Zıplama benzeri dikey hareket + koşu: ucun bağlantıya göre konumunun toplam değişimi.
            var solver = new ClothChainSolver(cfg);
            Vector2 anchor = new Vector2(0f, 1.1f);
            solver.Reset(anchor);
            Vector2 lastRel = Vector2.zero;
            float total = 0f;
            for (int i = 0; i < 300; i++)
            {
                anchor.x += 8f * Dt;
                anchor.y = 1.1f + 2.5f * Mathf.Abs(Mathf.Sin(i * Dt * Mathf.PI / 0.75f));
                solver.Step(anchor, Dt, null);
                Vector2 rel = solver.Positions[solver.Count - 1] - anchor;
                if (i > 60) total += (rel - lastRel).magnitude;
                lastRel = rel;
            }
            return total;
        }

        // ------------------------------------------------------------------ Parallax

        [Test]
        public void Parallax_CoversView_On16x10_20x9_4x3()
        {
            var camGo = new GameObject("TestCamera");
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5.5f;

            var layerGo = new GameObject("Layer");
            var tile = new GameObject("Tile").transform;
            tile.SetParent(layerGo.transform, false);
            var layer = layerGo.AddComponent<ParallaxLayer>();

            float[] aspects = { 16f / 10f, 20f / 9f, 4f / 3f };
            float[] follows = { 0.9f, 0.65f, 0.4f };
            float[] widths = { 18f, 14f, 11f };
            try
            {
                for (int l = 0; l < follows.Length; l++)
                {
                    layerGo.transform.position = Vector3.zero;
                    layer.Configure(follows[l], 0.7f, widths[l], tile, -12f);
                    foreach (float aspect in aspects)
                    {
                        cam.aspect = aspect;
                        float halfW = 5.5f * aspect;
                        for (float x = -25f; x < 200f; x += 0.37f)
                        {
                            cam.transform.position = new Vector3(x, 2.75f + Mathf.Sin(x) * 2f, -10f);
                            layer.UpdateLayer(cam, new Vector2(6f, 2.75f));
                            Assert.LessOrEqual(layer.CoveredLeft, x - halfW + 1e-3f, $"sol boşluk: oran {aspect:F2}, x {x:F1}");
                            Assert.GreaterOrEqual(layer.CoveredRight, x + halfW - 1e-3f, $"sağ boşluk: oran {aspect:F2}, x {x:F1}");
                            Assert.LessOrEqual(layer.CoveredBottom, cam.transform.position.y - 5.5f, "alt boşluk");
                        }
                    }
                }
            }
            finally
            {
                Object.DestroyImmediate(layerGo);
                Object.DestroyImmediate(camGo);
            }
        }

        [Test]
        public void ParallaxMath_FollowFactorsMoveLayersAtExpectedRate()
        {
            Assert.AreEqual(9f, ParallaxMath.LayerPosition(0f, 16f, 6f, 0.9f), 1e-5f);
            Assert.AreEqual(0f, ParallaxMath.LayerPosition(0f, 16f, 6f, 0f), 1e-5f);
            Assert.AreEqual(3, ParallaxMath.TilesNeeded(24.4f, 14f));
            Assert.AreEqual(-1, ParallaxMath.FirstTileIndex(-0.1f, 0f, 10f));
        }
    }
}
