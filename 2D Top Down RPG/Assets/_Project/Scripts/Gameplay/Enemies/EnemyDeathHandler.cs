using EmberWick.Roguelite.Core;
using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>
    /// Reacts to this enemy's EntityDiedEvent: white flash, death VFX, loot request, collider shut-off, then pooled despawn
    /// after a delay long enough for the death animation and the boom_shroom death explosion.
    /// </summary>
    public sealed class EnemyDeathHandler : MonoBehaviour, IPoolable
    {
        [SerializeField] private EnemyBrain _brain;
        [SerializeField] private SpriteFlash _flash;
        [SerializeField] private PooledVfx _deathVfx;
        [Tooltip("Colliders switched off on death (body + hurtboxes) and back on at spawn.")]
        [SerializeField] private Collider2D[] _collidersToDisable;
        [SerializeField] private float _flashDuration = 0.12f;
        [SerializeField] private float _despawnDelay = 0.8f;
        [Tooltip("Extra seconds after DeathExplosionDelay before despawning.")]
        [SerializeField] private float _explosionMargin = 0.2f;

        private void Awake()
        {
            if (_brain == null) _brain = GetComponent<EnemyBrain>();
            if (_flash == null) _flash = GetComponentInChildren<SpriteFlash>(true);
        }

        private void OnEnable() => EventBus<EntityDiedEvent>.Subscribe(OnEntityDied);

        private void OnDisable() => EventBus<EntityDiedEvent>.Unsubscribe(OnEntityDied);

        public void OnSpawned() => SetColliders(true);

        public void OnDespawned() => SetColliders(true);

        private void OnEntityDied(EntityDiedEvent evt)
        {
            if (evt.Entity != gameObject) return;
            EnemyDefinition def = _brain.Definition;

            if (_flash != null) _flash.Flash(Color.white, _flashDuration);
            SetColliders(false);

            if (_deathVfx != null && Services.TryGet(out IPoolService vfxPool))
                vfxPool.Spawn(_deathVfx, evt.Position, Quaternion.identity);

            float delay = _despawnDelay;
            if (def != null)
            {
                RaiseLoot(def, evt.Position);
                delay = Mathf.Max(delay, def.DeathExplosionDelay + _explosionMargin);
            }

            if (Services.TryGet(out IPoolService pool)) pool.Despawn(_brain, delay);
            else gameObject.SetActive(false);
        }

        private void RaiseLoot(EnemyDefinition def, Vector3 position)
        {
            RunRandom rng = EnemyRandom.Get();
            EventBus<LootDropRequestedEvent>.Raise(new LootDropRequestedEvent
            {
                Position = position,
                Gold = rng.Range(def.GoldDropMin, def.GoldDropMax + 1),
                Ember = rng.Range(def.EmberDropMin, def.EmberDropMax + 1),
                EnemyId = def.Id,
                Elite = _brain.IsElite
            });
        }

        private void SetColliders(bool enabled)
        {
            if (_collidersToDisable == null) return;
            for (int i = 0; i < _collidersToDisable.Length; i++)
                if (_collidersToDisable[i] != null) _collidersToDisable[i].enabled = enabled;
        }
    }
}
