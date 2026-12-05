using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>
    /// Overrides the body velocity with a decaying push. Runs after movers (execution order) so it wins;
    /// movers should still skip writing velocity while IsKnockedBack.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    [DefaultExecutionOrder(100)]
    public sealed class KnockbackReceiver : MonoBehaviour
    {
        /// <summary>Default knockback duration in seconds (GDD 5: 0.2 s).</summary>
        public const float DefaultDuration = 0.2f;

        [SerializeField] private Rigidbody2D _body;
        [Tooltip("Scales every incoming knockback (0 = immune).")]
        [SerializeField] private float _resistanceMultiplier = 1f;

        private Vector2 _direction;
        private float _force;
        private float _duration;
        private float _elapsed;

        public bool IsKnockedBack => _elapsed < _duration;

        /// <summary>Converts a push distance (units) to the initial speed for a linear ease-out over the duration.</summary>
        public static float DistanceToForce(float distance, float duration) => duration > 0f ? 2f * distance / duration : 0f;

        private void Reset() => _body = GetComponent<Rigidbody2D>();

        private void Awake()
        {
            if (_body == null) _body = GetComponent<Rigidbody2D>();
        }

        private void OnDisable() => Cancel();

        /// <summary>Starts a push with initial speed <paramref name="force"/> that eases out to zero over <paramref name="duration"/>.</summary>
        public void Apply(Vector2 dir, float force, float duration)
        {
            if (duration <= 0f || force <= 0f || dir.sqrMagnitude < 0.0001f) return;
            _direction = dir.normalized;
            _force = force * _resistanceMultiplier;
            _duration = duration;
            _elapsed = 0f;
        }

        public void Cancel()
        {
            _elapsed = _duration;
        }

        private void FixedUpdate()
        {
            if (!IsKnockedBack) return;
            float t = _elapsed / _duration;
            float speed = _force * (1f - t);
            _body.linearVelocity = _direction * speed;
            _elapsed += Time.fixedDeltaTime;
            if (!IsKnockedBack) _body.linearVelocity = Vector2.zero;
        }
    }
}
