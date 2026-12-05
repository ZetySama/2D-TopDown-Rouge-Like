using EmberWick.Roguelite.Core;
using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>
    /// Player-side bridge of the boon system. Owns the player StatBlock and PlayerBoonState, pushes final stats into
    /// PlayerController / Health / WeaponController and runs the special boon effects (streaks, dash trail, meteors...).
    /// </summary>
    public sealed class PlayerBoonBridge : MonoBehaviour
    {
        private const int TempBuffSlots = 8;
        private const int TrailZones = 16;
        private const int TempSourceBase = 100000;
        private const float ElementStatShare = 0.5f;
        private const float BaseCritChance = 0.05f;
        private const float BaseCritMultiplier = 1.75f;
        private const int LoneWolfSlot = 0;
        private const int StreakSlot = 1;
        private const int DashSlot = 2;
        private const int AbilitySlot = 3;

        private struct TempBuff { public StatModifier Mod; public float EndTime; public bool Active; }
        private struct TrailZone { public Vector2 Position; public float EndTime; public float Dps; }

        [SerializeField] private PlayerConfig _playerConfig;
        [SerializeField] private BoonConfig _config;
        [SerializeField] private Health _health;
        [SerializeField] private PlayerController _player;
        [SerializeField] private WeaponController _weapon;
        [SerializeField] private AbilityController _ability;

        private readonly TempBuff[] _buffs = new TempBuff[TempBuffSlots];
        private readonly TrailZone[] _zones = new TrailZone[TrailZones];
        private readonly HitStreakTracker _streak = new HitStreakTracker();
        private StatBlock _stats;
        private PlayerBoonState _state;
        private ElementEffects _elements;
        private RunRandom _rng;
        private float _lonerTimer, _trailTimer, _meteorTimer;
        private int _attackCounter;
        private bool _lethalUsed;
        private float _lastMaxHealth;

        /// <summary>Meta altar revive (set by RunSessionController); consulted after the boon-based lethal guard.</summary>
        public System.Func<bool> ExtraLifeHandler;
        public StatBlock Stats => _stats;
        public PlayerBoonState State => _state;

        private void Awake()
        {
            if (_health == null) _health = GetComponent<Health>();
            if (_player == null) _player = GetComponent<PlayerController>();
            if (_weapon == null) _weapon = GetComponentInChildren<WeaponController>();
            if (_ability == null) _ability = GetComponentInChildren<AbilityController>();
            _stats = new StatBlock();
            _stats.SetBase(StatType.MaxHealth, _playerConfig != null ? _playerConfig.MaxHealth : _health.Max);
            _stats.SetBase(StatType.MoveSpeed, _playerConfig != null ? _playerConfig.MoveSpeed : 1f);
            _stats.SetBase(StatType.Damage, 1f);
            _stats.SetBase(StatType.AttackSpeed, 1f);
            _stats.SetBase(StatType.CritChance, BaseCritChance);
            _stats.SetBase(StatType.CritMultiplier, BaseCritMultiplier);
            _stats.SetBase(StatType.DashCharges, _playerConfig != null ? _playerConfig.DashCharges : 1);
            _stats.SetBase(StatType.DashCooldown, 1f);
            _stats.SetBase(StatType.KnockbackPower, 1f);
            _stats.SetBase(StatType.GoldGain, 1f);
            _stats.SetBase(StatType.HealingReceived, 1f);
            _stats.SetBase(StatType.AbilityCooldown, 1f);
            _lastMaxHealth = _stats.Get(StatType.MaxHealth);
            _state = new PlayerBoonState(_stats, _config.Offer);
            _elements = new ElementEffects(_config, _state, gameObject);
        }

        private void OnEnable()
        {
            _stats.OnStatChanged += OnStatChanged;
            _health.PreventLethal = TryPreventLethal;
            if (_weapon != null) { _weapon.Hit += OnWeaponHit; _weapon.Equipped += OnEquipped; }
            EventBus<PlayerDashedEvent>.Subscribe(OnDashed);
            EventBus<RoomClearedEvent>.Subscribe(OnRoomCleared);
            EventBus<AttackPerformedEvent>.Subscribe(OnAttackPerformed);
            EventBus<EntityDiedEvent>.Subscribe(OnEntityDied);
            RefreshStats();
        }

        private void OnDisable()
        {
            _stats.OnStatChanged -= OnStatChanged;
            if (_health != null && _health.PreventLethal == (System.Func<bool>)TryPreventLethal) _health.PreventLethal = null;
            if (_weapon != null) { _weapon.Hit -= OnWeaponHit; _weapon.Equipped -= OnEquipped; }
            EventBus<PlayerDashedEvent>.Unsubscribe(OnDashed);
            EventBus<RoomClearedEvent>.Unsubscribe(OnRoomCleared);
            EventBus<AttackPerformedEvent>.Unsubscribe(OnAttackPerformed);
            EventBus<EntityDiedEvent>.Unsubscribe(OnEntityDied);
            StatusRules.Reset();
        }

        /// <summary>Adds or upgrades a boon. Returns the new level.</summary>
        public int Acquire(BoonDefinition def, Rarity rarity)
        {
            float maxBefore = _stats.Get(StatType.MaxHealth);
            int level = _state.Acquire(def, rarity);
            ApplyDuoRules();
            RefreshStats();
            float gained = _stats.Get(StatType.MaxHealth) - maxBefore;
            if (gained > 0f) _health.Heal(gained);
            return level;
        }

        /// <summary>Clears all boons and temporary buffs (new run).</summary>
        public void ResetRun()
        {
            _state.Clear();
            for (int i = 0; i < _buffs.Length; i++) if (_buffs[i].Active) { _stats.RemoveModifier(_buffs[i].Mod); _buffs[i].Active = false; }
            for (int i = 0; i < _zones.Length; i++) _zones[i].EndTime = 0f;
            _lethalUsed = false;
            _attackCounter = 0;
            StatusRules.Reset();
            RefreshStats();
        }

        /// <summary>Adds a temporary stat modifier in a slot (replaces the previous one of that slot).</summary>
        public void AddTempBuff(int slot, StatType stat, ModifierKind kind, float value, float duration)
        {
            slot = Mathf.Clamp(slot, 0, TempBuffSlots - 1);
            if (_buffs[slot].Active) _stats.RemoveModifier(_buffs[slot].Mod);
            var mod = new StatModifier(stat, kind, value, 1, TempSourceBase + slot);
            _buffs[slot] = new TempBuff { Mod = mod, EndTime = Time.time + duration, Active = true };
            _stats.AddModifier(mod);
        }

        /// <summary>Slot reserved for the active ability (e.g. cloak speed).</summary>
        public void AddAbilityBuff(StatType stat, ModifierKind kind, float value, float duration) =>
            AddTempBuff(AbilitySlot, stat, kind, value, duration);

        /// <summary>Re-reads all stats and pushes them to the player components.</summary>
        public void RefreshStats()
        {
            if (_stats == null) return;
            float damage = _stats.Get(StatType.Damage);
            if (_state.TryGetEffect(BoonEffectKind.FlatDamage, out BoonEffect flat) && _weapon != null && _weapon.Weapon != null && _weapon.Weapon.BaseDamage > 0f)
                damage += flat.Value / _weapon.Weapon.BaseDamage;
            if (_weapon != null)
                _weapon.SetStats(damage, _stats.Get(StatType.AttackSpeed), _stats.Get(StatType.CritChance), _stats.Get(StatType.CritMultiplier));
            if (_player != null)
            {
                _player.SetMoveSpeed(_stats.Get(StatType.MoveSpeed));
                _player.SetMaxDashCharges(Mathf.RoundToInt(_stats.Get(StatType.DashCharges)));
                _player.SetDashCooldownMultiplier(CooldownScale(_stats.Get(StatType.DashCooldown)));
            }
            if (_ability != null) _ability.CooldownMultiplier = CooldownScale(_stats.Get(StatType.AbilityCooldown));
            float maxHealth = _stats.Get(StatType.MaxHealth);
            if (!Mathf.Approximately(maxHealth, _lastMaxHealth)) { _lastMaxHealth = maxHealth; _health.SetMaxHealth(maxHealth); }
            StatusRules.ElementDamageMultiplier = 1f + (_stats.Get(StatType.Damage) - 1f) * ElementStatShare;
        }

        private float CooldownScale(float value) => Mathf.Max(1f - _config.MaxCooldownReduction, value);

        private void ApplyDuoRules()
        {
            StatusRules.PoisonBurningMultiplier = _state.HasEffect(BoonEffectKind.DuoPlagueFlame) ? _config.PlagueFlameMultiplier : 1f;
            StatusRules.FreezeExtraSeconds = _state.HasEffect(BoonEffectKind.DuoFrostRot) ? _config.FrostRotFreezeExtra : 0f;
        }

        private void OnStatChanged(StatType stat, float oldValue, float newValue) => RefreshStats();
        private void OnEquipped(WeaponDefinition weapon) => RefreshStats();

        private RunRandom Rng
        {
            get
            {
                if (_rng == null && Services.TryGet(out RunRandomStreams streams)) _rng = streams.Combat;
                return _rng;
            }
        }

        private bool TryPreventLethal()
        {
            if (_lethalUsed || !_state.TryGetEffect(BoonEffectKind.SurviveLethal, out BoonEffect e)) return ExtraLifeHandler != null && ExtraLifeHandler();
            _lethalUsed = true;
            _health.SetInvulnerable(e.Duration > 0f ? e.Duration : _config.LethalGuardInvulnerability);
            return true;
        }

        private void OnWeaponHit(IDamageable target, DamageResult result)
        {
            RunRandom rng = Rng;
            if (rng != null) _elements.OnHit(target, result, rng);
            if (_state.TryGetEffect(BoonEffectKind.AttackSpeedStreak, out BoonEffect streak)
                && _streak.Register(Time.time, Mathf.Max(1, streak.Count), streak.Chance))
                AddTempBuff(StreakSlot, StatType.AttackSpeed, ModifierKind.PercentAdd, streak.Value, streak.Duration);
        }

        private void OnAttackPerformed(AttackPerformedEvent evt)
        {
            if (evt.Attacker != gameObject || !_state.TryGetEffect(BoonEffectKind.GuaranteedCritEvery, out BoonEffect e)) return;
            _attackCounter++;
            int every = Mathf.Max(2, e.Count);
            if (_attackCounter % every == every - 1 && _weapon != null) _weapon.QueueNextAttackBonus(1f, true);
        }

        private void OnDashed(PlayerDashedEvent evt)
        {
            if (evt.Player != gameObject) return;
            if (_state.TryGetEffect(BoonEffectKind.DashSpeedBuff, out BoonEffect speed))
                AddTempBuff(DashSlot, StatType.MoveSpeed, ModifierKind.PercentAdd, speed.Value, speed.Duration);
            if (_state.TryGetEffect(BoonEffectKind.DashInvulnerability, out BoonEffect iframes) && _playerConfig != null)
                _health.SetInvulnerable(_playerConfig.DashInvulnerability + iframes.Value);
            if (_state.TryGetEffect(BoonEffectKind.DashTrailFire, out BoonEffect trail) && _playerConfig != null)
                LayTrail(evt.From, evt.Direction, _playerConfig.DashDistance, trail);
        }

        private void LayTrail(Vector2 from, Vector2 dir, float distance, BoonEffect trail)
        {
            int points = Mathf.Max(1, _config.TrailPoints);
            for (int p = 0; p < points; p++)
            {
                Vector2 pos = from + dir * (distance * (p + 1) / points);
                int slot = 0;
                for (int i = 0; i < _zones.Length; i++)
                {
                    if (_zones[i].EndTime <= Time.time) { slot = i; break; }
                    if (_zones[i].EndTime < _zones[slot].EndTime) slot = i;
                }
                _zones[slot] = new TrailZone { Position = pos, EndTime = Time.time + trail.Duration, Dps = trail.Value };
                if (_config.TrailVfx != null && Services.TryGet(out IPoolService pool)) pool.Spawn(_config.TrailVfx, pos, Quaternion.identity);
            }
        }

        private void OnRoomCleared(RoomClearedEvent evt)
        {
            if (!_state.TryGetEffect(BoonEffectKind.RoomClearHeal, out BoonEffect e)) return;
            _health.Heal(_health.Max * e.Value * _stats.Get(StatType.HealingReceived));
        }

        private void OnEntityDied(EntityDiedEvent evt)
        {
            if (evt.Team == Team.Enemy) _elements.OnEnemyDied(evt.Entity, evt.Position);
        }

        private void Update()
        {
            float now = Time.time;
            for (int i = 0; i < _buffs.Length; i++)
            {
                if (!_buffs[i].Active || now < _buffs[i].EndTime) continue;
                _stats.RemoveModifier(_buffs[i].Mod);
                _buffs[i].Active = false;
            }
            if (_state.Count == 0) return;
            TickLoneWolf(now);
            TickTrail(now);
            TickMeteors(now);
        }

        private void TickLoneWolf(float now)
        {
            if (now < _lonerTimer) return;
            _lonerTimer = now + _config.LonerCheckInterval;
            if (!_state.TryGetEffect(BoonEffectKind.LoneWolf, out BoonEffect e))
            {
                if (_buffs[LoneWolfSlot].Active) { _stats.RemoveModifier(_buffs[LoneWolfSlot].Mod); _buffs[LoneWolfSlot].Active = false; }
                return;
            }
            bool alone = !_elements.AnyEnemyWithin(transform.position, e.Duration);
            if (alone == _buffs[LoneWolfSlot].Active) return;
            if (alone) AddTempBuff(LoneWolfSlot, StatType.Damage, ModifierKind.PercentAdd, e.Value, float.MaxValue / 2f);
            else { _stats.RemoveModifier(_buffs[LoneWolfSlot].Mod); _buffs[LoneWolfSlot].Active = false; }
        }

        private void TickTrail(float now)
        {
            if (now < _trailTimer) return;
            _trailTimer = now + _config.TrailTickInterval;
            for (int i = 0; i < _zones.Length; i++)
            {
                if (_zones[i].EndTime <= now) continue;
                _elements.Burst(_zones[i].Position, _config.TrailRadius, _zones[i].Dps * _config.TrailTickInterval, DamageElement.Fire, null);
            }
        }

        private void TickMeteors(float now)
        {
            if (!_state.TryGetEffect(BoonEffectKind.MeteorRain, out BoonEffect e) || e.Duration <= 0f) return;
            if (_meteorTimer <= 0f) _meteorTimer = now + e.Duration;
            if (now < _meteorTimer) return;
            _meteorTimer = now + e.Duration;
            RunRandom rng = Rng;
            if (rng == null) return;
            int n = _elements.FindTargets(transform.position, _config.MeteorSearchRadius);
            if (n == 0) return;
            for (int k = 0; k < e.Count; k++)
            {
                // Pick a random enemy position; targets buffer is overwritten by Burst, so read the position first.
                int count = _elements.FindTargets(transform.position, _config.MeteorSearchRadius);
                if (count == 0) return;
                Vector2 pos = _elements.TargetPosition(rng.Range(0, count));
                _elements.Burst(pos, _config.MeteorRadius, e.Value, DamageElement.Fire, _config.MeteorVfx);
            }
        }
    }
}
