using EmberWick.Roguelite.Core;
using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>
    /// Pooled player projectile (arrow, orb, spirit bolt): kinematic Rigidbody2D + trigger collider on the Projectile layer.
    /// Hits enemy hurtboxes up to <c>maxHits</c> times (pierce), bounces off walls/enemies, vanishes when its lifetime ends.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class PlayerProjectile : MonoBehaviour, IPoolable
    {
        private const int RegistrySize = 8;
        private const float WallProbeBack = 0.4f;
        private const float WallProbeLength = 0.8f;
        private const float MinSqr = 0.0001f;

        [SerializeField] private Rigidbody2D _body;
        [SerializeField] private SpriteRenderer _renderer;
        [SerializeField] private PooledVfx _impactVfx;
        [SerializeField] private PooledVfx _wallVfx;
        [SerializeField] private Color _chargedTint = new Color(1f, 0.95f, 0.5f, 1f);
        [SerializeField] private float _chargedScale = 1.4f;

        private readonly IDamageable[] _registry = new IDamageable[RegistrySize];
        private int _registryCount;
        private DamageInfo _info;
        private IProjectileHitListener _listener;
        private Vector2 _dir;
        private float _speed;
        private float _lifeLeft;
        private int _hitsLeft;
        private int _bouncesLeft;
        private bool _active;
        private Color _baseColor = Color.white;
        private Vector3 _baseScale = Vector3.one;

        public bool IsActive => _active;
        public Vector2 Direction => _dir;

        private void Awake()
        {
            if (_body == null) _body = GetComponent<Rigidbody2D>();
            if (_renderer == null) _renderer = GetComponentInChildren<SpriteRenderer>();
            _body.bodyType = RigidbodyType2D.Kinematic;
            _body.gravityScale = 0f;
            gameObject.layer = GameLayers.Projectile;
            if (_renderer != null) _baseColor = _renderer.color;
            _baseScale = transform.localScale;
        }

        /// <summary>Launches the projectile. <paramref name="maxHits"/> is the number of targets it passes through (1 = no pierce).</summary>
        public void Fire(in DamageInfo info, Vector2 direction, float speed, float lifetime, int maxHits, int bounces, bool charged, IProjectileHitListener listener)
        {
            _info = info;
            _listener = listener;
            _speed = speed;
            _lifeLeft = lifetime;
            _hitsLeft = Mathf.Max(1, maxHits);
            _bouncesLeft = Mathf.Max(0, bounces);
            _registryCount = 0;
            _active = true;
            if (_renderer != null)
            {
                _renderer.color = charged ? _chargedTint : _baseColor;
            }
            transform.localScale = charged ? _baseScale * _chargedScale : _baseScale;
            SetDirection(direction);
        }

        public void OnSpawned() { }

        public void OnDespawned()
        {
            _active = false;
            _listener = null;
            _body.linearVelocity = Vector2.zero;
        }

        private void SetDirection(Vector2 direction)
        {
            _dir = direction.sqrMagnitude > MinSqr ? direction.normalized : Vector2.right;
            _info.Direction = _dir;
            transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(_dir.y, _dir.x) * Mathf.Rad2Deg);
            _body.linearVelocity = _dir * _speed;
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
            if (layer == GameLayers.EnemyHurtbox) HitEnemy(other);
            else if (layer == GameLayers.Walls) HitWall();
        }

        private void HitEnemy(Collider2D other)
        {
            if (!other.TryGetComponent(out Hurtbox hurtbox)) return;
            IDamageable target = hurtbox.Damageable;
            if (target == null || !target.CanReceiveDamage || IsRegistered(target)) return;

            DamageInfo info = _info;
            info.HitPoint = transform.position;
            Vector2 toTarget = (Vector2)target.Transform.position - (Vector2)transform.position;
            if (toTarget.sqrMagnitude > MinSqr) info.Direction = toTarget.normalized;
            DamageResult result = hurtbox.ReceiveHit(in info);
            if (!result.Applied) return;

            if (_registryCount < RegistrySize) _registry[_registryCount++] = target;
            _listener?.OnProjectileHit(target, result);
            SpawnVfx(_impactVfx, transform.position);

            if (_bouncesLeft > 0)
            {
                _bouncesLeft--;
                Vector2 normal = -toTarget.normalized;
                if (toTarget.sqrMagnitude <= MinSqr) normal = -_dir;
                _registryCount = 0;
                if (_registryCount < RegistrySize) _registry[_registryCount++] = target;
                SetDirection(Vector2.Reflect(_dir, normal));
                return;
            }
            _hitsLeft--;
            if (_hitsLeft <= 0) Release();
        }

        private void HitWall()
        {
            SpawnVfx(_wallVfx != null ? _wallVfx : _impactVfx, transform.position);
            if (_bouncesLeft <= 0) { Release(); return; }
            _bouncesLeft--;
            Vector2 origin = (Vector2)transform.position - _dir * WallProbeBack;
            RaycastHit2D hit = Physics2D.Raycast(origin, _dir, WallProbeLength, GameLayers.Mask(GameLayers.Walls));
            Vector2 normal = hit.collider != null ? hit.normal : -_dir;
            _registryCount = 0;
            SetDirection(Vector2.Reflect(_dir, normal));
            _body.position += _dir * WallProbeBack;
        }

        private bool IsRegistered(IDamageable target)
        {
            for (int i = 0; i < _registryCount; i++)
                if (ReferenceEquals(_registry[i], target)) return true;
            return false;
        }

        private static void SpawnVfx(PooledVfx prefab, Vector3 position)
        {
            if (prefab != null && Services.TryGet(out IPoolService pool)) pool.Spawn(prefab, position, Quaternion.identity);
        }

        private void Release()
        {
            _active = false;
            if (Services.TryGet(out IPoolService pool)) pool.Despawn(this);
            else gameObject.SetActive(false);
        }
    }
}
