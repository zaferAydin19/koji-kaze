using UnityEngine;

namespace KojiKaze.Player
{
    /// <summary>
    /// Koji'nin ölüm alanını işaretler. Görselden ve fizik gövdesinden küçüktür (adil çarpışma).
    /// Tehlikeler yalnızca bu alana temas ettiğinde Koji ölür.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class KojiHurtbox : MonoBehaviour
    {
        KojiController controller;

        public KojiController Controller
        {
            get
            {
                if (controller == null) controller = GetComponentInParent<KojiController>();
                return controller;
            }
        }
    }
}
