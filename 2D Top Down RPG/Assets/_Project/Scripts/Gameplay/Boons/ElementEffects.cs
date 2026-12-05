using EmberWick.Roguelite.Core;
using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>
    /// Element on-hit logic of the boon layer: applies burn/poison/chill, chain lightning, steam bursts, area bursts and
    /// poison spreading. Owns fixed buffers, so it never allocates after construction.
    /// </summary>
    public sealed class ElementEffects
    {
        private const int BufferSize = 32;

        private readonly BoonConfig _config;
        private readonly PlayerBoonState _state;
        private readonly GameObject _source;
        private readonly Collider2D[] _overlaps = new Collider2D[BufferSize];
        private readonly IDamageable[] _targets = new IDamageable[BufferSize];
        private readonly bool[] _used = new bool[BufferSize];
        private ContactFilter2D _filter;

        public ElementEffects(BoonConfig config, PlayerBoonState state, GameObject source)
        {
            _config = config;
            _state = state;
            _source = source;
            _filter = new ContactFilter2D { useTriggers = true, useLayerMask = true, layerMask = GameLayers.Mask(GameLayers.EnemyHurtbox) };
        }

        /// <summary>Collects distinct living enemies within radius into the internal buffer. Returns the count.</summary>
        public int FindTargets(Vector2 center, float radius)
        {
            int count = Physics2D.OverlapCircle(center, radius, _filter, _overlaps);
            int n = 0;
            for (int i = 0; i < count; i++)
            {
                Collider2D col = _overlaps[i];
                _overlaps[i] = null;
                if (col == null || !col.TryGetComponent(out Hurtbox hb)) continue;
                IDamageable target = hb.Damageable;
                if (target == null || !target.CanReceiveDamage) continue;
                bool dup = false;
                for (int k = 0; k < n; k++) if (ReferenceEquals(_targets[k], target)) { dup = true; break; }
                if (dup) continue;
                _targets[n] = target;
                _used[n] = false;
                n++;
            }
            return n;
        }

        /// <summary>Position of the i-th target found by the last FindTargets call.</summary>
        public Vector2 TargetPosition(int index) => _targets[index].Transform.position;

        public bool AnyEnemyWithin(Vector2 center, float radius) => FindTargets(center, radius) > 0;

        /// <summary>Applies on-hit element effects of owned boons to a freshly hit target.</summary>
        public void OnHit(IDamageable target, DamageResult result, RunRandom rng)
        {
            if (target == null || target.Transform == null) return;
            target.Transform.TryGetComponent(out StatusEffectHost host);

            if (_state.TryGetEffect(BoonEffectKind.OnHitFire, out BoonEffect fire) && host != null && rng.Chance(fire.Chance))
            {
                if (_state.HasEffect(BoonEffectKind.DuoVaporize) && host.IsChilled)
                {
                    host.BreakFreeze();
                    Burst(target.Transform.position, _config.SteamRadius, _config.SteamDamage, DamageElement.Fire, _config.SteamVfx);
                }
                host.ApplyBurn(_source, _config.BurnDps, _config.BurnDuration);
            }
            if (_state.TryGetEffect(BoonEffectKind.OnHitPoison, out BoonEffect poison) && host != null)
                host.ApplyPoison(_source, Mathf.Max(1, poison.Count));
            if (_state.TryGetEffect(BoonEffectKind.OnHitIce, out BoonEffect ice) && host != null && rng.Chance(ice.Chance))
                host.ApplyChill(_source, 1);
            if (_state.TryGetEffect(BoonEffectKind.OnHitLightning, out BoonEffect lightning) && rng.Chance(lightning.Chance))
                Chain(target, result.FinalAmount);
            if (_state.TryGetEffect(BoonEffectKind.BonusVsElite, out BoonEffect bonus) && bonus.Value > 0f
                && target.Transform.TryGetComponent(out EnemyBrain brain) && brain.IsElite)
                DealDamage(target, result.FinalAmount * bonus.Value, DamageElement.None);
        }

        /// <summary>Chain lightning from a struck target to the nearest others.</summary>
        public void Chain(IDamageable first, float hitDamage)
        {
            bool plasma = _state.HasEffect(BoonEffectKind.DuoPlasma);
            float[] profile = plasma ? _config.PlasmaChainProfile : _config.ChainProfile;
            int maxTargets = _config.ChainTargets + (plasma ? 1 : 0);
            Vector2 origin = first.Transform.position;
            int n = FindTargets(origin, _config.ChainRange);
            for (int k = 0; k < maxTargets; k++)
            {
                int best = -1;
                float bestDist = float.MaxValue;
                for (int i = 0; i < n; i++)
                {
                    if (_used[i] || ReferenceEquals(_targets[i], first)) continue;
                    float d = ((Vector2)_targets[i].Transform.position - origin).sqrMagnitude;
                    if (d < bestDist) { bestDist = d; best = i; }
                }
                if (best < 0) break;
                _used[best] = true;
                IDamageable t = _targets[best];
                float amount = hitDamage * profile[Mathf.Min(k, profile.Length - 1)];
                bool hasHost = t.Transform.TryGetComponent(out StatusEffectHost host);
                if (hasHost && host.IsChilled)
                    amount *= 1f + _config.ChainWetBonus + (host.IsFrozen && _state.HasEffect(BoonEffectKind.DuoWinterStorm) ? 1f : 0f);
                DealDamage(t, amount, DamageElement.Lightning);
                SpawnVfx(_config.ChainVfx, t.Transform.position);
                if (!hasHost) continue;
                host.ApplyShock();
                if (plasma) host.ApplyBurn(_source, _config.BurnDps, _config.BurnDuration);
                if (_state.HasEffect(BoonEffectKind.DuoStaticDecay)) host.ApplyPoison(_source, _config.StaticDecayStacks);
                if (_state.HasEffect(BoonEffectKind.DuoWinterStorm)) host.ApplyChill(_source, 1);
            }
        }

        /// <summary>Instant area damage around a point (steam, meteors, dash trail).</summary>
        public void Burst(Vector2 center, float radius, float damage, DamageElement element, PooledVfx vfx)
        {
            SpawnVfx(vfx, center);
            int n = FindTargets(center, radius);
            for (int i = 0; i < n; i++) DealDamage(_targets[i], damage, element);
        }

        /// <summary>Called when an enemy died: Plague Flame / Frost Rot spread poison stacks to neighbours.</summary>
        public void OnEnemyDied(GameObject enemy, Vector3 position)
        {
            if (enemy == null || !enemy.TryGetComponent(out StatusEffectHost host)) return;
            int stacks = host.PoisonStacks;
            if (stacks <= 0) return;
            bool plague = _state.HasEffect(BoonEffectKind.DuoPlagueFlame) && host.IsBurning;
            bool frost = _state.HasEffect(BoonEffectKind.DuoFrostRot) && host.IsFrozen;
            if (!plague && !frost) return;
            int give = frost ? Mathf.Min(stacks, _config.FrostRotSpreadStacks) : stacks;
            int n = FindTargets(position, _config.SpreadRadius);
            for (int i = 0; i < n; i++)
            {
                if (!_targets[i].Transform.TryGetComponent(out StatusEffectHost other) || other == host) continue;
                other.ApplyPoison(_source, give);
            }
        }

        private void DealDamage(IDamageable target, float amount, DamageElement element)
        {
            if (target == null || !target.CanReceiveDamage) return;
            DamageInfo info = new DamageInfo
            {
                Amount = Mathf.Max(1f, Mathf.Round(amount * (element == DamageElement.None ? 1f : StatusRules.ElementDamageMultiplier))),
                Element = element,
                Flags = DamageFlags.DamageOverTime,
                SourceTeam = Team.Player,
                Source = _source,
                HitPoint = target.Transform.position,
                Direction = Vector2.zero
            };
            target.ApplyDamage(in info);
        }

        private static void SpawnVfx(PooledVfx prefab, Vector3 position)
        {
            if (prefab != null && Services.TryGet(out IPoolService pool)) pool.Spawn(prefab, position, Quaternion.identity);
        }
    }
}
