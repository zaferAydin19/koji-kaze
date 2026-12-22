using KojiKaze.Player.Motor;

namespace KojiKaze.Player.Abilities
{
    /// <summary>
    /// Sabit yükseklikte zıplama (OD-02) + coyote time + girdi tamponu.
    /// Ne zaman yapılabilir: yerdeyken veya kenardan düştükten kısa süre sonra.
    /// </summary>
    public sealed class JumpAbility
    {
        readonly KojiMovementSettings settings;
        float lastGroundedTime = float.NegativeInfinity;
        float bufferedTime = float.NegativeInfinity;
        bool jumpedSinceGrounded;

        public float LastJumpTime { get; private set; } = float.NegativeInfinity;

        /// <summary>Son zıplama yerden (veya coyote time içinde) mi başladı?</summary>
        public bool LastJumpFromGround { get; private set; }

        public JumpAbility(KojiMovementSettings settings) => this.settings = settings;

        public void NotifyGrounded(float time)
        {
            lastGroundedTime = time;
            jumpedSinceGrounded = false;
        }

        public bool CanJump(bool grounded, float time) =>
            grounded || (!jumpedSinceGrounded && time - lastGroundedTime <= settings.coyoteTime);

        public void Perform(ICharacterMotor motor, float time)
        {
            motor.Jump(settings.JumpVelocity);
            jumpedSinceGrounded = true;
            LastJumpFromGround = true;
            LastJumpTime = time;
            bufferedTime = float.NegativeInfinity;
        }

        public void Buffer(float time) => bufferedTime = time;

        /// <summary>Tamponda geçerli bir dokunuş var mıydı? Varsa tüketir.</summary>
        public bool ConsumeBuffer(float time)
        {
            bool valid = time - bufferedTime <= settings.jumpBufferTime;
            bufferedTime = float.NegativeInfinity;
            return valid;
        }

        public void Reset()
        {
            lastGroundedTime = float.NegativeInfinity;
            bufferedTime = float.NegativeInfinity;
            jumpedSinceGrounded = false;
            LastJumpTime = float.NegativeInfinity;
            LastJumpFromGround = false;
        }
    }
}
