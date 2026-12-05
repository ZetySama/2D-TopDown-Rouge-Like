using EmberWick.Roguelite.Core;
using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>Trigger collider on a hurtbox layer that forwards hits to its owner IDamageable and applies knockback.</summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class Hurtbox : MonoBehaviour
    {
        [Tooltip("Component implementing IDamageable (e.g. Health). Falls back to the parent chain.")]
        [SerializeField] private MonoBehaviour _owner;
        [SerializeField] private KnockbackReceiver _knockback;
        [SerializeField] private float _knockbackDuration = KnockbackReceiver.DefaultDuration;

        private IDamageable _damageable;

        public IDamageable Damageable => _damageable;
        public Team Team => _damageable != null ? _damageable.Team : Team.Neutral;

        private void Reset()
        {
            var col = GetComponent<Collider2D>();
            col.isTrigger = true;
            _owner = GetComponentInParent<Health>();
            _knockback = GetComponentInParent<KnockbackReceiver>();
        }

        private void Awake()
        {
            _damageable = _owner as IDamageable;
            if (_damageable == null) _damageable = GetComponentInParent<IDamageable>();
            if (_knockback == null) _knockback = GetComponentInParent<KnockbackReceiver>();
        }

        /// <summary>Applies the hit to the owner and pushes it when the hit was applied.</summary>
        public DamageResult ReceiveHit(in DamageInfo info)
        {
            if (_damageable == null || !_damageable.CanReceiveDamage) return DamageResult.Ignored;
            DamageResult result = _damageable.ApplyDamage(in info);
            if (result.Applied && !result.Killed && _knockback != null && info.Knockback > 0f)
                _knockback.Apply(info.Direction, info.Knockback, _knockbackDuration);
            return result;
        }
    }
}
