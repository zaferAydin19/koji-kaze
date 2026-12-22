using KojiKaze.Player;
using KojiKaze.Player.Abilities;
using KojiKaze.Player.Motor;
using NUnit.Framework;
using UnityEngine;

namespace KojiKaze.Tests
{
    public sealed class GroundRollAbilityTests
    {
        sealed class FakeMotor : ICharacterMotor
        {
            public bool CanStand = true;
            public Vector2 Position => Vector2.zero;
            public Vector2 Velocity { get; private set; }
            public bool IsGrounded { get; set; } = true;
            public bool IsBlockedAhead => false;
            public bool IsCrouched { get; private set; }
            public void Initialize(KojiMovementSettings settings) { }
            public void PhysicsStep(float deltaTime) { }
            public void Jump(float velocity) => Velocity = new Vector2(Velocity.x, velocity);
            public void SetVerticalVelocity(float velocity) => Velocity = new Vector2(Velocity.x, velocity);
            public void SetCrouched(bool crouched) => IsCrouched = crouched;
            public bool CanStandUp() => CanStand;
            public float EstimateTimeToGround(float maxTime) => float.PositiveInfinity;
            public void Freeze() { }
            public void ResetTo(Vector2 feetPosition) { }
        }

        const float Dt = 1f / 60f;
        KojiMovementSettings settings;
        FakeMotor motor;
        GroundRollAbility roll;

        [SetUp]
        public void SetUp()
        {
            settings = ScriptableObject.CreateInstance<KojiMovementSettings>();
            motor = new FakeMotor();
            roll = new GroundRollAbility(settings);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(settings);

        int TickUntil(RollPhase phase, int maxSteps = 600)
        {
            for (int i = 1; i <= maxSteps; i++)
            {
                roll.Tick(motor, Dt);
                if (roll.Phase == phase) return i;
            }
            return -1;
        }

        [Test]
        public void Begin_ShrinksBodyImmediately()
        {
            roll.Begin(motor, fromAir: false);
            Assert.IsTrue(motor.IsCrouched);
            Assert.AreEqual(RollPhase.Start, roll.Phase);
        }

        [Test]
        public void Phases_RunInOrder_WithConfiguredDurations()
        {
            roll.Begin(motor, false);
            int toActive = TickUntil(RollPhase.Active);
            int toEnd = TickUntil(RollPhase.End);
            Assert.IsFalse(motor.IsCrouched, "End başında gövde ayakta boya dönmeli.");
            int toNone = TickUntil(RollPhase.None);

            float total = (toActive + toEnd + toNone) * Dt;
            // Her aşama en fazla bir fizik adımı kadar uzayabilir.
            Assert.AreEqual(settings.RollTotalDuration, total, 3f * Dt);
        }

        [Test]
        public void Ceiling_ExtendUntilClear_KeepsRolling()
        {
            settings.ceilingBehavior = RollCeilingBehavior.ExtendUntilClear;
            motor.CanStand = false;
            roll.Begin(motor, false);
            TickUntil(RollPhase.Active);

            for (int i = 0; i < 60; i++) roll.Tick(motor, Dt);
            Assert.AreEqual(RollPhase.Active, roll.Phase);
            Assert.IsTrue(motor.IsCrouched);
            Assert.Greater(roll.Extension, 0f);

            motor.CanStand = true;
            Assert.Greater(TickUntil(RollPhase.End), 0);
        }

        [Test]
        public void Ceiling_StandUpAnyway_StandsUp()
        {
            settings.ceilingBehavior = RollCeilingBehavior.StandUpAnyway;
            motor.CanStand = false;
            roll.Begin(motor, false);
            Assert.Greater(TickUntil(RollPhase.End), 0);
            Assert.IsFalse(motor.IsCrouched);
        }

        [Test]
        public void Chain_DuringActive_ContinuesWithoutStanding()
        {
            roll.Begin(motor, false);
            TickUntil(RollPhase.Active);
            roll.RequestChain(motor);

            int steps = Mathf.CeilToInt(settings.rollActiveDuration / Dt) + 2;
            for (int i = 0; i < steps; i++) roll.Tick(motor, Dt);

            Assert.AreEqual(RollPhase.Active, roll.Phase);
            Assert.AreEqual(1, roll.ChainCount);
            Assert.IsTrue(motor.IsCrouched);
        }

        [Test]
        public void Chain_Disabled_IsIgnored()
        {
            settings.allowChainRoll = false;
            roll.Begin(motor, false);
            TickUntil(RollPhase.Active);
            roll.RequestChain(motor);
            Assert.Greater(TickUntil(RollPhase.End), 0);
            Assert.AreEqual(0, roll.ChainCount);
        }

        [Test]
        public void FromAir_DropsUntilGrounded()
        {
            motor.IsGrounded = false;
            roll.Begin(motor, fromAir: true);
            Assert.AreEqual(RollPhase.Dropping, roll.Phase);
            Assert.Less(motor.Velocity.y, 0f);
            Assert.IsTrue(motor.IsCrouched);

            for (int i = 0; i < 10; i++) roll.Tick(motor, Dt);
            Assert.AreEqual(RollPhase.Dropping, roll.Phase);

            motor.IsGrounded = true;
            roll.Tick(motor, Dt);
            Assert.AreEqual(RollPhase.Start, roll.Phase);
        }
    }
}
