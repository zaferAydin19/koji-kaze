using UnityEngine;

namespace KojiKaze.Player.Motor
{
    /// <summary>
    /// Hareket motorunun oyunun geri kalanına açtığı tek kapı.
    /// Yetenekler ve oyun akışı yalnızca bu arayüzü bilir; motorun hibrit mi kinematik mi olduğunu bilmez (OD-27).
    /// Başka bir motor yazılırsa bu arayüzü uygulaması yeterlidir.
    /// </summary>
    public interface ICharacterMotor
    {
        /// <summary>Koji'nin ayaklarının konumu (dünya koordinatı).</summary>
        Vector2 Position { get; }
        Vector2 Velocity { get; }

        /// <summary>Son fizik adımında zemine basıyor muydu? (yükselirken her zaman false)</summary>
        bool IsGrounded { get; }

        /// <summary>Önüne katı bir duvar çıktı mı? (koşu durduruldu)</summary>
        bool IsBlockedAhead { get; }

        /// <summary>Gövde yerde takla boyunda mı?</summary>
        bool IsCrouched { get; }

        void Initialize(KojiMovementSettings settings);

        /// <summary>Her FixedUpdate'te bir kez çağrılır: koşu hızı, yerçekimi, zemin ve duvar kontrolü.</summary>
        void PhysicsStep(float deltaTime);

        /// <summary>Anında zıplatır (dikey hızı ayarlar).</summary>
        void Jump(float velocity);

        void SetVerticalVelocity(float velocity);

        /// <summary>Gövde ve ölüm alanını yerde takla boyuna küçültür / ayakta boya büyütür. Anında uygulanır.</summary>
        void SetCrouched(bool crouched);

        /// <summary>Ayakta boya dönmek için üst boş mu? (katı nesneler ve tehlikeler kontrol edilir)</summary>
        bool CanStandUp();

        /// <summary>Mevcut düşüşle yere kaç saniyede değeceğinin tahmini. Bulunamazsa PositiveInfinity.</summary>
        float EstimateTimeToGround(float maxTime);

        /// <summary>Hareketi durdurur (ölüm).</summary>
        void Freeze();

        /// <summary>Verilen konuma ışınlar ve tüm hareket durumunu sıfırlar.</summary>
        void ResetTo(Vector2 feetPosition);
    }
}
