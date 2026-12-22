using UnityEngine;

namespace KojiKaze.Player
{
    /// <summary>Yerde takla bittiğinde Koji'nin üstü doluysa ne olacağı (OD-31, henüz karar verilmedi).</summary>
    public enum RollCeilingBehavior
    {
        /// <summary>Öneri A: üst boşalana kadar yerde takla uzar.</summary>
        ExtendUntilClear,
        /// <summary>Seçenek B: Koji normal boya döner; tavan ölümcülse ölür.</summary>
        StandUpAnyway
    }

    /// <summary>Havadayken aşağı kaydırmanın davranışı (OD-30, henüz karar verilmedi).</summary>
    public enum AirSwipeDownBehavior
    {
        /// <summary>Özel hareket yok. Sadece yere çok yakınsa yerde takla tamponlanır.</summary>
        None,
        /// <summary>Öneri: dalış (hızlı iniş) + inişte otomatik yerde takla.</summary>
        Dive
    }

    /// <summary>
    /// Koji'nin tüm hareket değerleri. Kodda sabit sayı yoktur; her şey buradan okunur.
    /// Play Mode'da bu dosyadaki değerler değiştirildiğinde etkisi anında görülür.
    /// Not: Play Mode'da yapılan değişiklikler asset'e kalıcı olarak yazılır.
    /// </summary>
    [CreateAssetMenu(fileName = "KojiMovementSettings", menuName = "KOJI KAZE/Movement Settings")]
    public sealed class KojiMovementSettings : ScriptableObject
    {
        [Header("Koşu (OD-08: bölüm içinde sabit)")]
        [Tooltip("Koji'nin sağa koşu hızı (birim/sn).")]
        [Min(0.1f)] public float runSpeed = 8f;

        [Header("Zıplama (OD-02: sabit yükseklik)")]
        [Tooltip("Hedef zıplama yüksekliği (birim). Gerçek tepe, ayrık fizik adımı nedeniyle ~%3-4 daha alçak olur.")]
        [Min(0.1f)] public float jumpHeight = 2.6f;
        [Tooltip("Tepe noktasına varış süresi (sn). Yerçekimi bu iki değerden hesaplanır.")]
        [Min(0.05f)] public float timeToApex = 0.38f;
        [Tooltip("Düşüşte yerçekimi çarpanı. >1 = daha keskin iniş.")]
        [Min(1f)] public float fallGravityMultiplier = 1.7f;
        [Tooltip("Tepe noktası civarında yerçekimi çarpanı. <1 = kısa 'asılı kalma'.")]
        [Range(0.1f, 1f)] public float apexGravityMultiplier = 0.6f;
        [Tooltip("Dikey hız bu değerin altındayken 'tepe noktası' sayılır.")]
        [Min(0f)] public float apexVelocityThreshold = 1.5f;
        [Tooltip("Maksimum düşüş hızı (birim/sn).")]
        [Min(1f)] public float maxFallSpeed = 22f;

        [Header("Adil kontrol yardımcıları")]
        [Tooltip("Platform kenarından düştükten sonra hâlâ zıplanabilen süre (sn).")]
        [Min(0f)] public float coyoteTime = 0.08f;
        [Tooltip("Yere inmeden önce yapılan dokunuşun hatırlanma süresi (sn).")]
        [Min(0f)] public float jumpBufferTime = 0.10f;
        [Tooltip("Yere inmeden önce yapılan aşağı kaydırmanın hatırlanma süresi (sn).")]
        [Min(0f)] public float rollBufferTime = 0.10f;

        [Header("Gövde ve çarpışma")]
        [Tooltip("Ayaktayken fizik gövdesinin boyutu (genişlik, yükseklik).")]
        public Vector2 bodySize = new Vector2(0.8f, 1.6f);
        [Tooltip("Ölüm alanının (hurtbox) gövdeden toplam ne kadar küçük olduğu (genişlik, yükseklik).")]
        public Vector2 hurtboxInset = new Vector2(0.24f, 0.2f);
        [Tooltip("Zemin kontrol mesafesi (birim).")]
        [Min(0.005f)] public float groundCheckDistance = 0.06f;
        [Tooltip("Gövde köşelerinin yuvarlaklığı. Zemin birleşim yerlerine takılmayı önler.")]
        [Range(0f, 0.2f)] public float edgeRadius = 0.04f;

        [Header("Takla / Flip (OD-01: havada ikinci dokunuş)")]
        [Tooltip("Takla yeteneği açık mı? Kapalıyken havada ikinci dokunuş özel hareket üretmez.")]
        public bool flipUnlocked = true;
        [Tooltip("Bir hava süresinde yapılabilecek takla sayısı (öneri: 1).")]
        [Min(0)] public int flipsPerAirtime = 1;
        [Tooltip("Takla dönüşünün süresi (sn).")]
        [Min(0.05f)] public float flipDuration = 0.32f;
        [Tooltip("Takla başında dikey hız takviyesi. 0 = taklanın fiziğe etkisi yok (şu anki varsayılan).")]
        [Min(0f)] public float flipVerticalBoost = 0f;

        [Header("Yerde Takla / Ground Roll (OD-28...OD-31: değerler öneri)")]
        public bool groundRollUnlocked = true;
        [Min(0f)] public float rollStartDuration = 0.06f;
        [Min(0.05f)] public float rollActiveDuration = 0.34f;
        [Min(0f)] public float rollEndDuration = 0.10f;
        [Tooltip("Yerde taklada gövde yüksekliğinin ayakta boya oranı.")]
        [Range(0.3f, 0.9f)] public float rollHeightRatio = 0.5f;
        [Tooltip("OD-29: Aktif aşamada yeni aşağı kaydırma ikinci yerde taklaya kesintisiz geçirir.")]
        public bool allowChainRoll = true;
        [Tooltip("OD-30: Yerde takla sırasında dokunuş hemen zıplatır.")]
        public bool tapCancelsRoll = true;
        [Tooltip("OD-31: Yerde takla bittiğinde üst doluysa ne olacağı.")]
        public RollCeilingBehavior ceilingBehavior = RollCeilingBehavior.ExtendUntilClear;
        [Tooltip("Otomatik uzamanın güvenlik sınırı (sn).")]
        [Min(0f)] public float maxRollExtension = 3f;
        [Tooltip("OD-30: Havada aşağı kaydırma.")]
        public AirSwipeDownBehavior airSwipeDown = AirSwipeDownBehavior.None;
        [Tooltip("Dalış ve zıplamadan yerde taklaya dönüşte aşağı iniş hızı (birim/sn).")]
        [Min(1f)] public float diveSpeed = 24f;

        [Header("Fizik zaman adımı")]
        [Tooltip("Saniyedeki fizik adımı. 60 FPS hedefiyle eşleşmesi için 60.")]
        [Range(30, 120)] public int physicsRate = 60;

        /// <summary>Yükselişteki yerçekimi ivmesi (birim/sn²).</summary>
        public float Gravity => 2f * jumpHeight / (timeToApex * timeToApex);

        /// <summary>Zıplamanın başlangıç dikey hızı (birim/sn).</summary>
        public float JumpVelocity => 2f * jumpHeight / timeToApex;

        public float RollHeight => bodySize.y * rollHeightRatio;

        public float RollTotalDuration => rollStartDuration + rollActiveDuration + rollEndDuration;

        void OnValidate()
        {
            bodySize = new Vector2(Mathf.Max(0.1f, bodySize.x), Mathf.Max(0.2f, bodySize.y));
            hurtboxInset = new Vector2(
                Mathf.Clamp(hurtboxInset.x, 0f, bodySize.x * 0.8f),
                Mathf.Clamp(hurtboxInset.y, 0f, RollHeight * 0.8f));
        }
    }
}
