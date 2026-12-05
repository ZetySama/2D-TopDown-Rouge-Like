using EmberWick.Roguelite.Core;
using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>Pooled summoned helper: floats beside the owner and shoots PlayerProjectiles at the nearest enemy. Immortal, timed.</summary>
    public sealed class SpiritOrb : MonoBehaviour, IPoolable
    {
        private const int Buffer = 16;
        private const float FollowOffset = 1.2f;
        private const float FullTurn = Mathf.PI * 2f;

        private readonly Collider2D[] _overlaps = new Collider2D[Buffer];
        private ContactFilter2D _filter;
        private Transform _owner;
        private AbilityDefinition _def;
        private float _life, _shotTimer, _angle, _angleOffset;
        private bool _active;

        private void Awake()
        {
            _filter = new ContactFilter2D { useTriggers = true, useLayerMask = true, layerMask = GameLayers.Mask(GameLayers.EnemyHurtbox) };
        }

        public void Begin(Transform owner, AbilityDefinition def, float angleOffset)
        {
            _owner = owner;
            _def = def;
            _life = def.Duration;
            _shotTimer = def.SummonInterval;
            _angleOffset = angleOffset;
            _active = true;
        }

        public void OnSpawned() { }
        public void OnDespawned() { _active = false; _owner = null; }

        private void Update()
        {
            if (!_active || _owner == null) return;
            float dt = Time.deltaTime;
            _life -= dt;
            _angle += dt * _def.SummonSpeed * 0.2f;
            Vector2 goal = (Vector2)_owner.position + new Vector2(Mathf.Cos(_angle * FullTurn + _angleOffset), Mathf.Sin(_angle * FullTurn + _angleOffset)) * FollowOffset;
            transform.position = Vector2.MoveTowards(transform.position, goal, _def.SummonSpeed * dt);
            _shotTimer -= dt;
            if (_shotTimer <= 0f) { _shotTimer = _def.SummonInterval; Shoot(); }
            if (_life <= 0f) Expire();
        }

        private void Shoot()
        {
            if (_def.ProjectilePrefab == null || !Services.TryGet(out IPoolService pool)) return;
            int count = Physics2D.OverlapCircle(transform.position, _def.SummonRange, _filter, _overlaps);
            float best = float.MaxValue;
            Vector2 target = default;
            bool found = false;
            for (int i = 0; i < count; i++)
            {
                Collider2D col = _overlaps[i];
                _overlaps[i] = null;
                if (col == null || !col.TryGetComponent(out Hurtbox hb) || hb.Damageable == null || !hb.Damageable.CanReceiveDamage) continue;
                float d = ((Vector2)col.transform.position - (Vector2)transform.position).sqrMagnitude;
                if (d < best) { best = d; target = col.transform.position; found = true; }
            }
            if (!found) return;
            Vector2 dir = (target - (Vector2)transform.position).normalized;
            DamageInfo info = new DamageInfo
            {
                Amount = _def.Damage, Flags = DamageFlags.Projectile, SourceTeam = Team.Player, Source = _owner.gameObject,
                Direction = dir, HitstopScale = 1f
            };
            PlayerProjectile p = pool.Spawn(_def.ProjectilePrefab, transform.position, Quaternion.identity);
            p.Fire(in info, dir, _def.ProjectileSpeed, _def.SummonRange / Mathf.Max(0.01f, _def.ProjectileSpeed), 1, 0, false, null);
        }

        private void Expire()
        {
            _active = false;
            if (Services.TryGet(out IPoolService pool)) pool.Despawn(this);
            else gameObject.SetActive(false);
        }
    }
}
