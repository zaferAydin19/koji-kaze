using KojiKaze.Player;
using UnityEngine;

namespace KojiKaze.Obstacles
{
    public enum HazardKind
    {
        /// <summary>Üstünden zıplanması gereken engel (diken vb.).</summary>
        Ground,
        /// <summary>Altından yerde taklayla geçilmesi gereken alçak engel / yatay tuzak.</summary>
        Low
    }

    /// <summary>
    /// Ölümcül engel. Trigger collider'ı Koji'nin ölüm alanına (KojiHurtbox) değerse Koji ölür.
    /// Koji'nin fizik gövdesine değmesi tek başına öldürmez; bu, adil "sıyırma" hissini sağlar.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class Hazard : MonoBehaviour
    {
        [SerializeField] HazardKind kind = HazardKind.Ground;

        public HazardKind Kind
        {
            get => kind;
            set => kind = value;
        }

        void Reset() => GetComponent<Collider2D>().isTrigger = true;

        void OnTriggerEnter2D(Collider2D other) => TryKill(other);

        void OnTriggerStay2D(Collider2D other) => TryKill(other);

        static void TryKill(Collider2D other)
        {
            var hurtbox = other.GetComponent<KojiHurtbox>();
            if (hurtbox == null || hurtbox.Controller == null) return;
            hurtbox.Controller.Die(DeathCause.Hazard);
        }
    }
}
