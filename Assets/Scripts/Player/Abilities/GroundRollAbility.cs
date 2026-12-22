using System;
using KojiKaze.Player.Motor;

namespace KojiKaze.Player.Abilities
{
    public enum RollPhase
    {
        None,
        /// <summary>Havadan (dönüştürme veya dalış) yere iniliyor; gövde zaten küçük.</summary>
        Dropping,
        Start,
        Active,
        End
    }

    /// <summary>
    /// Yerde Takla (Ground Roll). Aşamalar: [Dropping] → Start → Active → End → None.
    /// - Gövde, girdinin geldiği anda küçülür (animasyonu beklemez).
    /// - Active sonunda üst boşsa ayağa kalkılır (End); doluysa OD-31 ayarına göre uzar veya kalkar.
    /// - OD-29: Active sırasında gelen yeni kaydırma tamponlanır; Active bitince ikinci tur kesintisiz başlar.
    /// - Yatay hız değişmez; koşu kesilmez.
    /// </summary>
    public sealed class GroundRollAbility
    {
        readonly KojiMovementSettings settings;
        bool chainQueued;

        public RollPhase Phase { get; private set; }
        public float PhaseElapsed { get; private set; }

        /// <summary>Üst dolu olduğu için Active aşamasının uzatıldığı toplam süre (OD-31).</summary>
        public float Extension { get; private set; }

        public int ChainCount { get; private set; }

        public bool IsRolling => Phase != RollPhase.None;

        /// <summary>Mevcut aşamanın 0..1 ilerlemesi (Active uzarken 1'de kalır).</summary>
        public float PhaseProgress
        {
            get
            {
                float duration = PhaseDuration(Phase);
                return duration <= 0f ? 1f : Math.Min(1f, PhaseElapsed / duration);
            }
        }

        public event Action<RollPhase> PhaseChanged;

        /// <summary>Zincirleme (kesintisiz ikinci) yerde takla başladı.</summary>
        public event Action Chained;

        public GroundRollAbility(KojiMovementSettings settings) => this.settings = settings;

        public void Begin(ICharacterMotor motor, bool fromAir)
        {
            motor.SetCrouched(true);
            chainQueued = false;
            Extension = 0f;
            ChainCount = 0;

            if (fromAir)
            {
                motor.SetVerticalVelocity(-settings.diveSpeed);
                SetPhase(RollPhase.Dropping);
            }
            else
            {
                SetPhase(RollPhase.Start);
            }
        }

        /// <summary>Yerde takla sırasında yeni bir aşağı kaydırma geldi (OD-29).</summary>
        public void RequestChain(ICharacterMotor motor)
        {
            if (!settings.allowChainRoll) return;

            switch (Phase)
            {
                case RollPhase.Start:
                case RollPhase.Active:
                    chainQueued = true;
                    break;
                case RollPhase.End:
                    // Kalkıyordu: hemen tekrar topa dön.
                    motor.SetCrouched(true);
                    StartChain();
                    break;
            }
        }

        public void Tick(ICharacterMotor motor, float deltaTime)
        {
            if (Phase == RollPhase.None) return;
            PhaseElapsed += deltaTime;

            switch (Phase)
            {
                case RollPhase.Dropping:
                    if (motor.IsGrounded) SetPhase(RollPhase.Start);
                    break;

                case RollPhase.Start:
                    if (PhaseElapsed >= settings.rollStartDuration) SetPhase(RollPhase.Active);
                    break;

                case RollPhase.Active:
                    if (PhaseElapsed < settings.rollActiveDuration) break;

                    if (chainQueued)
                    {
                        StartChain();
                    }
                    else if (motor.CanStandUp())
                    {
                        motor.SetCrouched(false);
                        SetPhase(RollPhase.End);
                    }
                    else if (settings.ceilingBehavior == RollCeilingBehavior.ExtendUntilClear &&
                             Extension < settings.maxRollExtension)
                    {
                        Extension += deltaTime; // Aktif aşamada kal.
                    }
                    else
                    {
                        motor.SetCrouched(false); // StandUpAnyway: tavan ölümcülse ölüm alanı ona değer.
                        SetPhase(RollPhase.End);
                    }
                    break;

                case RollPhase.End:
                    if (PhaseElapsed >= settings.rollEndDuration) SetPhase(RollPhase.None);
                    break;
            }
        }

        /// <summary>Yerde taklayı hemen bitirir (zıplama, düşme, ölüm). Gövde ayakta boya döner.</summary>
        public void Cancel(ICharacterMotor motor, bool restoreHeight = true)
        {
            if (Phase == RollPhase.None) return;
            if (restoreHeight) motor.SetCrouched(false);
            chainQueued = false;
            SetPhase(RollPhase.None);
        }

        public void Reset()
        {
            chainQueued = false;
            Extension = 0f;
            ChainCount = 0;
            Phase = RollPhase.None;
            PhaseElapsed = 0f;
        }

        void StartChain()
        {
            chainQueued = false;
            Extension = 0f;
            ChainCount++;
            Phase = RollPhase.Active;
            PhaseElapsed = 0f;
            Chained?.Invoke();
            PhaseChanged?.Invoke(Phase);
        }

        void SetPhase(RollPhase phase)
        {
            Phase = phase;
            PhaseElapsed = 0f;
            PhaseChanged?.Invoke(phase);
        }

        float PhaseDuration(RollPhase phase) => phase switch
        {
            RollPhase.Start => settings.rollStartDuration,
            RollPhase.Active => settings.rollActiveDuration,
            RollPhase.End => settings.rollEndDuration,
            _ => 0f
        };
    }
}
