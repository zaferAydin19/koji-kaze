using KojiKaze.Player;
using UnityEngine;

namespace KojiKaze.Presentation.Koji3D
{
    /// <summary>
    /// R2 (Koji 3D): yerde takla top pozu yuvarlak değil, ovaldir (saç, kalça, ayaklar, kın) ve oynanış kutusunun
    /// takla yarıçapından (RollHeight / 2) büyüktür; sabit merkez etrafında dönerken bazı açılarda zemine girer.
    /// Bu bileşen yalnızca 3D görselde, takla süresince Squash katmanını yukarı kaldırır: o karedeki en alt nokta
    /// tam zemine (Koji'nin taban çizgisine) değer — yuvarlanan oval gibi.
    ///
    /// En alt nokta, modelin dış sınırına yakın birkaç yüz köşeden (kurulumda seçilir) her karede Unity'nin deri
    /// ağırlıklarıyla (bone weights + bindpose) hesaplanır; böylece Animator pozu, takla dönüşü ve yay zincirli
    /// saç/bant salınımı birlikte hesaba girer. Kalite ayarındaki kemik etkisi sayısına (QualitySettings.skinWeights)
    /// uyar. Fiziğe, collider'a ve KojiAnimationDriver'a dokunmaz; sürücü Squash katmanının yalnızca ölçeğini yazar.
    /// Sıra: sürücü LateUpdate (10) → yay zincirleri (150) → bu bileşen (160).
    /// </summary>
    [DefaultExecutionOrder(160)]
    public sealed class KojiRollLift : MonoBehaviour
    {
        public const int MaxInfluences = 4;

        [SerializeField] KojiController controller;
        [SerializeField] Transform squashLayer;
        [SerializeField] Transform[] skinBones = new Transform[0];
        [SerializeField] Matrix4x4[] bindposes = new Matrix4x4[0];
        [Tooltip("Yoklama köşelerinin mesh (bind) uzayındaki konumu.")]
        [SerializeField] Vector3[] points = new Vector3[0];
        [Tooltip("Köşe başına 4 etki: skinBones sırası (azalan ağırlık).")]
        [SerializeField] int[] influenceBone = new int[0];
        [SerializeField] float[] influenceWeight = new float[0];

        Matrix4x4[] skin;

        public float CurrentOffset { get; private set; }
        public float LastLowest { get; private set; }
        public int PointCount => points != null ? points.Length : 0;

        public void Configure(KojiController koji, Transform squash, Transform[] bones, Matrix4x4[] bindPoses,
            Vector3[] bindPoints, int[] bonePerInfluence, float[] weightPerInfluence)
        {
            controller = koji;
            squashLayer = squash;
            skinBones = bones ?? new Transform[0];
            bindposes = bindPoses ?? new Matrix4x4[0];
            points = bindPoints ?? new Vector3[0];
            influenceBone = bonePerInfluence ?? new int[0];
            influenceWeight = weightPerInfluence ?? new float[0];
            skin = null;
        }

        /// <summary>Kalite ayarındaki kemik etkisi sayısı (1, 2 veya 4; sınırsız = 4).</summary>
        public static int ActiveInfluences()
        {
            switch (QualitySettings.skinWeights)
            {
                case SkinWeights.OneBone: return 1;
                case SkinWeights.TwoBones: return 2;
                default: return MaxInfluences;
            }
        }

        /// <summary>Yoklama köşelerinin <paramref name="frame"/> uzayındaki en alçak y'si (deri ağırlıklarıyla).</summary>
        public float LowestY(Transform frame, int influences)
        {
            int nb = skinBones.Length;
            if (skin == null || skin.Length != nb) skin = new Matrix4x4[nb];
            var toFrame = frame.worldToLocalMatrix;
            for (int b = 0; b < nb; b++)
                skin[b] = skinBones[b] != null ? toFrame * skinBones[b].localToWorldMatrix * bindposes[b] : Matrix4x4.zero;

            float low = float.PositiveInfinity;
            for (int p = 0; p < points.Length; p++)
            {
                var v = points[p];
                float y = 0f, wsum = 0f;
                int k0 = p * MaxInfluences;
                for (int k = 0; k < influences; k++)
                {
                    float w = influenceWeight[k0 + k];
                    if (w <= 0f) break;
                    var m = skin[influenceBone[k0 + k]];
                    y += w * (m.m10 * v.x + m.m11 * v.y + m.m12 * v.z + m.m13);
                    wsum += w;
                }
                if (wsum > 0f) low = Mathf.Min(low, y / wsum);
            }
            return low;
        }

        void LateUpdate()
        {
            if (controller == null || squashLayer == null || !controller.IsInitialized) return;
            float target = 0f;
            if (controller.State == KojiState.Rolling && points.Length > 0)
            {
                // Şu anki kaldırma çıkarılarak, kaldırmasız en alt nokta bulunur; o kadar yukarı kaldırılır.
                float offset = squashLayer.localPosition.y;
                LastLowest = LowestY(controller.transform, ActiveInfluences()) - offset;
                target = Mathf.Max(0f, -LastLowest);
            }
            CurrentOffset = target;
            squashLayer.localPosition = new Vector3(0f, CurrentOffset, 0f);
        }
    }
}
