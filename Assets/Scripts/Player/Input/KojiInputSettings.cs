using UnityEngine;

namespace KojiKaze.Player.Input
{
    /// <summary>
    /// Dokunuş ile kaydırmanın nasıl ayrıldığı (OD-26, henüz karar verilmedi).
    /// Her iki seçenek de kodda hazır; buradan veya oyun içindeki hata ayıklama panelinden değiştirilebilir.
    /// </summary>
    public enum GestureStrategy
    {
        /// <summary>
        /// OD-26 Seçenek A: tüm ekran. Dokunuş anında zıplatır; kısa süre içinde aşağı kaydırma gelirse
        /// zıplama yerde taklaya dönüştürülür.
        /// </summary>
        FullScreenConvert,

        /// <summary>
        /// OD-26 Seçenek B: bölünmüş ekran. Sol bölge dokunuş (zıplama/takla), sağ bölge kaydırma (yerde takla).
        /// Sağ bölgede dokunmak zıplatmaz.
        /// </summary>
        SplitScreen
    }

    [CreateAssetMenu(fileName = "KojiInputSettings", menuName = "KOJI KAZE/Input Settings")]
    public sealed class KojiInputSettings : ScriptableObject
    {
        [Header("OD-26 seçeneği")]
        public GestureStrategy strategy = GestureStrategy.FullScreenConvert;

        [Header("Aşağı kaydırma algılama (fiziksel ölçü: milimetre)")]
        [Tooltip("Parmağın aşağı doğru bu kadar milimetre hareket etmesi kaydırma sayılır.")]
        [Range(2f, 20f)] public float swipeDownThresholdMm = 7f;
        [Tooltip("Dik aşağı yönden izin verilen en büyük sapma (derece).")]
        [Range(5f, 80f)] public float swipeMaxAngleDeg = 35f;
        [Tooltip("Kaydırma hareketinin ölçüldüğü zaman penceresi (sn). Daha yavaş sürüklemeler kaydırma sayılmaz.")]
        [Range(0.05f, 1f)] public float swipeWindowSeconds = 0.25f;

        [Header("Seçenek A: zıplamadan yerde taklaya dönüştürme")]
        [Tooltip("Dokunuştan sonra bu süre içinde gelen aşağı kaydırma, zıplamayı yerde taklaya dönüştürür (sn).")]
        [Range(0.02f, 0.3f)] public float conversionWindowSeconds = 0.12f;

        [Header("Seçenek B: bölünmüş ekran")]
        [Tooltip("Sol (dokunuş) bölgesinin ekran genişliğine oranı.")]
        [Range(0.2f, 0.8f)] public float splitRatio = 0.5f;

        [Header("Cihaz")]
        [Tooltip("Cihaz ekran yoğunluğunu bildirmezse kullanılacak DPI.")]
        [Min(50f)] public float fallbackDpi = 160f;

        [Header("Editor test girdileri")]
        [Tooltip("Space / W / Yukarı ok = dokunuş, S / Aşağı ok = aşağı kaydırma.")]
        public bool enableKeyboard = true;
        [Tooltip("Dokunmatik ekran yokken fare ile dokunuş ve kaydırma.")]
        public bool enableMouse = true;
    }
}
