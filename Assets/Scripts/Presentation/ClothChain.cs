using System;
using KojiKaze.Player;
using KojiKaze.Player.Abilities;
using UnityEngine;

namespace KojiKaze.Presentation
{
    /// <summary>Basit prosedürel zincirin (atkı, kafa bandı ucu) ayarları.</summary>
    [Serializable]
    public sealed class ClothChainSettings
    {
        [Tooltip("Bağlantı noktası sayısı (bağlantı noktası dahil).")]
        public int points = 8;

        [Tooltip("İki nokta arası mesafe (birim).")]
        [Min(0.01f)] public float segmentLength = 0.17f;

        [Tooltip("Hızlı harekette izin verilen uzama oranı (0,12 = %12).")]
        [Range(0f, 0.3f)] public float maxStretch = 0.12f;

        [Tooltip("Aşağı çekim (birim/sn²). Gerçek yerçekiminden hafiftir; atkı havada süzülür.")]
        [Min(0f)] public float gravity = 3.5f;

        [Tooltip("Hava sürtünmesi (1/sn). Yüksek değer = koşarken daha yatay ve sakin.")]
        [Min(0f)] public float airDrag = 5f;

        [Tooltip("Dinlenme şekline çekme gücü. Yüksek değer = daha az ve daha kontrollü hareket.")]
        [Min(0f)] public float shapeStiffness = 4f;

        [Tooltip("Bükülme direnci (0–1). Keskin kırılmaları yumuşatır; yüksek değer = daha düz şerit.")]
        [Range(0f, 1f)] public float bendStiffness = 0.3f;

        [Tooltip("Dinlenme yönü (Koji sağa koşar; atkı geriye ve hafif yukarı uzanır).")]
        public Vector2 restDirection = new Vector2(-1f, 0.12f);

        [Tooltip("Dalgalanma büyüklüğü (birim/sn²).")]
        [Min(0f)] public float flutterAmplitude = 3f;

        [Tooltip("Dalgalanma sıklığı (radyan/sn).")]
        [Min(0f)] public float flutterFrequency = 10f;

        [Tooltip("Zincir hiçbir zaman Koji'nin önüne geçmez (takla/yerde taklada gövdenin içinden geçmeyi önler).")]
        public bool keepBehind = true;

        [Min(0f)] public float behindMargin = 0.05f;

        [Tooltip("Zemin üstünde bırakılan pay (birim).")]
        [Min(0f)] public float floorOffset = 0.03f;

        [Min(0.001f)] public float startWidth = 0.16f;
        [Min(0.001f)] public float endWidth = 0.06f;
        public Color color = new Color(1.00f, 0.42f, 0.10f);

        public static ClothChainSettings DefaultScarf() => new ClothChainSettings();

        public static ClothChainSettings DefaultHeadbandTail() => new ClothChainSettings
        {
            points = 4,
            segmentLength = 0.085f,
            maxStretch = 0.06f,
            gravity = 5f,
            airDrag = 8f,
            shapeStiffness = 60f,
            bendStiffness = 0.5f,
            restDirection = new Vector2(-1f, -0.35f),
            flutterAmplitude = 2.5f,
            flutterFrequency = 14f,
            keepBehind = true,
            behindMargin = 0.02f,
            floorOffset = 0.02f,
            startWidth = 0.065f,
            endWidth = 0.03f,
            color = new Color(0.93f, 0.93f, 0.96f)
        };

        public void Clamp(int minPoints, int maxPoints)
        {
            points = Mathf.Clamp(points, minPoints, maxPoints);
            segmentLength = Mathf.Max(0.01f, segmentLength);
            if (restDirection.sqrMagnitude < 1e-4f) restDirection = Vector2.left;
        }

        public float RestLength => segmentLength * (points - 1);
    }

    /// <summary>
    /// Zincir hesabı (saf C#, test edilebilir). Gerçekçi kumaş simülasyonu değildir:
    /// Verlet adımı + "lideri takip et" uzunluk kısıtı + zemin ve "Koji'nin arkasında kal" sınırları.
    /// Dünya koordinatında çalışır; Koji sağa koştukça noktalar sürtünmeyle geride kalır ve atkı arkaya uzanır.
    /// </summary>
    public sealed class ClothChainSolver
    {
        readonly ClothChainSettings settings;
        Vector2[] positions;
        Vector2[] previous;
        Vector2 lastAnchor;
        float time;
        float phase;

        public ClothChainSolver(ClothChainSettings settings, float phaseOffset = 0f)
        {
            this.settings = settings;
            phase = phaseOffset;
        }

        public Vector2[] Positions => positions;
        public int Count => positions?.Length ?? 0;
        public bool IsInitialized => positions != null && positions.Length == settings.points;

        /// <summary>Teleport sayılacak anchor sıçraması (birim). Yeniden doğmada zincirin "uzaması"nı önler.</summary>
        public const float TeleportDistance = 2f;

        public void Reset(Vector2 anchor)
        {
            int n = Mathf.Max(2, settings.points);
            positions = new Vector2[n];
            previous = new Vector2[n];
            Vector2 dir = settings.restDirection.normalized;
            for (int i = 0; i < n; i++)
            {
                positions[i] = anchor + dir * (settings.segmentLength * i);
                previous[i] = positions[i];
            }
            lastAnchor = anchor;
        }

        /// <param name="anchor">Bağlantı noktası (dünya).</param>
        /// <param name="dt">Sabit adım süresi.</param>
        /// <param name="floorY">Zemin yüksekliği; bilinmiyorsa null (havada).</param>
        public void Step(Vector2 anchor, float dt, float? floorY)
        {
            if (!IsInitialized || (anchor - lastAnchor).sqrMagnitude > TeleportDistance * TeleportDistance)
                Reset(anchor);

            time += dt;
            int n = positions.Length;
            float damping = Mathf.Exp(-settings.airDrag * dt);
            Vector2 restDir = settings.restDirection.normalized;
            Vector2 flutterAxis = new Vector2(-restDir.y, restDir.x);

            positions[0] = anchor;
            previous[0] = anchor;

            for (int i = 1; i < n; i++)
            {
                float weight = i / (float)(n - 1); // uca doğru artar
                Vector2 velocity = (positions[i] - previous[i]) * damping;
                previous[i] = positions[i];

                Vector2 accel = new Vector2(0f, -settings.gravity);
                accel += flutterAxis * (settings.flutterAmplitude * weight *
                                        Mathf.Sin(settings.flutterFrequency * time - i * 0.6f + phase));
                Vector2 rest = anchor + restDir * (settings.segmentLength * i);
                accel += (rest - positions[i]) * settings.shapeStiffness;

                positions[i] += velocity + accel * (dt * dt);
            }

            float maxLen = settings.segmentLength * (1f + settings.maxStretch);
            for (int i = 1; i < n; i++)
            {
                Vector2 delta = positions[i] - positions[i - 1];
                float dist = delta.magnitude;
                if (dist < 1e-5f)
                {
                    positions[i] = positions[i - 1] + restDir * settings.segmentLength;
                }
                else if (dist > maxLen || dist < settings.segmentLength)
                {
                    float target = Mathf.Clamp(dist, settings.segmentLength, maxLen);
                    positions[i] = positions[i - 1] + delta * (target / dist);
                }

                // Bükülme yumuşatma: önceki segmentin uzantısına doğru çek (keskin "zikzak" oluşmaz).
                if (i >= 2 && settings.bendStiffness > 0f)
                {
                    Vector2 prevDir = positions[i - 1] - positions[i - 2];
                    float prevLen = prevDir.magnitude;
                    if (prevLen > 1e-5f)
                    {
                        Vector2 current = positions[i] - positions[i - 1];
                        float len = current.magnitude;
                        Vector2 straight = positions[i - 1] + prevDir * (len / prevLen);
                        positions[i] = Vector2.Lerp(positions[i], straight, settings.bendStiffness);
                        Vector2 fixedDelta = positions[i] - positions[i - 1];
                        float fixedLen = fixedDelta.magnitude;
                        if (fixedLen > 1e-5f) positions[i] = positions[i - 1] + fixedDelta * (len / fixedLen);
                    }
                }

                if (settings.keepBehind && positions[i].x > anchor.x + settings.behindMargin)
                    positions[i].x = anchor.x + settings.behindMargin;

                if (floorY.HasValue && positions[i].y < floorY.Value + settings.floorOffset)
                {
                    positions[i].y = floorY.Value + settings.floorOffset;
                    previous[i].y = positions[i].y; // zemine değince sekmez, üstünde kayar
                }

                if (!IsFinite(positions[i]))
                {
                    Reset(anchor);
                    return;
                }
            }

            lastAnchor = anchor;
        }

        static bool IsFinite(Vector2 v) => !(float.IsNaN(v.x) || float.IsNaN(v.y) ||
                                             float.IsInfinity(v.x) || float.IsInfinity(v.y));
    }

    /// <summary>
    /// Atkı veya kafa bandı ucu. Bağlantı noktasını (animasyonlu iskeletteki bir nokta) izler ve LineRenderer ile
    /// incelen bir şerit olarak çizilir. Animasyon ve squash/dönüş katmanlarından sonra çalışır.
    /// </summary>
    [DefaultExecutionOrder(100)]
    [RequireComponent(typeof(LineRenderer))]
    public sealed class ClothChain : MonoBehaviour
    {
        public enum ChainKind { Scarf, HeadbandTail }

        [SerializeField] KojiPresentationSettings settings;
        [SerializeField] ChainKind kind = ChainKind.Scarf;
        [SerializeField] Transform anchor;
        [SerializeField] KojiController controller;
        [SerializeField] float phaseOffset;

        const float StepTime = 1f / 60f;
        const int MaxStepsPerFrame = 4;

        ClothChainSolver solver;
        LineRenderer line;
        Vector3[] linePositions;
        float accumulator;

        public ClothChainSolver Solver => solver;
        public Transform Anchor => anchor;
        public ChainKind Kind => kind;
        ClothChainSettings ChainSettings => kind == ChainKind.Scarf ? settings.scarf : settings.headbandTail;

        public void Bind(KojiPresentationSettings presentation, ChainKind chainKind, Transform anchorPoint,
            KojiController koji, float phase)
        {
            settings = presentation;
            kind = chainKind;
            anchor = anchorPoint;
            controller = koji;
            phaseOffset = phase;
            solver = null;
        }

        void OnEnable()
        {
            line = GetComponent<LineRenderer>();
            if (controller != null) controller.Respawned += ResetChain;
            ResetChain();
        }

        void OnDisable()
        {
            if (controller != null) controller.Respawned -= ResetChain;
        }

        public void ResetChain()
        {
            solver = null;
            accumulator = 0f;
        }

        void EnsureSolver()
        {
            if (settings == null || anchor == null) return;
            var chain = ChainSettings;
            if (solver == null || solver.Count != chain.points)
            {
                solver = new ClothChainSolver(chain, phaseOffset);
                solver.Reset(anchor.position);
            }
        }

        void LateUpdate()
        {
            EnsureSolver();
            if (solver == null) return;

            accumulator = Mathf.Min(accumulator + Time.deltaTime, StepTime * MaxStepsPerFrame);
            float? floor = FloorY();
            while (accumulator >= StepTime)
            {
                solver.Step(anchor.position, StepTime, floor);
                accumulator -= StepTime;
            }

            if (!solver.IsInitialized) solver.Reset(anchor.position);
            UpdateLine();
        }

        float? FloorY()
        {
            if (controller == null || !controller.IsInitialized) return null;
            var motor = controller.Motor;
            bool onGround = motor.IsGrounded &&
                            !(controller.State == KojiState.Rolling && controller.Roll.Phase == RollPhase.Dropping);
            return onGround ? motor.Position.y : (float?)null;
        }

        void UpdateLine()
        {
            if (line == null) line = GetComponent<LineRenderer>();
            var points = solver.Positions;
            if (linePositions == null || linePositions.Length != points.Length)
                linePositions = new Vector3[points.Length];
            float z = anchor.position.z;
            for (int i = 0; i < points.Length; i++) linePositions[i] = new Vector3(points[i].x, points[i].y, z);

            var chain = ChainSettings;
            line.positionCount = linePositions.Length;
            line.SetPositions(linePositions);
            line.startWidth = chain.startWidth;
            line.endWidth = chain.endWidth;
            line.startColor = chain.color;
            line.endColor = chain.color;
        }
    }
}
