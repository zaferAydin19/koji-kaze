using UnityEngine;

namespace KojiKaze.Gameplay
{
    /// <summary>
    /// Basit yan kaydırmalı kamera (Cinemachine gerekmez).
    /// - Koji yatayda ekranın sol üçte birinde tutulur; sağ taraf ileriyi görmek için geniştir.
    /// - Görünen yükseklik her cihazda sabittir (ortographic size). Geniş ekranlı telefonlar yanlarda biraz daha
    ///   fazla alan görür (ANIMATION_AND_FEEL §6.1).
    /// - Dikey takip ölü bölgeli ve yumuşaktır: normal zıplamalarda kamera oynamaz.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class CameraFollow : MonoBehaviour
    {
        [SerializeField] Transform target;

        [Tooltip("Görünen yüksekliğin yarısı (birim). Tüm cihazlarda aynı.")]
        [SerializeField, Min(1f)] float orthographicSize = 5.5f;

        [Tooltip("Koji'nin ekrandaki yatay konumu (0 = sol kenar, 1 = sağ kenar).")]
        [SerializeField, Range(0.1f, 0.5f)] float targetScreenX = 1f / 3f;

        [Tooltip("Zemin seviyesinde Koji'nin ekrandaki dikey konumu (0 = alt, 1 = üst).")]
        [SerializeField, Range(0.1f, 0.5f)] float targetScreenY = 0.25f;

        [Tooltip("Koji bu kadar yukarı çıkana kadar kamera dikeyde oynamaz (birim).")]
        [SerializeField, Min(0f)] float deadZoneUp = 3f;

        [Tooltip("Koji bu kadar aşağı inene kadar kamera dikeyde oynamaz (birim).")]
        [SerializeField, Min(0f)] float deadZoneDown = 1.5f;

        [SerializeField, Min(0.01f)] float verticalSmoothTime = 0.3f;

        Camera cam;
        float verticalVelocity;

        public Transform Target
        {
            get => target;
            set => target = value;
        }

        void Awake()
        {
            cam = GetComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = orthographicSize;
        }

        void LateUpdate()
        {
            if (target == null) return;
            cam.orthographicSize = orthographicSize;

            Vector3 position = transform.position;
            position.x = DesiredX();

            float anchorY = DesiredY();
            float currentY = position.y;
            float goalY = currentY;
            if (anchorY > currentY + deadZoneUp) goalY = anchorY - deadZoneUp;
            else if (anchorY < currentY - deadZoneDown) goalY = anchorY + deadZoneDown;

            position.y = Mathf.SmoothDamp(currentY, goalY, ref verticalVelocity, verticalSmoothTime,
                Mathf.Infinity, Time.unscaledDeltaTime);
            transform.position = position;
        }

        /// <summary>Yeniden başlamada kamerayı Koji'ye anında taşır.</summary>
        public void SnapToTarget()
        {
            if (target == null) return;
            if (cam == null) cam = GetComponent<Camera>();
            verticalVelocity = 0f;
            transform.position = new Vector3(DesiredX(), DesiredY(), transform.position.z);
        }

        float DesiredX()
        {
            float halfWidth = orthographicSize * cam.aspect;
            // Koji'nin ekranın targetScreenX noktasında görünmesi için kamera merkezinin konumu.
            return target.position.x + halfWidth - 2f * halfWidth * targetScreenX;
        }

        float DesiredY()
        {
            float halfHeight = orthographicSize;
            return target.position.y + halfHeight - 2f * halfHeight * targetScreenY;
        }
    }
}
