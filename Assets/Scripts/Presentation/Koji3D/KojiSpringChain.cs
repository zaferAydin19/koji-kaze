using System;
using UnityEngine;

namespace KojiKaze.Presentation.Koji3D
{
    [Serializable]
    public struct KojiSpringSettings
    {
        [Tooltip("Yayın doğal frekansı (Hz). Yüksek = sert, dinlenme pozuna hızlı döner.")]
        [Min(0.1f)] public float frequency;
        [Tooltip("Sönüm oranı. 1 = kritik (salınımsız). 0,6–0,9 arası yumuşak ve titreşimsiz.")]
        [Range(0.1f, 2f)] public float dampingRatio;
        [Tooltip("Her halkanın dinlenme yönünden en fazla sapması (derece). Zincir ucu toplamı = halka sayısı × bu değer.")]
        [Range(0f, 60f)] public float maxAnglePerBone;
        [Tooltip("Hava sürtünmesi: karakter ilerledikçe ucu geriye iten kuvvet (koşuda rüzgâr etkisi).")]
        [Min(0f)] public float airDrag;
        [Tooltip("Kök hareketinin ne kadarı uçta gecikme yaratır. 0 = uç köke yapışık taşınır (sert saç), 1 = tam atalet (kumaş).")]
        [Range(0f, 1f)] public float inertia;
        [Tooltip("Her halkanın ebeveynine göre en yüksek açısal hızı (derece/sn): sınırdan sınıra tek karede atlamayı önler.")]
        [Min(1f)] public float maxAngularSpeed;

        /// <summary>Sert, dikenli saç: hafif ve gecikmeli tepki, en fazla 2 × 5° = 10°.</summary>
        public static KojiSpringSettings Hair => new KojiSpringSettings
        {
            frequency = 6f, dampingRatio = 0.9f, maxAnglePerBone = 5f, airDrag = 0.35f,
            inertia = 0.25f, maxAngularSpeed = 240f
        };

        /// <summary>Kafa bandı kuyrukları: kumaş, rüzgârda geride savrulur, en fazla 3 × 12° = 36°.</summary>
        public static KojiSpringSettings BandTail => new KojiSpringSettings
        {
            frequency = 2.4f, dampingRatio = 0.7f, maxAnglePerBone = 12f, airDrag = 2.4f,
            inertia = 0.8f, maxAngularSpeed = 720f
        };
    }

    /// <summary>
    /// R2 (Koji 3D): saç ve kafa bandı kuyrukları için yay zinciri. Humanoid klipler bu kemikleri taşımaz;
    /// hareketleri yalnızca buradan gelir. Kurallar:
    /// - Sabit adımlı (1/120 sn) benzetim, kare hızından bağımsızdır: 30 ve 144 FPS aynı sonucu verir.
    /// - Ölçekli zaman (Time.deltaTime) kullanır: timeScale = 0 (duraklatma, hit-stop) zinciri dondurur;
    ///   ağır çekim zinciri de aynı oranda yavaşlatır.
    /// - Her halkanın sapması maxAnglePerBone ile sınırlıdır (saç ≤ 5° × 2 = 10°, R1 kararı).
    /// - Işınlanma (yeniden doğma) algılanınca zincir dinlenme pozuna sıfırlanır.
    /// Animator ve KojiAnimationDriver'dan sonra çalışır (LateUpdate, sıra 150). Fiziğe hiçbir şey yazmaz.
    /// </summary>
    [DefaultExecutionOrder(150)]
    public sealed class KojiSpringChain : MonoBehaviour
    {
        public const float Step = 1f / 120f;
        const float MaxSimulatedPerFrame = 0.1f;
        const float TeleportDistance = 1.5f;

        [SerializeField] Transform[] bones;
        [SerializeField] KojiSpringSettings settings = KojiSpringSettings.Hair;

        Quaternion[] restLocal;
        Vector3[] tipLocal;     // her kemiğin ucu, kemiğin kendi uzayında
        float[] length;
        Vector3[] tip, velocity, lastPivot;
        Quaternion[] worldRot, localRot;
        Vector3 prevPivot;
        Quaternion prevParentRot;
        float accumulator;
        bool initialized;

        /// <summary>Tüm Koji 3D zincirlerinin son karedeki toplam benzetim süresi (ms, ölçüm için).</summary>
        public static float LastFrameCostMs { get; private set; }
        static int costFrame = -1;
        static readonly System.Diagnostics.Stopwatch Watch = new System.Diagnostics.Stopwatch();

        public KojiSpringSettings Settings { get => settings; set => settings = value; }
        public Transform[] Bones => bones;
        public int StepsLastFrame { get; private set; }

        public void Configure(Transform[] chain, KojiSpringSettings springSettings)
        {
            bones = chain;
            settings = springSettings;
            initialized = false;
        }

        void OnEnable() => initialized = false;

        void Initialize()
        {
            int n = bones.Length;
            restLocal = new Quaternion[n]; tipLocal = new Vector3[n]; length = new float[n];
            tip = new Vector3[n]; velocity = new Vector3[n]; lastPivot = new Vector3[n]; worldRot = new Quaternion[n]; localRot = new Quaternion[n];
            for (int i = 0; i < n; i++)
            {
                restLocal[i] = bones[i].localRotation;
                if (i + 1 < n) tipLocal[i] = bones[i + 1].localPosition;
                else
                {
                    // Son halkanın ucu: önceki halkanın yönünde, onun boyunun %80'i kadar uzatılır.
                    var parent = bones[i].parent;
                    Vector3 dirWorld = bones[i].position - parent.position;
                    tipLocal[i] = bones[i].InverseTransformVector(dirWorld * 0.8f);
                    if (tipLocal[i].sqrMagnitude < 1e-8f) tipLocal[i] = Vector3.up * 0.05f;
                }
                length[i] = bones[i].TransformVector(tipLocal[i]).magnitude;
                localRot[i] = restLocal[i];
            }
            ResetToRest();
            initialized = true;
        }

        /// <summary>Zinciri dinlenme pozuna ve sıfır hıza döndürür.</summary>
        public void ResetToRest()
        {
            var root = bones[0];
            prevPivot = root.position;
            prevParentRot = root.parent.rotation;
            accumulator = 0f;
            Quaternion parentRot = prevParentRot;
            Vector3 pivot = prevPivot;
            for (int i = 0; i < bones.Length; i++)
            {
                var rest = parentRot * restLocal[i];
                Vector3 offset = rest * Vector3.Scale(tipLocal[i], bones[i].lossyScale);
                tip[i] = pivot + offset.normalized * length[i];
                velocity[i] = Vector3.zero;
                lastPivot[i] = pivot;
                worldRot[i] = rest;
                localRot[i] = restLocal[i];
                parentRot = rest;
                pivot = tip[i];
            }
        }

        void LateUpdate()
        {
            if (bones == null || bones.Length == 0) return;
            if (!initialized) Initialize();
            if (costFrame != Time.frameCount) { costFrame = Time.frameCount; LastFrameCostMs = 0f; }
            Watch.Restart();
            Tick(Time.deltaTime);
            Watch.Stop();
            LastFrameCostMs += (float)Watch.Elapsed.TotalMilliseconds;
        }

        /// <summary>Bir karelik benzetim (testler kare hızını taklit etmek için doğrudan çağırabilir).</summary>
        public void Tick(float dt)
        {
            if (!initialized) Initialize();
            var root = bones[0];
            Vector3 curPivot = root.position;
            Quaternion curParentRot = root.parent.rotation;
            StepsLastFrame = 0;

            if (dt > 0f)
            {
                if ((curPivot - prevPivot).magnitude > TeleportDistance) { ResetToRest(); prevPivot = curPivot; prevParentRot = curParentRot; }
                dt = Mathf.Min(dt, MaxSimulatedPerFrame);
                float start = accumulator;
                accumulator += dt;
                float elapsed = 0f;
                Vector3 pivotVelocity = (curPivot - prevPivot) / dt;
                while (accumulator >= Step)
                {
                    accumulator -= Step;
                    elapsed += Step;
                    // Kare içi zaman oranı: kök pivotu ve ebeveyn yönü bu oranla ara değerlenir.
                    float a = Mathf.Clamp01((elapsed - start) / dt);
                    Simulate(Vector3.Lerp(prevPivot, curPivot, a), Quaternion.Slerp(prevParentRot, curParentRot, a),
                        pivotVelocity, Step);
                    StepsLastFrame++;
                }
                prevPivot = curPivot;
                prevParentRot = curParentRot;
            }

            // Sonucu yaz (dt = 0 olsa bile: başka bir sistem kemiği sıfırlamışsa son poz korunur).
            for (int i = 0; i < bones.Length; i++) bones[i].localRotation = localRot[i];
        }

        void Simulate(Vector3 rootPivot, Quaternion rootParentRot, Vector3 rootPivotVelocity, float h)
        {
            float w = 2f * Mathf.PI * settings.frequency;
            float k = w * w, c = 2f * settings.dampingRatio * w;
            Quaternion parentRot = rootParentRot;
            Vector3 pivot = rootPivot;
            Vector3 pivotVel = rootPivotVelocity;
            for (int i = 0; i < bones.Length; i++)
            {
                var rest = parentRot * restLocal[i];
                Vector3 restDir = (rest * Vector3.Scale(tipLocal[i], bones[i].lossyScale)).normalized;
                Vector3 target = pivot + restDir * length[i];

                // Atalet: kökün bu adımdaki yer değiştirmesinin (1 - inertia) kadarı uca doğrudan taşınır.
                Vector3 previous = tip[i] + (1f - settings.inertia) * (pivot - lastPivot[i]);
                lastPivot[i] = pivot;
                Vector3 relVelocity = velocity[i] - (1f - settings.inertia) * pivotVel;

                // Yay (hedefe), pivotla göreli sönüm, havaya göre sürtünme (rüzgâr).
                Vector3 acc = k * (target - previous) - c * (relVelocity - settings.inertia * pivotVel)
                              - settings.airDrag * velocity[i];
                relVelocity += acc * h;
                Vector3 p = previous + relVelocity * h;

                // Kısıtlar: sabit boy, en büyük sapma açısı, en yüksek açısal hız (ebeveyne göre).
                Vector3 dir = p - pivot;
                if (dir.sqrMagnitude < 1e-10f) dir = restDir;
                dir.Normalize();
                float angle = Vector3.Angle(restDir, dir);
                if (angle > settings.maxAnglePerBone)
                    dir = Vector3.Slerp(restDir, dir, settings.maxAnglePerBone / angle).normalized;
                var local = Quaternion.Inverse(parentRot) * (Quaternion.FromToRotation(restDir, dir) * rest);
                local = Quaternion.RotateTowards(localRot[i], local, settings.maxAngularSpeed * h);
                var rot = parentRot * local;
                dir = (rot * Vector3.Scale(tipLocal[i], bones[i].lossyScale)).normalized;
                Vector3 constrained = pivot + dir * length[i];
                velocity[i] = (constrained - tip[i]) / h;
                tip[i] = constrained;

                worldRot[i] = rot;
                localRot[i] = local;
                parentRot = rot;
                pivot = tip[i];
                pivotVel = velocity[i];
            }
        }

        /// <summary>
        /// Zincir ucunun, ebeveyn kemiği dinlenme yönündeyken olacağı yöne göre toplam sapması (derece).
        /// Saç için ≤ 10° olmalıdır.
        /// </summary>
        public float TipDeflection()
        {
            if (!initialized) return 0f;
            var parentRot = bones[0].parent.rotation;
            Quaternion restChain = parentRot;
            for (int i = 0; i < bones.Length; i++) restChain = restChain * restLocal[i];
            Vector3 restDir = restChain * tipLocal[bones.Length - 1];
            Vector3 cur = bones[bones.Length - 1].rotation * tipLocal[bones.Length - 1];
            return Vector3.Angle(restDir, cur);
        }
    }
}
