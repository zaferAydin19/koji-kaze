using UnityEngine;

namespace KojiKaze.Presentation
{
    /// <summary>
    /// Sunum katmanının (animasyon, squash & stretch, atkı, kafa bandı uçları) ayarları.
    /// Hareket ayarlarından (KojiMovementSettings) tamamen ayrıdır: buradaki hiçbir değer fiziği etkilemez.
    /// Play Mode sırasında Inspector'dan canlı ayarlanabilir.
    /// </summary>
    [CreateAssetMenu(menuName = "KOJI KAZE/Presentation Settings", fileName = "KojiPresentationSettings")]
    public sealed class KojiPresentationSettings : ScriptableObject
    {
        [Header("İniş squash (Faz 03 ile aynı: %15, 0,12 sn)")]
        [Range(0f, 0.5f)] public float landSquashAmount = 0.15f;
        [Min(0.01f)] public float landSquashRecoverTime = 0.12f;

        [Header("Zıplama stretch (0 = kapalı)")]
        [Tooltip("Zıplama anında dikey uzama oranı. Varsayılan kapalı; cihazda denemek için 0,08–0,12 önerilir.")]
        [Range(0f, 0.5f)] public float jumpStretchAmount = 0f;
        [Min(0.01f)] public float jumpStretchRecoverTime = 0.15f;

        [Header("Animasyon")]
        [Tooltip("İniş pozunun süresi (sn). Bu süre içinde gelen dokunuş zıplamayı yine aynı karede başlatır.")]
        [Min(0.01f)] public float landPoseDuration = 0.12f;

        [Tooltip("Bir koşu döngüsünde (iki adım) kat edilen mesafe (birim). Koşu animasyonu hızı = koşu hızı / bu değer.")]
        [Min(0.1f)] public float runStrideLength = 1.9f;

        [Header("Atkı (tek uzun kuyruk)")]
        public ClothChainSettings scarf = ClothChainSettings.DefaultScarf();

        [Header("Kafa bandı uçları (atkıdan bağımsız, daha küçük hareket)")]
        public ClothChainSettings headbandTail = ClothChainSettings.DefaultHeadbandTail();

        void OnValidate()
        {
            scarf?.Clamp(6, 10);
            headbandTail?.Clamp(2, 6);
        }
    }
}
