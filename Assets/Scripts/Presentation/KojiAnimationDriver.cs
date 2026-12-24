using System;
using KojiKaze.Player;
using KojiKaze.Player.Abilities;
using UnityEngine;

namespace KojiKaze.Presentation
{
    /// <summary>
    /// Animasyon yürütücüsü (Faz 04). Her karede Koji'nin oyun durumunu okur ve:
    /// 1. Animator'da uygun durumu doğrudan oynatır (geçiş/transition kullanılmaz → görsel tepki aynı karede).
    /// 2. İlerlemeye bağlı durumlara (iniş, takla, yerde takla başlangıç/bitiş) 0..1 ilerleme verir.
    /// 3. Kliplerden bağımsız iki kod katmanını uygular: ayak pivotlu squash & stretch ve gövde merkezli dönüş
    ///    (takla, yerde takla yuvarlanması).
    /// Hareket motoruna, girdiye ve yeteneklere hiçbir şey yazmaz.
    ///
    /// Sıra: KojiInputReader (-100) → KojiController (-50) → bu bileşenin Update'i (10) → Animator →
    /// bu bileşenin LateUpdate'i (squash, dönüş) → ClothChain (100).
    /// </summary>
    [DefaultExecutionOrder(10)]
    public sealed class KojiAnimationDriver : MonoBehaviour
    {
        [SerializeField] KojiController controller;
        [SerializeField] KojiPresentationSettings settings;
        [SerializeField] Animator animator;
        [SerializeField] Transform squashLayer;
        [SerializeField] Transform spinLayer;
        [SerializeField] Transform rig;
        [SerializeField] SpriteRenderer[] tintRenderers;
        [SerializeField] Color[] baseColors;

        [Tooltip("Açık: takla ve yerde takla dönüşleri kodla yapılır (Faz 04 maketi). " +
                 "Kapalı: dönüş karelerde çizilidir (kare kare sprite Koji, ART_PIPELINE.md §11).")]
        [SerializeField] bool codeRotation = true;

        public const string ProgressParameter = "Progress";
        public const string RunRateParameter = "RunRate";
        public const string RollRateParameter = "RollRate";

        static readonly int ProgressId = Animator.StringToHash(ProgressParameter);
        static readonly int RunRateId = Animator.StringToHash(RunRateParameter);
        static readonly int RollRateId = Animator.StringToHash(RollRateParameter);
        static readonly int[] StateIds = BuildStateIds();

        // Controller'a göre çözülen oynatma kimlikleri (alt durum makineleri için tam yol).
        RuntimeAnimatorController resolvedController;
        int[] playIds;
        bool hasRollRate;

        static readonly Color DeadTint = new Color(0.85f, 0.10f, 0.10f);

        readonly SquashStretch squashStretch = new SquashStretch();
        float landTimer = float.PositiveInfinity;
        float rollAngle;
        bool started;

        public KojiAnimState CurrentState { get; private set; }
        public float CurrentProgress { get; private set; }
        public int StateChangedFrame { get; private set; } = -1;
        public float SpinAngle { get; private set; }
        public Vector2 SquashScale { get; private set; } = Vector2.one;
        public Animator Animator => animator;
        public Transform SquashLayer => squashLayer;
        public KojiController Controller => controller;
        public bool CodeRotation => codeRotation;
        public float RollRate { get; private set; }

        public event Action<KojiAnimState> StateChanged;

        public static int StateId(KojiAnimState state) => StateIds[(int)state];

        static int[] BuildStateIds()
        {
            var values = (KojiAnimState[])Enum.GetValues(typeof(KojiAnimState));
            var ids = new int[values.Length];
            foreach (var v in values) ids[(int)v] = Animator.StringToHash(KojiAnimStateResolver.StateName(v));
            return ids;
        }

        public void Bind(KojiController koji, KojiPresentationSettings presentation, Animator rigAnimator,
            Transform squash, Transform spin, Transform rigRoot, SpriteRenderer[] renderers)
        {
            controller = koji;
            settings = presentation;
            animator = rigAnimator;
            squashLayer = squash;
            spinLayer = spin;
            rig = rigRoot;
            tintRenderers = renderers;
            baseColors = new Color[renderers.Length];
            for (int i = 0; i < renderers.Length; i++) baseColors[i] = renderers[i].color;
        }

        /// <summary>Kare kare sprite Koji için: dönüş kodla yapılmaz (kareler çizilidir).</summary>
        public void Bind(KojiController koji, KojiPresentationSettings presentation, Animator spriteAnimator,
            Transform squash, SpriteRenderer spriteRenderer, bool useCodeRotation)
        {
            Bind(koji, presentation, spriteAnimator, squash, null, null, new[] { spriteRenderer });
            codeRotation = useCodeRotation;
        }

        /// <summary>
        /// Durum adlarını controller'daki oynatma kimliklerine çevirir. Düz controller'da "Base Layer.Rise",
        /// alt durum makineli controller'da "Base Layer.Jump.Rise" kullanılır.
        /// </summary>
        void ResolveController()
        {
            var current = animator.runtimeAnimatorController;
            if (playIds != null && current == resolvedController) return;
            resolvedController = current;
            playIds = new int[StateIds.Length];
            var values = (KojiAnimState[])Enum.GetValues(typeof(KojiAnimState));
            foreach (var v in values)
            {
                string name = KojiAnimStateResolver.StateName(v);
                string group = KojiAnimStateResolver.GroupName(v);
                int flat = Animator.StringToHash("Base Layer." + name);
                int grouped = group != null ? Animator.StringToHash("Base Layer." + group + "." + name) : 0;
                playIds[(int)v] = animator.HasState(0, flat) ? flat
                    : grouped != 0 && animator.HasState(0, grouped) ? grouped
                    : StateIds[(int)v];
            }
            hasRollRate = false;
            foreach (var p in animator.parameters)
                if (p.nameHash == RollRateId) hasRollRate = true;
        }

        void OnEnable()
        {
            if (controller == null) return;
            controller.Landed += OnLanded;
            controller.Jumped += OnJumped;
            controller.Respawned += OnRespawned;
            started = false;
            squashStretch.Reset();
            landTimer = float.PositiveInfinity;
        }

        void OnDisable()
        {
            if (controller == null) return;
            controller.Landed -= OnLanded;
            controller.Jumped -= OnJumped;
            controller.Respawned -= OnRespawned;
        }

        void OnLanded()
        {
            landTimer = 0f;
            squashStretch.TriggerLand();
        }

        void OnJumped() => squashStretch.TriggerJump();

        void OnRespawned()
        {
            landTimer = float.PositiveInfinity;
            squashStretch.Reset();
            rollAngle = 0f;
        }

        void Update() => Evaluate();

        /// <summary>Oyun durumunu okuyup animasyon durumunu seçer. Animator'dan önce çalışır.</summary>
        public void Evaluate()
        {
            if (controller == null || settings == null || !controller.IsInitialized) return;

            var movement = controller.Movement;
            bool landing = controller.State == KojiState.Running && landTimer < settings.landPoseDuration;
            var next = KojiAnimStateResolver.Resolve(controller.State, controller.Roll.Phase,
                controller.Flip.IsFlipping, controller.Motor.Velocity.y, movement.apexVelocityThreshold, landing);

            // İniş karesi: fizik dikey hızı FixedUpdate'te sıfırlar, controller yere değmeyi bir sonraki
            // güncellemede görür. O arada "havada + vy ≈ 0" Apex'e geri dönüş gibi görünür. Düşüşten Apex'e
            // ancak gerçekten yukarı doğru hız varsa dönülür (R2 bilinen sorun §6/1).
            if (started && CurrentState == KojiAnimState.Fall && next == KojiAnimState.Apex
                && controller.Motor.Velocity.y <= 0f)
                next = KojiAnimState.Fall;

            bool animatorReady = animator != null && animator.isActiveAndEnabled && animator.runtimeAnimatorController != null;
            if (animatorReady) ResolveController();

            if (!started || next != CurrentState)
            {
                started = true;
                CurrentState = next;
                StateChangedFrame = Time.frameCount;
                if (animatorReady) animator.Play(playIds[(int)next], 0, 0f);
                StateChanged?.Invoke(next);
            }

            CurrentProgress = ProgressFor(next, landing);
            RollRate = movement.runSpeed / (Mathf.PI * movement.RollHeight);
            if (animatorReady)
            {
                animator.SetFloat(ProgressId, CurrentProgress);
                animator.SetFloat(RunRateId, movement.runSpeed / settings.runStrideLength);
                if (hasRollRate) animator.SetFloat(RollRateId, RollRate);
            }
        }

        float ProgressFor(KojiAnimState state, bool landing)
        {
            switch (state)
            {
                case KojiAnimState.Land:
                    return Mathf.Clamp01(landTimer / settings.landPoseDuration);
                case KojiAnimState.Flip:
                    return controller.Flip.Progress;
                case KojiAnimState.RollStart:
                case KojiAnimState.RollEnd:
                    return controller.Roll.PhaseProgress;
                default:
                    return 0f;
            }
        }

        void LateUpdate()
        {
            if (controller == null || settings == null || !controller.IsInitialized) return;
            float dt = Time.deltaTime;
            landTimer += dt;

            // 1) Squash & stretch: ayak pivotlu katman (Faz 03 formülü).
            SquashScale = squashStretch.Tick(dt, controller.State, settings);
            if (squashLayer != null) squashLayer.localScale = new Vector3(SquashScale.x, SquashScale.y, 1f);

            // 2) Gövde merkezli dönüş: takla tam turu, yerde takla yuvarlanması (Faz 03 kutu görseliyle aynı kurallar).
            var m = controller.Movement;
            float standHeight = m.bodySize.y;
            float rollHeight = m.RollHeight;
            float height = standHeight;
            float angle = 0f;

            switch (controller.State)
            {
                case KojiState.Airborne:
                    if (controller.Flip.IsFlipping) angle = -360f * EaseInOut(controller.Flip.Progress);
                    break;

                case KojiState.Rolling:
                    var roll = controller.Roll;
                    float t = roll.PhaseProgress;
                    switch (roll.Phase)
                    {
                        case RollPhase.Dropping:
                            height = rollHeight;
                            break;
                        case RollPhase.Start:
                            height = Mathf.Lerp(standHeight, rollHeight, t);
                            break;
                        case RollPhase.Active:
                            height = rollHeight;
                            // Yuvarlanma hızı kat edilen mesafeyle eşleşir (kayma görüntüsü yok).
                            rollAngle -= m.runSpeed / (Mathf.PI * rollHeight) * 360f * dt;
                            angle = rollAngle;
                            break;
                        case RollPhase.End:
                            height = Mathf.Lerp(rollHeight, standHeight, t);
                            angle = Mathf.LerpAngle(rollAngle, 0f, t);
                            break;
                    }
                    break;
            }

            if (controller.State != KojiState.Rolling) rollAngle = 0f;
            if (!codeRotation)
            {
                // Kare kare sprite: dönüş karelerde çizilidir; kodla döndürme ve merkez kaydırma yapılmaz.
                angle = 0f;
                height = standHeight;
                rollAngle = 0f;
            }
            SpinAngle = angle;

            float center = height * 0.5f;
            if (spinLayer != null)
            {
                spinLayer.localPosition = new Vector3(0f, center, 0f);
                spinLayer.localRotation = Quaternion.Euler(0f, 0f, angle);
            }
            if (rig != null) rig.localPosition = new Vector3(0f, -center, 0f);

            // 3) Ölümde geçici kırmızı ton (graybox ile aynı okunabilirlik).
            ApplyTint(controller.State == KojiState.Dead);
        }

        void ApplyTint(bool dead)
        {
            if (tintRenderers == null || baseColors == null) return;
            for (int i = 0; i < tintRenderers.Length && i < baseColors.Length; i++)
            {
                if (tintRenderers[i] == null) continue;
                tintRenderers[i].color = dead ? Color.Lerp(baseColors[i], DeadTint, 0.6f) : baseColors[i];
            }
        }

        static float EaseInOut(float t) => t * t * (3f - 2f * t);
    }
}
