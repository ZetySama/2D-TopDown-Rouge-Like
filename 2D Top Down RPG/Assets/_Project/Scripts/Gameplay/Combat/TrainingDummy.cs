using DG.Tweening;
using EmberWick.Roguelite.Core;
using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>Plain countdown used by <see cref="TrainingDummy"/> to schedule its respawn.</summary>
    public sealed class RespawnTimer
    {
        private float _remaining;

        public bool IsRunning { get; private set; }

        public void Begin(float delay)
        {
            _remaining = Mathf.Max(0f, delay);
            IsRunning = true;
        }

        public void Cancel()
        {
            IsRunning = false;
            _remaining = 0f;
        }

        /// <summary>Advances the countdown; returns true exactly once, on the tick it reaches zero.</summary>
        public bool Tick(float dt)
        {
            if (!IsRunning) return false;
            _remaining -= dt;
            if (_remaining > 0f) return false;
            IsRunning = false;
            _remaining = 0f;
            return true;
        }
    }

    /// <summary>
    /// Target dummy: wobbles when hit, is pushed by knockback and springs back to its start position,
    /// and respawns with full health a moment after dying.
    /// </summary>
    [RequireComponent(typeof(Health))]
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class TrainingDummy : MonoBehaviour
    {
        [SerializeField] private Health _health;
        [SerializeField] private Rigidbody2D _body;
        [SerializeField] private KnockbackReceiver _knockback;
        [SerializeField] private Transform _visual;
        [SerializeField] private Collider2D _bodyCollider;
        [SerializeField] private float _respawnDelay = 1.5f;
        [Header("Hit wobble")]
        [SerializeField] private float _wobbleAngle = 14f;
        [SerializeField] private float _wobbleDuration = 0.25f;
        [SerializeField] private int _wobbleVibrato = 8;
        [SerializeField] private float _wobbleElasticity = 0.6f;
        [Header("Return spring (acceleration units: 1/s^2)")]
        [SerializeField] private float _springStiffness = 30f;
        [Tooltip("Rigidbody2D linear damping applied while alive.")]
        [SerializeField] private float _springDamping = 12f;

        private readonly RespawnTimer _respawn = new RespawnTimer();
        private Vector2 _home;
        private bool _subscribed;

        private void Awake()
        {
            if (_health == null) _health = GetComponent<Health>();
            if (_body == null) _body = GetComponent<Rigidbody2D>();
            if (_knockback == null) _knockback = GetComponent<KnockbackReceiver>();
            if (_bodyCollider == null) _bodyCollider = GetComponent<Collider2D>();
            _body.gravityScale = 0f;
            _body.freezeRotation = true;
            _body.linearDamping = _springDamping;
            _home = _body.position;
        }

        private void OnEnable()
        {
            if (_subscribed) return;
            _subscribed = true;
            _health.Damaged += OnDamaged;
            _health.Died += OnDied;
        }

        private void OnDisable()
        {
            if (!_subscribed) return;
            _subscribed = false;
            _health.Damaged -= OnDamaged;
            _health.Died -= OnDied;
        }

        private void Update()
        {
            if (_respawn.Tick(Time.deltaTime)) Respawn();
        }

        private void FixedUpdate()
        {
            if (_health.IsDead || (_knockback != null && _knockback.IsKnockedBack)) return;
            Vector2 toHome = _home - _body.position;
            _body.AddForce(toHome * (_springStiffness * _body.mass), ForceMode2D.Force);
        }

        private void OnDamaged(DamageInfo info, DamageResult result)
        {
            if (_visual == null) return;
            float side = info.Direction.x >= 0f ? -1f : 1f;
            _visual.DOComplete();
            _visual.DOPunchRotation(new Vector3(0f, 0f, side * _wobbleAngle), _wobbleDuration, _wobbleVibrato, _wobbleElasticity)
                .SetLink(gameObject);
        }

        private void OnDied()
        {
            _respawn.Begin(_respawnDelay);
            _body.linearVelocity = Vector2.zero;
            if (_knockback != null) _knockback.Cancel();
            if (_bodyCollider != null) _bodyCollider.enabled = false;
            if (_visual != null) _visual.gameObject.SetActive(false);
        }

        private void Respawn()
        {
            _health.ResetHealth();
            _body.position = _home;
            _body.linearVelocity = Vector2.zero;
            if (_bodyCollider != null) _bodyCollider.enabled = true;
            if (_visual != null)
            {
                _visual.DOKill();
                _visual.localRotation = Quaternion.identity;
                _visual.gameObject.SetActive(true);
            }
        }
    }
}
