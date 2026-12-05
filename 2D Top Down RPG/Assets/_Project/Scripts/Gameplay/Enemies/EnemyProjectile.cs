using EmberWick.Roguelite.Core;
using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>
    /// Pooled enemy projectile: kinematic Rigidbody2D + trigger collider on the Projectile layer. Hurts the player hurtbox
    /// (passes through during dash i-frames), vanishes on walls or when its lifetime ends.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class EnemyProjectile : MonoBehaviour, IPoolable
    {
        [SerializeField] private Rigidbody2D _body;
        [SerializeField] private PooledVfx _impactVfx;

        private DamageInfo _info;
        private float _lifeLeft;
        private bool _active;

        private void Awake()
        {
            if (_body == null) _body = GetComponent<Rigidbody2D>();
            _body.bodyType = RigidbodyType2D.Kinematic;
            _body.gravityScale = 0f;
            gameObject.layer = GameLayers.Projectile;
        }

        public void Fire(in DamageInfo info, Vector2 direction, float speed, float lifetime)
        {
            _info = info;
            _info.Direction = direction;
            _lifeLeft = lifetime;
            _active = true;
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0f, 0f, angle);
            _body.linearVelocity = direction * speed;
        }

        public void OnSpawned() { }

        public void OnDespawned()
        {
            _active = false;
            _body.linearVelocity = Vector2.zero;
        }

        private void Update()
        {
            if (!_active) return;
            _lifeLeft -= Time.deltaTime;
            if (_lifeLeft <= 0f) Release();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!_active) return;
            int layer = other.gameObject.layer;
            if (layer == GameLayers.PlayerHurtbox)
            {
                if (!other.TryGetComponent(out Hurtbox hurtbox)) return;
                DamageInfo info = _info;
                info.HitPoint = transform.position;
                if (hurtbox.ReceiveHit(in info).Applied) Impact();
            }
            else if (layer == GameLayers.Walls)
            {
                Impact();
            }
        }

        private void Impact()
        {
            if (_impactVfx != null && Services.TryGet(out IPoolService pool)) pool.Spawn(_impactVfx, transform.position, Quaternion.identity);
            Release();
        }

        private void Release()
        {
            _active = false;
            if (Services.TryGet(out IPoolService pool)) pool.Despawn(this);
            else gameObject.SetActive(false);
        }
    }
}
