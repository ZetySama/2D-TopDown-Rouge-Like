using System;
using EmberWick.Roguelite.Core;
using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>
    /// Hit points, i-frames and death for any entity. Raises DamageAppliedEvent / EntityDiedEvent and,
    /// for Team.Player, PlayerHealthChangedEvent / PlayerDiedEvent.
    /// </summary>
    public sealed class Health : MonoBehaviour, IDamageable
    {
        [SerializeField] private Team _team = Team.Enemy;
        [SerializeField] private float _maxHealth = 100f;
        [Tooltip("I-frame seconds granted after surviving a hit.")]
        [SerializeField] private float _hurtInvulnerability;

        private float _current;
        private float _invulnerableTimer;
        private bool _initialized;
        private bool _dead;

        public Team Team => _team;
        public bool CanReceiveDamage => !_dead;
        public Transform Transform => transform;
        public float Current { get { EnsureInit(); return _current; } }
        public float Max => _maxHealth;
        public bool IsDead => _dead;
        public bool IsInvulnerable => _invulnerableTimer > 0f;

        /// <summary>Fired after damage was applied (also on the killing blow).</summary>
        public event Action<DamageInfo, DamageResult> Damaged;
        public event Action Died;

        /// <summary>Optional hit filter (shield ability): return true to swallow the hit completely.</summary>
        public Func<DamageInfo, bool> BlockHit;
        /// <summary>Optional lethal-hit guard (Last Spark boon): return true to survive with 1 HP.</summary>
        public Func<bool> PreventLethal;

        private void Awake() => EnsureInit();

        private void Update() => Tick(Time.deltaTime);

        /// <summary>Advances the i-frame timer. Called by Update; exposed for tests.</summary>
        public void Tick(float dt)
        {
            if (_invulnerableTimer > 0f) _invulnerableTimer = Mathf.Max(0f, _invulnerableTimer - dt);
        }

        public void SetTeam(Team team) => _team = team;

        /// <summary>Sets max HP and hurt i-frame duration and refills health.</summary>
        public void Configure(float maxHealth, float hurtInvulnerability)
        {
            _maxHealth = Mathf.Max(1f, maxHealth);
            _hurtInvulnerability = Mathf.Max(0f, hurtInvulnerability);
            _current = _maxHealth;
            _dead = false;
            _initialized = true;
        }

        /// <summary>Changes max HP keeping the current ratio.</summary>
        public void SetMaxHealth(float maxHealth)
        {
            EnsureInit();
            float ratio = _maxHealth > 0f ? _current / _maxHealth : 1f;
            _maxHealth = Mathf.Max(1f, maxHealth);
            _current = Mathf.Min(_maxHealth, Mathf.Max(_dead ? 0f : 1f, _maxHealth * ratio));
            RaisePlayerHealth(0f);
        }

        /// <summary>Resets to full health and clears death (pooled entities).</summary>
        public void ResetHealth()
        {
            _current = _maxHealth;
            _dead = false;
            _invulnerableTimer = 0f;
            _initialized = true;
            RaisePlayerHealth(0f);
        }

        /// <summary>Re-publishes the current player health (HUD initialisation).</summary>
        public void PublishState() => RaisePlayerHealth(0f);

        /// <summary>Sets current health directly (run restore, revive). Clamped to [1, max]; ignored when dead.</summary>
        public void SetCurrent(float hp) { EnsureInit(); if (_dead) return; _current = Mathf.Clamp(hp, 1f, _maxHealth); RaisePlayerHealth(0f); }

        public void SetInvulnerable(float seconds) => _invulnerableTimer = Mathf.Max(_invulnerableTimer, seconds);

        public void ClearInvulnerability() => _invulnerableTimer = 0f;

        public float Heal(float amount)
        {
            EnsureInit();
            if (_dead || amount <= 0f) return 0f;
            float before = _current;
            _current = Mathf.Min(_maxHealth, _current + amount);
            float healed = _current - before;
            if (healed > 0f) RaisePlayerHealth(healed);
            return healed;
        }

        public DamageResult ApplyDamage(in DamageInfo info)
        {
            EnsureInit();
            if (_dead) return DamageResult.Ignored;
            if (info.SourceTeam != Team.Neutral && info.SourceTeam == _team) return DamageResult.Ignored;
            bool ignoreIframes = (info.Flags & DamageFlags.IgnoreInvulnerability) != 0;
            if (_invulnerableTimer > 0f && !ignoreIframes) return DamageResult.Ignored;

            if (BlockHit != null && BlockHit(info)) return DamageResult.Ignored;

            float final = Mathf.Max(0f, info.Amount);
            if (PreventLethal != null && _current - final <= 0f && PreventLethal()) final = Mathf.Max(0f, _current - 1f);
            float before = _current;
            _current = Mathf.Max(0f, _current - final);
            bool killed = _current <= 0f;
            if (killed) _dead = true;
            else if (_hurtInvulnerability > 0f) SetInvulnerable(_hurtInvulnerability);

            var result = new DamageResult { Applied = true, FinalAmount = before - _current, Killed = killed };
            Vector3 pos = transform.position;
            EventBus<DamageAppliedEvent>.Raise(new DamageAppliedEvent
            {
                Info = info, Result = result, Target = gameObject, TargetTeam = _team, Position = pos
            });
            RaisePlayerHealth(_current - before);
            Damaged?.Invoke(info, result);

            if (killed)
            {
                EventBus<EntityDiedEvent>.Raise(new EntityDiedEvent { Entity = gameObject, Team = _team, Position = pos, KillingBlow = info });
                if (_team == Team.Player) EventBus<PlayerDiedEvent>.Raise(new PlayerDiedEvent { Position = pos });
                Died?.Invoke();
            }
            return result;
        }

        private void EnsureInit()
        {
            if (_initialized) return;
            _initialized = true;
            _current = _maxHealth;
        }

        private void RaisePlayerHealth(float delta)
        {
            if (_team != Team.Player) return;
            EventBus<PlayerHealthChangedEvent>.Raise(new PlayerHealthChangedEvent { Current = _current, Max = _maxHealth, Delta = delta });
        }
    }
}
