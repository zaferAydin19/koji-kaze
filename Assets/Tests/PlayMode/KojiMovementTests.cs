using System;
using System.Collections;
using System.Collections.Generic;
using KojiKaze.Gameplay.Prototype;
using KojiKaze.Obstacles;
using KojiKaze.Player;
using KojiKaze.Player.Abilities;
using KojiKaze.Player.Input;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace KojiKaze.Tests
{
    /// <summary>
    /// Hibrit motor + yeteneklerin gerçek Unity fiziğiyle davranış testleri.
    /// Her kare tam 1/60 sn ilerler (kare başına tek fizik adımı), böylece sonuçlar tekrarlanabilir.
    /// </summary>
    public sealed class KojiMovementTests
    {
        const float Dt = 1f / 60f;

        KojiMovementSettings movement;
        KojiInputSettings input;
        readonly List<Object> created = new List<Object>();
        float previousFixedDelta;

        [SetUp]
        public void SetUp()
        {
            previousFixedDelta = Time.fixedDeltaTime;
            Time.fixedDeltaTime = Dt;
            Time.captureDeltaTime = Dt;

            movement = ScriptableObject.CreateInstance<KojiMovementSettings>();
            input = ScriptableObject.CreateInstance<KojiInputSettings>();
            input.enableKeyboard = false;
            input.enableMouse = false;
            created.Add(movement);
            created.Add(input);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var o in created)
                if (o != null) Object.Destroy(o);
            created.Clear();
            Time.captureDeltaTime = 0f;
            Time.fixedDeltaTime = previousFixedDelta;
        }

        // ------------------------------------------------------------ yardımcılar

        void Ground(float left, float right)
        {
            var (c, s) = GrayboxFactory.FromEdges(left, -3f, right, 0f);
            created.Add(GrayboxFactory.CreateSolid("Ground", null, c, s, Color.gray, null));
        }

        void LowObstacle(float left, float right)
        {
            var (c, s) = GrayboxFactory.FromEdges(left, GrayboxTestLevel.LowObstacleBottom, right, GrayboxTestLevel.LowObstacleTop);
            created.Add(GrayboxFactory.CreateHazard("Low", null, c, s, HazardKind.Low, null).gameObject);
        }

        void Spike(float x)
        {
            float h = GrayboxTestLevel.SpikeSize;
            var (c, s) = GrayboxFactory.FromEdges(x - h * 0.5f, 0f, x + h * 0.5f, h);
            created.Add(GrayboxFactory.CreateHazard("Spike", null, c, s, HazardKind.Ground, null).gameObject);
        }

        void Wall(float x)
        {
            var (c, s) = GrayboxFactory.FromEdges(x, 0f, x + 1f, 4f);
            created.Add(GrayboxFactory.CreateSolid("Wall", null, c, s, Color.gray, null));
        }

        KojiController SpawnKoji(float x = 0f)
        {
            var koji = GrayboxFactory.CreateKoji(new Vector2(x, 0.05f), movement, input, null);
            created.Add(koji.gameObject);
            return koji;
        }

        static IEnumerator Steps(int count)
        {
            for (int i = 0; i < count; i++) yield return new WaitForFixedUpdate();
        }

        static IEnumerator StepUntil(Func<bool> condition, int maxSteps = 600)
        {
            for (int i = 0; i < maxSteps && !condition(); i++) yield return new WaitForFixedUpdate();
        }

        static void Tap(KojiController koji) => koji.InjectIntent(new InputIntent(IntentType.Tap, Time.unscaledTime));

        static void SwipeDown(KojiController koji, bool converts = false) =>
            koji.InjectIntent(new InputIntent(IntentType.SwipeDown, Time.unscaledTime, converts));

        IEnumerator Settle(KojiController koji)
        {
            yield return StepUntil(() => koji.State == KojiState.Running && koji.Motor.IsGrounded, 120);
            Assert.AreEqual(KojiState.Running, koji.State, "Koji yere oturmalı.");
        }

        // ------------------------------------------------------------ koşu ve zıplama

        [UnityTest]
        public IEnumerator Run_IsConstantSpeed()
        {
            Ground(-10f, 200f);
            var koji = SpawnKoji();
            yield return Settle(koji);

            float x0 = koji.Motor.Position.x;
            yield return Steps(60);
            float distance = koji.Motor.Position.x - x0;

            Assert.AreEqual(movement.runSpeed, distance, 0.15f, "1 saniyede koşu hızı kadar yol alınmalı.");
            Assert.AreEqual(KojiState.Running, koji.State);
        }

        [UnityTest]
        public IEnumerator Tap_StartsJumpInSameFrame()
        {
            Ground(-10f, 200f);
            var koji = SpawnKoji();
            yield return Settle(koji);

            Tap(koji);
            Assert.AreEqual(KojiState.Airborne, koji.State, "Dokunuş anında zıplamalı (OD-01).");
            Assert.Greater(koji.Motor.Velocity.y, movement.JumpVelocity * 0.99f);
        }

        [UnityTest]
        public IEnumerator Jump_ApexHeight_IsConsistent_Over50Jumps()
        {
            Ground(-10f, 2000f);
            var koji = SpawnKoji();
            yield return Settle(koji);

            var apexes = new List<float>();
            var airtimes = new List<float>();
            for (int i = 0; i < 50; i++)
            {
                yield return Settle(koji);
                yield return Steps(2);
                float groundY = koji.Motor.Position.y;
                Tap(koji);
                float maxY = groundY;
                int steps = 0;
                while (koji.State == KojiState.Airborne && steps < 300)
                {
                    yield return new WaitForFixedUpdate();
                    steps++;
                    maxY = Mathf.Max(maxY, koji.Motor.Position.y);
                }
                apexes.Add(maxY - groundY);
                airtimes.Add(steps * Dt);
            }

            float min = float.MaxValue, max = float.MinValue, sum = 0f;
            foreach (float a in apexes) { min = Mathf.Min(min, a); max = Mathf.Max(max, a); sum += a; }
            float mean = sum / apexes.Count;
            float spread = (max - min) / mean;
            float airtime = 0f;
            foreach (float t in airtimes) airtime += t;
            airtime /= airtimes.Count;

            Debug.Log($"[KOJI-TEST] Zıplama tepe yüksekliği: ort {mean:F3}, min {min:F3}, max {max:F3}, " +
                      $"fark %{spread * 100f:F2} (hedef {movement.jumpHeight}), hava süresi {airtime:F3} sn, " +
                      $"yatay mesafe {airtime * movement.runSpeed:F2} birim");
            Assert.LessOrEqual(spread, 0.01f, "Faz 03 kriteri 1: 50 zıplamada tepe farkı ≤ %1.");
        }

        [UnityTest]
        public IEnumerator Jump_OverSpike_Survives_AndWithoutJump_Dies()
        {
            Ground(-10f, 200f);
            Spike(10f);
            var koji = SpawnKoji();
            yield return Settle(koji);
            yield return StepUntil(() => koji.Motor.Position.x >= 7.3f);
            Tap(koji);
            yield return StepUntil(() => koji.Motor.Position.x >= 14f || koji.State == KojiState.Dead);
            Assert.AreNotEqual(KojiState.Dead, koji.State, "Zamanında zıplayınca dikenin üstünden geçilmeli.");

            koji.Respawn(new Vector2(0f, 0.05f));
            yield return Settle(koji);
            yield return StepUntil(() => koji.Motor.Position.x >= 14f || koji.State == KojiState.Dead);
            Assert.AreEqual(KojiState.Dead, koji.State);
            Assert.AreEqual(DeathCause.Hazard, koji.LastDeathCause);
        }

        [UnityTest]
        public IEnumerator Coyote_AllowsJumpJustAfterLeavingEdge()
        {
            Ground(-10f, 10f);
            var koji = SpawnKoji();
            yield return Settle(koji);
            yield return StepUntil(() => koji.State == KojiState.Airborne);
            yield return Steps(2); // ~0,033 sn < 0,08 sn
            bool jumped = false;
            koji.Jumped += () => jumped = true;
            Tap(koji);
            Assert.IsTrue(jumped, "Kenardan düştükten hemen sonra zıplanabilmeli (coyote time).");
        }

        [UnityTest]
        public IEnumerator JumpBuffer_TapJustBeforeLanding_JumpsOnLanding()
        {
            Ground(-10f, 200f);
            var koji = SpawnKoji();
            yield return Settle(koji);
            Tap(koji);
            yield return StepUntil(() => koji.Motor.Velocity.y < 0f &&
                                         koji.Motor.EstimateTimeToGround(0.1f) <= 0.07f);

            int jumps = 0;
            koji.Jumped += () => jumps++;
            Tap(koji);
            Assert.AreEqual(0, jumps, "Havada zıplama olmamalı.");
            Assert.IsFalse(koji.Flip.IsFlipping, "Yere çok yakınken takla yerine inişte zıplama tamponlanmalı.");

            yield return Steps(10);
            Assert.AreEqual(1, jumps, "İner inmez tamponlanan zıplama gerçekleşmeli.");
        }

        // ------------------------------------------------------------ takla (flip)

        [UnityTest]
        public IEnumerator SecondTapInAir_Flips_WhenUnlocked()
        {
            Ground(-10f, 200f);
            var koji = SpawnKoji();
            yield return Settle(koji);
            Tap(koji);
            yield return Steps(8);
            float vyBefore = koji.Motor.Velocity.y;
            Tap(koji);
            Assert.IsTrue(koji.Flip.IsFlipping);
            Assert.AreEqual(vyBefore, koji.Motor.Velocity.y, 1e-4f, "Takla varsayılan olarak zıplama yayını değiştirmez.");

            yield return Steps(25);
            Tap(koji); // ikinci takla: hava süresi başına 1
            Assert.IsFalse(koji.Flip.IsFlipping);
        }

        [UnityTest]
        public IEnumerator SecondTapInAir_DoesNothing_WhenLocked()
        {
            movement.flipUnlocked = false;
            Ground(-10f, 200f);
            var koji = SpawnKoji();
            yield return Settle(koji);
            Tap(koji);
            yield return Steps(8);
            float vyBefore = koji.Motor.Velocity.y;
            Tap(koji);
            Assert.IsFalse(koji.Flip.IsFlipping);
            Assert.AreEqual(KojiState.Airborne, koji.State);
            Assert.AreEqual(vyBefore, koji.Motor.Velocity.y, 1e-4f, "Takla kapalıyken özel hareket olmamalı (OD-01).");
        }

        // ------------------------------------------------------------ yerde takla

        [UnityTest]
        public IEnumerator SwipeDown_ShrinksBodyInSameFrame()
        {
            Ground(-10f, 200f);
            var koji = SpawnKoji();
            yield return Settle(koji);

            SwipeDown(koji);
            Assert.AreEqual(KojiState.Rolling, koji.State);
            Assert.IsTrue(koji.Motor.IsCrouched);
            var body = koji.GetComponent<BoxCollider2D>();
            float visibleHeight = body.size.y + 2f * body.edgeRadius;
            Assert.AreEqual(movement.RollHeight, visibleHeight, 1e-3f);

            float x0 = koji.Motor.Position.x;
            yield return StepUntil(() => koji.State != KojiState.Rolling);
            float rollDistance = koji.Motor.Position.x - x0;
            Debug.Log($"[KOJI-TEST] Yerde takla mesafesi {rollDistance:F2} birim");
            Assert.AreEqual(KojiState.Running, koji.State);
            Assert.IsFalse(koji.Motor.IsCrouched);
            Assert.AreEqual(movement.runSpeed * movement.RollTotalDuration, rollDistance, 0.3f,
                "Yerde takla koşuyu kesmemeli; mesafe = koşu hızı × süre.");
        }

        [UnityTest]
        public IEnumerator Roll_UnderLowObstacle_Survives_AndWithoutRoll_Dies()
        {
            Ground(-10f, 200f);
            LowObstacle(9.4f, 10.6f);
            var koji = SpawnKoji();
            yield return Settle(koji);
            yield return StepUntil(() => koji.Motor.Position.x >= 8f);
            SwipeDown(koji);
            yield return StepUntil(() => koji.Motor.Position.x >= 14f || koji.State == KojiState.Dead);
            Assert.AreNotEqual(KojiState.Dead, koji.State, "Yerde taklayla alçak engelin altından geçilmeli.");

            koji.Respawn(new Vector2(0f, 0.05f));
            yield return Settle(koji);
            yield return StepUntil(() => koji.Motor.Position.x >= 14f || koji.State == KojiState.Dead);
            Assert.AreEqual(KojiState.Dead, koji.State);
            Assert.AreEqual(DeathCause.Hazard, koji.LastDeathCause);
        }

        [UnityTest]
        public IEnumerator TapAndSwipe_SameFrame_OnlyOneMoveStarts()
        {
            Ground(-10f, 200f);
            var koji = SpawnKoji();
            yield return Settle(koji);

            int starts = 0;
            koji.Jumped += () => starts++;
            koji.RollStarted += () => starts++;

            Tap(koji);
            SwipeDown(koji);
            Assert.AreEqual(1, starts, "Zıplama ve yerde takla aynı anda başlamamalı.");
            Assert.AreEqual(KojiState.Airborne, koji.State);
            Assert.IsFalse(koji.Motor.IsCrouched);
        }

        [UnityTest]
        public IEnumerator FullScreenConversion_TurnsJumpIntoRoll()
        {
            Ground(-10f, 200f);
            var koji = SpawnKoji();
            yield return Settle(koji);

            float groundY = koji.Motor.Position.y;
            Tap(koji);
            yield return Steps(3); // ~50 ms: parmağın kaydırma eşiğini geçme süresi
            SwipeDown(koji, converts: true);
            Assert.AreEqual(KojiState.Rolling, koji.State);
            Assert.AreEqual(RollPhase.Dropping, koji.Roll.Phase);
            Assert.IsTrue(koji.Motor.IsCrouched);

            float maxY = koji.Motor.Position.y;
            int dropSteps = 0;
            while (koji.Roll.Phase == RollPhase.Dropping && dropSteps < 120)
            {
                yield return new WaitForFixedUpdate();
                dropSteps++;
                maxY = Mathf.Max(maxY, koji.Motor.Position.y);
            }
            Debug.Log($"[KOJI-TEST] Seçenek A mini sıçrama: en yüksek {maxY - groundY:F2} birim, yere dönüş {dropSteps * Dt:F3} sn (dönüşüm 3 kare sonra)");
            Assert.AreEqual(RollPhase.Start, koji.Roll.Phase);
            Assert.Less(maxY - groundY, 1.0f);
        }

        [UnityTest]
        public IEnumerator LongTunnel_ExtendUntilClear_Survives()
        {
            movement.allowChainRoll = false;
            movement.ceilingBehavior = RollCeilingBehavior.ExtendUntilClear;
            Ground(-10f, 200f);
            LowObstacle(10f, 20f);
            var koji = SpawnKoji();
            yield return Settle(koji);
            yield return StepUntil(() => koji.Motor.Position.x >= 8.5f);
            SwipeDown(koji);
            yield return StepUntil(() => koji.Motor.Position.x >= 24f || koji.State == KojiState.Dead);
            Assert.AreNotEqual(KojiState.Dead, koji.State, "OD-31 A: tünel bitene kadar yerde takla uzamalı.");
            Assert.Greater(koji.Roll.Extension + 0.0001f, 0f);
        }

        [UnityTest]
        public IEnumerator LongTunnel_StandUpAnyway_Dies()
        {
            movement.allowChainRoll = false;
            movement.ceilingBehavior = RollCeilingBehavior.StandUpAnyway;
            Ground(-10f, 200f);
            LowObstacle(10f, 20f);
            var koji = SpawnKoji();
            yield return Settle(koji);
            yield return StepUntil(() => koji.Motor.Position.x >= 8.5f);
            SwipeDown(koji);
            yield return StepUntil(() => koji.Motor.Position.x >= 24f || koji.State == KojiState.Dead);
            Assert.AreEqual(KojiState.Dead, koji.State);
        }

        [UnityTest]
        public IEnumerator LongTunnel_ChainRoll_Survives()
        {
            movement.ceilingBehavior = RollCeilingBehavior.StandUpAnyway;
            Ground(-10f, 200f);
            LowObstacle(10f, 20f);
            var koji = SpawnKoji();
            yield return Settle(koji);
            yield return StepUntil(() => koji.Motor.Position.x >= 8.5f);
            SwipeDown(koji);
            for (int i = 0; i < 9 && koji.State != KojiState.Dead; i++)
            {
                yield return Steps(12);
                SwipeDown(koji); // OD-29: aktif aşamada yeni kaydırma = kesintisiz ikinci tur
            }
            yield return StepUntil(() => koji.Motor.Position.x >= 24f || koji.State == KojiState.Dead);
            Assert.AreNotEqual(KojiState.Dead, koji.State);
        }

        [UnityTest]
        public IEnumerator TapDuringRoll_JumpsImmediately()
        {
            Ground(-10f, 200f);
            var koji = SpawnKoji();
            yield return Settle(koji);
            SwipeDown(koji);
            yield return Steps(10);
            Tap(koji);
            Assert.AreEqual(KojiState.Airborne, koji.State);
            Assert.IsFalse(koji.Motor.IsCrouched);
            Assert.Greater(koji.Motor.Velocity.y, 0f);
        }

        // ------------------------------------------------------------ ölüm / yeniden başlama

        [UnityTest]
        public IEnumerator RunningIntoWall_Dies_AndRespawnResets()
        {
            Ground(-10f, 200f);
            Wall(10f);
            var koji = SpawnKoji();
            yield return Settle(koji);
            yield return StepUntil(() => koji.State == KojiState.Dead, 240);
            Assert.AreEqual(KojiState.Dead, koji.State);
            Assert.AreEqual(DeathCause.WallHit, koji.LastDeathCause);

            koji.Respawn(new Vector2(0f, 0.05f));
            Assert.AreEqual(0f, koji.Motor.Position.x, 0.01f);
            Assert.IsFalse(koji.Motor.IsCrouched);
            yield return Settle(koji);
            float x0 = koji.Motor.Position.x;
            yield return Steps(10);
            Assert.Greater(koji.Motor.Position.x, x0, "Yeniden başlamadan sonra koşu devam etmeli.");
        }
    }
}
