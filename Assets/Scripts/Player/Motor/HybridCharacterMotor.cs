using System.Collections.Generic;
using UnityEngine;

namespace KojiKaze.Player.Motor
{
    /// <summary>
    /// OD-27 hibrit hareket motoru.
    /// - Gövde Dynamic Rigidbody2D'dir; Unity çarpışmayı çözer.
    /// - Yatay hız, zıplama hızı ve yerçekimi tamamen bu koddan ve KojiMovementSettings'ten gelir
    ///   (Unity yerçekimi kapalı, sürtünme ve sekme sıfır).
    /// Nesnenin pivotu Koji'nin ayaklarıdır.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
    public sealed class HybridCharacterMotor : MonoBehaviour, ICharacterMotor
    {
        const float GroundNormalMin = 0.7f;
        const float WallNormalMax = -0.85f;
        const float WallCheckDistance = 0.03f;

        [Tooltip("Ölüm alanı: Koji'nin altındaki trigger collider. Boş bırakılırsa çocuk nesnelerde aranır.")]
        [SerializeField] BoxCollider2D hurtbox;

        KojiMovementSettings settings;
        Rigidbody2D body;
        BoxCollider2D bodyCollider;
        ContactFilter2D solidFilter;
        ContactFilter2D anyFilter;
        readonly List<RaycastHit2D> hits = new List<RaycastHit2D>(8);
        readonly List<Collider2D> overlaps = new List<Collider2D>(8);

        public Vector2 Position => body != null ? body.position : (Vector2)transform.position;
        public Vector2 Velocity => body != null ? body.linearVelocity : Vector2.zero;
        public bool IsGrounded { get; private set; }
        public bool IsBlockedAhead { get; private set; }
        public bool IsCrouched { get; private set; }

        bool frozen;

        void Awake() => CacheComponents();

        void CacheComponents()
        {
            if (body != null) return;

            body = GetComponent<Rigidbody2D>();
            bodyCollider = GetComponent<BoxCollider2D>();
            if (hurtbox == null)
            {
                foreach (var col in GetComponentsInChildren<BoxCollider2D>(true))
                {
                    if (col != bodyCollider && col.isTrigger) { hurtbox = col; break; }
                }
            }

            body.bodyType = RigidbodyType2D.Dynamic;
            body.gravityScale = 0f; // Yerçekimini biz uygularız.
            body.constraints = RigidbodyConstraints2D.FreezeRotation;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            body.sleepMode = RigidbodySleepMode2D.NeverSleep;

            // Sürtünmesiz, sekmesiz malzeme yalnızca oyun çalışırken oluşturulur (sahneye kaydedilmez).
            if (Application.isPlaying)
                bodyCollider.sharedMaterial = new PhysicsMaterial2D("KojiNoFriction") { friction = 0f, bounciness = 0f };

            solidFilter = new ContactFilter2D { useTriggers = false };
            anyFilter = new ContactFilter2D { useTriggers = true };
        }

        public void Initialize(KojiMovementSettings movementSettings)
        {
            CacheComponents();
            settings = movementSettings;
            ApplyShape();
        }

        public void PhysicsStep(float deltaTime)
        {
            if (settings == null || frozen) return;

            Vector2 v = body.linearVelocity;

            IsGrounded = v.y <= 0.01f && CheckGround();
            IsBlockedAhead = CheckWall();

            v.x = settings.runSpeed;

            float gravityMultiplier;
            if (IsGrounded) gravityMultiplier = 1f; // zemine bastırır; çarpışma çözümü hızı sıfırlar
            else if (Mathf.Abs(v.y) < settings.apexVelocityThreshold) gravityMultiplier = settings.apexGravityMultiplier;
            else if (v.y < 0f) gravityMultiplier = settings.fallGravityMultiplier;
            else gravityMultiplier = 1f;

            v.y -= settings.Gravity * gravityMultiplier * deltaTime;
            v.y = Mathf.Max(v.y, -Mathf.Max(settings.maxFallSpeed, settings.diveSpeed));

            body.linearVelocity = v;
        }

        public void Jump(float velocity)
        {
            SetVerticalVelocity(velocity);
            IsGrounded = false;
        }

        public void SetVerticalVelocity(float velocity)
        {
            if (body == null) return;
            Vector2 v = body.linearVelocity;
            v.y = velocity;
            body.linearVelocity = v;
        }

        public void SetCrouched(bool crouched)
        {
            if (IsCrouched == crouched) return;
            IsCrouched = crouched;
            ApplyShape();
        }

        public bool CanStandUp()
        {
            if (settings == null) return true;

            float standingHeight = settings.bodySize.y;
            float crouchHeight = settings.RollHeight;
            float checkHeight = standingHeight - crouchHeight - 0.02f;
            if (checkHeight <= 0f) return true;

            Vector2 feet = body.position;
            Vector2 center = feet + new Vector2(0f, crouchHeight + 0.01f + checkHeight * 0.5f);
            Vector2 size = new Vector2(settings.bodySize.x * 0.95f, checkHeight);

            overlaps.Clear();
            Physics2D.OverlapBox(center, size, 0f, anyFilter, overlaps);
            foreach (var col in overlaps)
            {
                if (col == null || col.attachedRigidbody == body) continue;
                if (!col.isTrigger) return false;
                if (col.GetComponent<Obstacles.Hazard>() != null) return false;
            }
            return true;
        }

        public float EstimateTimeToGround(float maxTime)
        {
            if (settings == null || body == null) return float.PositiveInfinity;
            if (IsGrounded) return 0f;

            float vy = body.linearVelocity.y;
            if (vy > 0f) return float.PositiveInfinity;

            float speed = -vy;
            float accel = settings.Gravity * settings.fallGravityMultiplier;
            float maxDistance = speed * maxTime + 0.5f * accel * maxTime * maxTime + 0.05f;

            hits.Clear();
            bodyCollider.Cast(Vector2.down, solidFilter, hits, maxDistance);

            float nearest = float.PositiveInfinity;
            foreach (var hit in hits)
            {
                if (hit.collider == null || hit.collider.attachedRigidbody == body) continue;
                if (hit.normal.y < GroundNormalMin) continue;
                nearest = Mathf.Min(nearest, hit.distance);
            }
            if (float.IsPositiveInfinity(nearest)) return float.PositiveInfinity;

            // d = v t + ½ a t²  →  t = (-v + √(v² + 2ad)) / a
            return (-speed + Mathf.Sqrt(speed * speed + 2f * accel * nearest)) / accel;
        }

        public void Freeze()
        {
            frozen = true;
            if (body == null) return;
            body.linearVelocity = Vector2.zero;
            body.simulated = false;
        }

        public void ResetTo(Vector2 feetPosition)
        {
            CacheComponents();
            frozen = false;
            IsGrounded = false;
            IsBlockedAhead = false;
            IsCrouched = false;
            ApplyShape();

            body.simulated = true;
            body.linearVelocity = Vector2.zero;
            body.position = feetPosition;
            transform.position = feetPosition;
        }

        bool CheckGround()
        {
            hits.Clear();
            bodyCollider.Cast(Vector2.down, solidFilter, hits, settings.groundCheckDistance);
            foreach (var hit in hits)
            {
                if (hit.collider == null || hit.collider.attachedRigidbody == body) continue;
                if (hit.normal.y >= GroundNormalMin) return true;
            }
            return false;
        }

        bool CheckWall()
        {
            hits.Clear();
            bodyCollider.Cast(Vector2.right, solidFilter, hits, WallCheckDistance);
            foreach (var hit in hits)
            {
                if (hit.collider == null || hit.collider.attachedRigidbody == body) continue;
                if (hit.normal.x <= WallNormalMax) return true;
            }
            return false;
        }

        void ApplyShape()
        {
            if (settings == null || bodyCollider == null) return;

            float width = settings.bodySize.x;
            float height = IsCrouched ? settings.RollHeight : settings.bodySize.y;
            float radius = Mathf.Min(settings.edgeRadius, width * 0.25f, height * 0.25f);

            // Alt kenar (ayaklar) sabit kalır; gövde üstten küçülür.
            bodyCollider.edgeRadius = radius;
            bodyCollider.size = new Vector2(width - 2f * radius, height - 2f * radius);
            bodyCollider.offset = new Vector2(0f, height * 0.5f);

            if (hurtbox != null)
            {
                hurtbox.isTrigger = true;
                hurtbox.size = new Vector2(
                    Mathf.Max(0.05f, width - settings.hurtboxInset.x),
                    Mathf.Max(0.05f, height - settings.hurtboxInset.y));
                hurtbox.offset = new Vector2(0f, height * 0.5f);
            }

            if (body != null) Physics2D.SyncTransforms();
        }

#if UNITY_EDITOR
        void OnDrawGizmos()
        {
            if (settings == null || !Application.isPlaying) return;
            Gizmos.color = IsGrounded ? Color.green : Color.yellow;
            Vector2 feet = Position;
            Gizmos.DrawLine(feet + Vector2.left * 0.5f, feet + Vector2.right * 0.5f);
        }
#endif
    }
}
