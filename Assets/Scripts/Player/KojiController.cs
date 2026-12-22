using System;
using KojiKaze.Player.Abilities;
using KojiKaze.Player.Input;
using KojiKaze.Player.Motor;
using UnityEngine;

namespace KojiKaze.Player
{
    public enum KojiState
    {
        Running,
        Airborne,
        Rolling,
        Dead
    }

    public enum DeathCause
    {
        Hazard,
        Pit,
        WallHit
    }

    /// <summary>
    /// Koji'nin durum makinesi (Ability Layer). Girdi niyetlerini alır, hangi yeteneğin çalışacağına karar verir,
    /// motora komut verir ve olay yayınlar. Koji her an tek bir ana durumdadır; bu sayede zıplama ve yerde takla
    /// asla aynı anda başlamaz.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public sealed class KojiController : MonoBehaviour
    {
        [SerializeField] KojiMovementSettings movement;
        [SerializeField] KojiInputSettings inputSettings;

        ICharacterMotor motor;
        KojiInputReader inputReader;
        JumpAbility jump;
        FlipAbility flip;
        GroundRollAbility roll;

        int lastActionFrame = -1;
        float rollBufferedTime = float.NegativeInfinity;
        bool initialized;

        public KojiState State { get; private set; } = KojiState.Airborne;
        public DeathCause LastDeathCause { get; private set; }
        public float StateTime { get; private set; }

        public KojiMovementSettings Movement => movement;
        public KojiInputSettings InputSettings => inputSettings;
        public ICharacterMotor Motor => motor;
        public KojiInputReader InputReader => inputReader;
        public FlipAbility Flip => flip;
        public GroundRollAbility Roll => roll;
        public bool IsInitialized => initialized;

        // Gameplay olayları: skor, kombo ve his sistemleri ileride bunları dinleyecek.
        public event Action Jumped;
        public event Action Flipped;
        public event Action Landed;
        public event Action RollStarted;
        public event Action RollChained;
        public event Action RollEnded;
        public event Action<RollPhase> RollPhaseChanged;
        public event Action<DeathCause> Died;
        public event Action Respawned;

        /// <summary>Kod ile oluşturulduğunda (test, seviye kurucu) ayarları bağlar.</summary>
        public void Configure(KojiMovementSettings movementSettings, KojiInputSettings input)
        {
            movement = movementSettings;
            inputSettings = input;
            initialized = false;
            EnsureInitialized();
        }

        void Awake() => EnsureInitialized();

        void OnEnable()
        {
            EnsureInitialized();
            if (inputReader != null)
            {
                inputReader.IntentRecognized -= HandleIntent;
                inputReader.IntentRecognized += HandleIntent;
            }
        }

        void OnDisable()
        {
            if (inputReader != null) inputReader.IntentRecognized -= HandleIntent;
        }

        void EnsureInitialized()
        {
            if (initialized || movement == null) return;

            motor = GetComponent<ICharacterMotor>();
            if (motor == null)
            {
                Debug.LogError("[KOJI] ICharacterMotor bulunamadı.", this);
                return;
            }
            motor.Initialize(movement);

            jump = new JumpAbility(movement);
            flip = new FlipAbility(movement);
            roll = new GroundRollAbility(movement);
            roll.PhaseChanged += phase => RollPhaseChanged?.Invoke(phase);
            roll.Chained += () => RollChained?.Invoke();

            inputReader = GetComponent<KojiInputReader>();
            if (inputReader != null)
            {
                if (inputSettings != null) inputReader.Configure(inputSettings);
                inputReader.IntentRecognized -= HandleIntent;
                if (isActiveAndEnabled) inputReader.IntentRecognized += HandleIntent;
            }

            initialized = true;
        }

        /// <summary>Girdi katmanı dışında niyet vermek için (testler, ileride tekrar oynatma).</summary>
        public void InjectIntent(InputIntent intent) => HandleIntent(intent);

        // ---------------------------------------------------------------- Girdi

        void HandleIntent(InputIntent intent)
        {
            if (!initialized || State == KojiState.Dead) return;

            float now = Time.time;

            // Aynı karede ikinci bir durum değişikliği yapılmaz: ikinci niyet tamponlanır.
            if (lastActionFrame == Time.frameCount)
            {
                if (intent.Type == IntentType.Tap) jump.Buffer(now);
                else rollBufferedTime = now;
                return;
            }

            if (intent.Type == IntentType.Tap) HandleTap(now);
            else HandleSwipeDown(intent, now);
        }

        void HandleTap(float now)
        {
            switch (State)
            {
                case KojiState.Running:
                    if (jump.CanJump(motor.IsGrounded, now)) DoJump(now);
                    else jump.Buffer(now);
                    break;

                case KojiState.Airborne:
                    if (jump.CanJump(false, now))
                        DoJump(now); // coyote time
                    else if (motor.EstimateTimeToGround(movement.jumpBufferTime) <= movement.jumpBufferTime)
                        jump.Buffer(now); // yere çok yakın: takla yerine inişte zıpla
                    else if (flip.CanFlip)
                        DoFlip();
                    // Takla açık değilse veya kullanıldıysa: özel hareket yok (OD-01).
                    break;

                case KojiState.Rolling:
                    if (roll.Phase == RollPhase.Dropping) jump.Buffer(now);
                    else if (movement.tapCancelsRoll) DoJump(now);
                    break;
            }
        }

        void HandleSwipeDown(InputIntent intent, float now)
        {
            if (!movement.groundRollUnlocked) return;

            switch (State)
            {
                case KojiState.Running:
                    if (motor.IsGrounded) StartRoll(false);
                    else rollBufferedTime = now;
                    break;

                case KojiState.Rolling:
                    roll.RequestChain(motor);
                    break;

                case KojiState.Airborne:
                    bool convertJump = intent.ConvertsPreviousTap && jump.LastJumpFromGround &&
                                       now - jump.LastJumpTime <= 0.3f;
                    if (convertJump || movement.airSwipeDown == AirSwipeDownBehavior.Dive)
                        StartRoll(true);
                    else if (motor.EstimateTimeToGround(movement.rollBufferTime) <= movement.rollBufferTime)
                        rollBufferedTime = now;
                    break;
            }
        }

        // ---------------------------------------------------------------- Fizik adımı

        void FixedUpdate()
        {
            if (!initialized || State == KojiState.Dead) return;

            float dt = Time.fixedDeltaTime;
            float now = Time.time;
            StateTime += dt;

            motor.PhysicsStep(dt);

            if (motor.IsBlockedAhead)
            {
                Die(DeathCause.WallHit);
                return;
            }

            bool grounded = motor.IsGrounded;
            flip.Tick(dt);

            switch (State)
            {
                case KojiState.Running:
                    if (grounded) jump.NotifyGrounded(now);
                    else SetState(KojiState.Airborne);
                    break;

                case KojiState.Airborne:
                    if (grounded) Land(now);
                    break;

                case KojiState.Rolling:
                    roll.Tick(motor, dt);
                    if (grounded && roll.Phase != RollPhase.Dropping) jump.NotifyGrounded(now);

                    if (!roll.IsRolling)
                    {
                        SetState(grounded ? KojiState.Running : KojiState.Airborne);
                        RollEnded?.Invoke();
                    }
                    else if (!grounded && roll.Phase != RollPhase.Dropping)
                    {
                        // Yerde taklayken platform kenarından düştü: normal düşüşe geçer (OD-30 önerisi).
                        roll.Cancel(motor, motor.CanStandUp());
                        SetState(KojiState.Airborne);
                        RollEnded?.Invoke();
                    }
                    break;
            }
        }

        void Land(float now)
        {
            flip.ResetAirtime();
            jump.NotifyGrounded(now);
            SetState(KojiState.Running);
            Landed?.Invoke();

            if (jump.ConsumeBuffer(now))
            {
                DoJump(now);
            }
            else if (now - rollBufferedTime <= movement.rollBufferTime && movement.groundRollUnlocked)
            {
                rollBufferedTime = float.NegativeInfinity;
                StartRoll(false);
            }
        }

        // ---------------------------------------------------------------- Hareketler

        void DoJump(float now)
        {
            if (roll.IsRolling) roll.Cancel(motor);
            flip.ResetAirtime();
            jump.Perform(motor, now);
            rollBufferedTime = float.NegativeInfinity;
            lastActionFrame = Time.frameCount;
            SetState(KojiState.Airborne);
            Jumped?.Invoke();
        }

        void DoFlip()
        {
            flip.Begin(motor);
            lastActionFrame = Time.frameCount;
            Flipped?.Invoke();
        }

        void StartRoll(bool fromAir)
        {
            flip.ResetAirtime();
            roll.Begin(motor, fromAir);
            rollBufferedTime = float.NegativeInfinity;
            lastActionFrame = Time.frameCount;
            SetState(KojiState.Rolling);
            RollStarted?.Invoke();
        }

        // ---------------------------------------------------------------- Ölüm / yeniden başlama

        public void Die(DeathCause cause)
        {
            if (!initialized || State == KojiState.Dead) return;
            LastDeathCause = cause;
            roll.Cancel(motor, restoreHeight: false);
            motor.Freeze();
            SetState(KojiState.Dead);
            Died?.Invoke(cause);
        }

        public void Respawn(Vector2 feetPosition)
        {
            if (!initialized) return;
            roll.Reset();
            flip.ResetAirtime();
            jump.Reset();
            rollBufferedTime = float.NegativeInfinity;
            lastActionFrame = -1;
            motor.ResetTo(feetPosition);
            SetState(KojiState.Airborne);
            Respawned?.Invoke();
        }

        void SetState(KojiState state)
        {
            if (State == state) return;
            State = state;
            StateTime = 0f;
        }
    }
}
