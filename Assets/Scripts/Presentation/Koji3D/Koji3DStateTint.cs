using KojiKaze.Player;
using UnityEngine;

namespace KojiKaze.Presentation.Koji3D
{
    /// <summary>
    /// 3D Koji: ölümde geçici kırmızı ton (KojiAnimationDriver'ın 2D görsellere uyguladığı tonla aynı oran).
    /// Sürücü ton için yalnızca SpriteRenderer kullanır; 3D mesh için bu bileşen MaterialPropertyBlock ile _BaseColor yazar
    /// (paylaşılan materyal değişmez). Yalnızca oyun durumunu okur.
    /// </summary>
    [DefaultExecutionOrder(20)]
    public sealed class Koji3DStateTint : MonoBehaviour
    {
        public static readonly Color DeadTint = new Color(0.85f, 0.10f, 0.10f);
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [SerializeField] KojiController controller;
        [SerializeField] Renderer target;

        MaterialPropertyBlock block;
        bool applied;

        public bool IsTinted => applied;

        public void Configure(KojiController koji, Renderer meshRenderer)
        {
            controller = koji;
            target = meshRenderer;
        }

        void OnDisable()
        {
            if (target != null && applied) target.SetPropertyBlock(null);
            applied = false;
        }

        void LateUpdate()
        {
            if (controller == null || target == null || !controller.IsInitialized) return;
            bool dead = controller.State == KojiState.Dead;
            if (dead == applied) return;
            applied = dead;
            if (dead)
            {
                if (block == null) block = new MaterialPropertyBlock();
                block.SetColor(BaseColorId, Color.Lerp(Color.white, DeadTint, 0.6f));
                target.SetPropertyBlock(block);
            }
            else target.SetPropertyBlock(null);
        }
    }
}
