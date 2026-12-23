using KojiKaze.Player;
using KojiKaze.Player.Abilities;
using UnityEngine;

namespace KojiKaze.Presentation
{
    /// <summary>Sunum katmanının animasyon durumları (ART_PIPELINE.md §4). Oyun durumundan türetilir.</summary>
    public enum KojiAnimState
    {
        Run,
        Land,
        Rise,
        Apex,
        Fall,
        Flip,
        RollStart,
        RollActive,
        RollEnd,
        RollDrop,
        Dead
    }

    /// <summary>
    /// Oyun durumu → animasyon durumu eşlemesi (saf C#, test edilebilir).
    /// Tek yönlüdür: animasyon oyun durumunu yalnızca okur, asla değiştirmez.
    /// </summary>
    public static class KojiAnimStateResolver
    {
        public static KojiAnimState Resolve(KojiState state, RollPhase rollPhase, bool flipping, float verticalVelocity,
            float apexThreshold, bool landing)
        {
            switch (state)
            {
                case KojiState.Dead:
                    return KojiAnimState.Dead;

                case KojiState.Running:
                    return landing ? KojiAnimState.Land : KojiAnimState.Run;

                case KojiState.Rolling:
                    switch (rollPhase)
                    {
                        case RollPhase.Dropping: return KojiAnimState.RollDrop;
                        case RollPhase.Start: return KojiAnimState.RollStart;
                        case RollPhase.End: return KojiAnimState.RollEnd;
                        default: return KojiAnimState.RollActive;
                    }

                default: // Airborne
                    if (flipping) return KojiAnimState.Flip;
                    if (verticalVelocity > apexThreshold) return KojiAnimState.Rise;
                    if (verticalVelocity < -apexThreshold) return KojiAnimState.Fall;
                    return KojiAnimState.Apex;
            }
        }

        /// <summary>İlerlemeye bağlı (0..1 ile sürülen) durumlar.</summary>
        public static bool IsProgressDriven(KojiAnimState state) =>
            state == KojiAnimState.Land || state == KojiAnimState.Flip ||
            state == KojiAnimState.RollStart || state == KojiAnimState.RollEnd;

        public static string StateName(KojiAnimState state) => state.ToString();

        /// <summary>
        /// Kare kare controller'daki alt durum makinesi adı (ART_PIPELINE.md §11.3): Rise/Apex/Fall → "Jump",
        /// yerde takla aşamaları → "GroundRoll"; diğerleri kökte (null).
        /// </summary>
        public static string GroupName(KojiAnimState state)
        {
            switch (state)
            {
                case KojiAnimState.Rise:
                case KojiAnimState.Apex:
                case KojiAnimState.Fall:
                    return "Jump";
                case KojiAnimState.RollStart:
                case KojiAnimState.RollActive:
                case KojiAnimState.RollEnd:
                case KojiAnimState.RollDrop:
                    return "GroundRoll";
                default:
                    return null;
            }
        }
    }

    /// <summary>
    /// İniş squash ve (isteğe bağlı) zıplama stretch hesabı. Faz 03 kutu görseliyle birebir aynı formül:
    /// inişte değer 1'e çıkar, recoverTime sürede doğrusal olarak 0'a iner; ölçek = (1 + s, 1 - s), s = değer × oran.
    /// Squash yalnızca koşu durumunda görünür. Ayak pivotlu katmana uygulandığı için ayaklar zeminde kalır.
    /// </summary>
    public sealed class SquashStretch
    {
        float squash;
        float stretch;

        public float SquashValue => squash;
        public float StretchValue => stretch;

        public void TriggerLand() => squash = 1f;
        public void TriggerJump() => stretch = 1f;

        public void Reset()
        {
            squash = 0f;
            stretch = 0f;
        }

        public Vector2 Tick(float deltaTime, KojiState state, KojiPresentationSettings settings)
        {
            squash = Mathf.MoveTowards(squash, 0f, deltaTime / settings.landSquashRecoverTime);
            stretch = Mathf.MoveTowards(stretch, 0f, deltaTime / settings.jumpStretchRecoverTime);

            float s = state == KojiState.Running ? squash * settings.landSquashAmount : 0f;
            float st = state == KojiState.Airborne ? stretch * settings.jumpStretchAmount : 0f;

            return new Vector2((1f + s) * (1f - st * 0.5f), (1f - s) * (1f + st));
        }
    }
}
