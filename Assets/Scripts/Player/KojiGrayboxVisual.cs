using KojiKaze.Player.Abilities;
using UnityEngine;

namespace KojiKaze.Player
{
    /// <summary>
    /// GEÇİCİ graybox görseli (Faz 03). Gerçek animasyon değildir; sadece durumu ve aşamaları okunur kılar:
    /// gövde kutusu yerde taklada topa dönüşür ve yuvarlanır, takla sırasında döner. Turuncu şerit atkıyı temsil eder.
    /// Renkler: lacivert = koşu, açık mavi = hava, sarı/turuncu/açık turuncu = yerde takla başlangıç/aktif/bitiş,
    /// kırmızı = ölüm. Faz 11'de gerçek karakterle değiştirilecek.
    /// </summary>
    public sealed class KojiGrayboxVisual : MonoBehaviour
    {
        [SerializeField] KojiController controller;
        [SerializeField] Transform pivot;
        [SerializeField] Transform body;
        [SerializeField] SpriteRenderer bodyRenderer;
        [SerializeField] Transform scarf;

        static readonly Color RunColor = new Color(0.12f, 0.16f, 0.35f);
        static readonly Color AirColor = new Color(0.25f, 0.38f, 0.75f);
        static readonly Color FlipColor = new Color(0.45f, 0.30f, 0.85f);
        static readonly Color RollStartColor = new Color(0.95f, 0.80f, 0.20f);
        static readonly Color RollActiveColor = new Color(0.95f, 0.50f, 0.10f);
        static readonly Color RollEndColor = new Color(1.00f, 0.72f, 0.45f);
        static readonly Color DeadColor = new Color(0.85f, 0.10f, 0.10f);

        float rollAngle;
        float landSquash;

        public void Bind(KojiController koji, Transform pivotTransform, Transform bodyTransform,
            SpriteRenderer renderer, Transform scarfTransform)
        {
            controller = koji;
            pivot = pivotTransform;
            body = bodyTransform;
            bodyRenderer = renderer;
            scarf = scarfTransform;
        }

        void OnEnable()
        {
            if (controller != null) controller.Landed += OnLanded;
        }

        void OnDisable()
        {
            if (controller != null) controller.Landed -= OnLanded;
        }

        void OnLanded() => landSquash = 1f;

        void LateUpdate()
        {
            if (controller == null || !controller.IsInitialized || pivot == null || body == null) return;

            var m = controller.Movement;
            float width = m.bodySize.x;
            float standHeight = m.bodySize.y;
            float rollHeight = m.RollHeight;

            float height = standHeight;
            float angle = 0f;
            Color color = RunColor;

            switch (controller.State)
            {
                case KojiState.Airborne:
                    color = AirColor;
                    if (controller.Flip.IsFlipping)
                    {
                        color = FlipColor;
                        angle = -360f * EaseInOut(controller.Flip.Progress);
                    }
                    break;

                case KojiState.Rolling:
                    var roll = controller.Roll;
                    float t = roll.PhaseProgress;
                    switch (roll.Phase)
                    {
                        case RollPhase.Dropping:
                            height = rollHeight;
                            color = RollStartColor;
                            break;
                        case RollPhase.Start:
                            height = Mathf.Lerp(standHeight, rollHeight, t);
                            color = RollStartColor;
                            break;
                        case RollPhase.Active:
                            height = rollHeight;
                            color = RollActiveColor;
                            // Yuvarlanma hızı kat edilen mesafeyle eşleşir (kayma görüntüsü yok).
                            rollAngle -= m.runSpeed / (Mathf.PI * rollHeight) * 360f * Time.deltaTime;
                            angle = rollAngle;
                            break;
                        case RollPhase.End:
                            height = Mathf.Lerp(rollHeight, standHeight, t);
                            color = RollEndColor;
                            angle = Mathf.LerpAngle(rollAngle, 0f, t);
                            break;
                    }
                    break;

                case KojiState.Dead:
                    color = DeadColor;
                    break;
            }

            if (controller.State != KojiState.Rolling) rollAngle = 0f;

            landSquash = Mathf.MoveTowards(landSquash, 0f, Time.deltaTime / 0.12f);
            float squash = controller.State == KojiState.Running ? landSquash * 0.15f : 0f;

            float drawWidth = width * (1f + squash);
            float drawHeight = height * (1f - squash);

            pivot.localPosition = new Vector3(0f, drawHeight * 0.5f, 0f);
            pivot.localRotation = Quaternion.Euler(0f, 0f, angle);
            body.localScale = new Vector3(drawWidth, drawHeight, 1f);
            if (bodyRenderer != null) bodyRenderer.color = color;

            if (scarf != null)
            {
                // Atkı: boyun hizasından geriye uzanan turuncu şerit (geçici).
                float neckY = drawHeight * 0.5f - Mathf.Min(0.3f, drawHeight * 0.3f);
                scarf.localPosition = new Vector3(-drawWidth * 0.5f - 0.12f, neckY, -0.01f);
                scarf.localScale = new Vector3(0.36f, 0.12f, 1f);
            }
        }

        static float EaseInOut(float t) => t * t * (3f - 2f * t);
    }
}
