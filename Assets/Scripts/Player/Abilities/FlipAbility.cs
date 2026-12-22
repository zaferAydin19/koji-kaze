using KojiKaze.Player.Motor;
using UnityEngine;

namespace KojiKaze.Player.Abilities
{
    /// <summary>
    /// Takla (Flip) — OD-01: havadayken ikinci dokunuş, yalnızca yetenek açıksa.
    /// Varsayılan olarak fiziği değiştirmez (zıplama yayı aynı kalır); görsel dönüş + ileride puan kaynağı.
    /// </summary>
    public sealed class FlipAbility
    {
        readonly KojiMovementSettings settings;
        int flipsUsed;
        float elapsed;

        public bool IsFlipping { get; private set; }

        /// <summary>0..1 arası takla ilerlemesi.</summary>
        public float Progress { get; private set; }

        public FlipAbility(KojiMovementSettings settings) => this.settings = settings;

        public bool CanFlip => settings.flipUnlocked && !IsFlipping && flipsUsed < settings.flipsPerAirtime;

        public void Begin(ICharacterMotor motor)
        {
            IsFlipping = true;
            elapsed = 0f;
            Progress = 0f;
            flipsUsed++;
            if (settings.flipVerticalBoost > 0f)
                motor.SetVerticalVelocity(Mathf.Max(motor.Velocity.y, settings.flipVerticalBoost));
        }

        public void Tick(float deltaTime)
        {
            if (!IsFlipping) return;
            elapsed += deltaTime;
            Progress = Mathf.Clamp01(elapsed / settings.flipDuration);
            if (elapsed >= settings.flipDuration) IsFlipping = false;
        }

        /// <summary>Yeni hava süresi başladığında (zıplama / iniş) çağrılır.</summary>
        public void ResetAirtime()
        {
            flipsUsed = 0;
            IsFlipping = false;
            Progress = 0f;
            elapsed = 0f;
        }
    }
}
