using System;
using System.Collections.Generic;
using EmberWick.Roguelite.Core;
using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>
    /// Add to anything with a Health. Ticks burn/poison damage (DamageOverTime flag), tints sprites and exposes
    /// IsFrozen / IsStunned / SpeedMultiplier for AI to read. Frozen targets take bonus damage and the freeze breaks.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class StatusEffectHost : MonoBehaviour
    {
        private static readonly List<StatusEffectHost> ActiveHosts = new List<StatusEffectHost>(64);

        [SerializeField] private Health _health;
        [SerializeField] private StatusEffectConfig _config = new StatusEffectConfig();
        [Tooltip("Renderers to tint. Empty = all child SpriteRenderers.")]
        [SerializeField] private SpriteRenderer[] _tintRenderers;
        [Tooltip("Bosses: 0.5 halves freeze time.")]
        [SerializeField] private float _freezeDurationScale = 1f;
        [Tooltip("0 = fully affected, 1 = immune to stun.")]
        [SerializeField, Range(0f, 1f)] private float _stunResistance;
        [Tooltip("Reduces slow strength (boss time warp).")]
        [SerializeField, Range(0f, 1f)] private float _slowResistance;

        private StatusEffectSet _set;
        private Color[] _baseColors;
        private GameObject _source;
        private int _tintState = -1;

        /// <summary>All enabled hosts (read-only; do not modify).</summary>
        public static IReadOnlyList<StatusEffectHost> Hosts => ActiveHosts;

        public StatusEffectSet Set => _set;
        public bool IsFrozen => _set.IsFrozen;
        public bool IsStunned => _set.IsStunned;
        public bool IsBurning => _set.IsBurning;
        public bool IsChilled => _set.IsChilled;
        public int PoisonStacks => _set.PoisonStacks;
        /// <summary>1 = normal; 0 = cannot move. AI should multiply move speed by this.</summary>
        public float SpeedMultiplier => _set.SpeedMultiplier;
        public float AttackSpeedMultiplier => _set.AttackSpeedMultiplier;
        public Health Health => _health;

        public event Action FreezeBroken;

        private void Awake()
        {
            if (_health == null) _health = GetComponent<Health>();
            if (_tintRenderers == null || _tintRenderers.Length == 0) _tintRenderers = GetComponentsInChildren<SpriteRenderer>(true);
            _baseColors = new Color[_tintRenderers.Length];
            for (int i = 0; i < _tintRenderers.Length; i++) _baseColors[i] = _tintRenderers[i].color;
            _set = new StatusEffectSet(_config);
        }

        private void OnEnable()
        {
            ActiveHosts.Add(this);
            if (_health != null) { _health.Damaged += OnDamaged; _health.Died += ClearAll; }
        }

        private void OnDisable()
        {
            ActiveHosts.Remove(this);
            if (_health != null) { _health.Damaged -= OnDamaged; _health.Died -= ClearAll; }
            ClearAll();
        }

        public void ApplyBurn(GameObject source, float dps = -1f, float duration = -1f)
        {
            _source = source;
            _set.ApplyBurn(duration >= 0f ? duration : _config.BurnDuration, dps >= 0f ? dps : _config.BurnDps);
        }

        public void ApplyPoison(GameObject source, int stacks = 1)
        {
            _source = source;
            _set.ApplyPoison(stacks, _config.PoisonDuration, _config.PoisonDpsPerStack);
        }

        /// <summary>Adds chill stacks; returns true when the target froze.</summary>
        public bool ApplyChill(GameObject source, int stacks = 1)
        {
            _source = source;
            return _set.ApplyChill(stacks, _freezeDurationScale, StatusRules.FreezeExtraSeconds);
        }

        public void ApplyShock(float duration = -1f) => _set.ApplyShock(duration >= 0f ? duration : _config.ShockDuration);
        public void ApplyStun(float duration) => _set.ApplyStun(duration * (1f - _stunResistance));
        public void ApplySlow(float multiplier, float duration) => _set.ApplySlow(1f - (1f - multiplier) * (1f - _slowResistance), duration);

        public bool BreakFreeze()
        {
            if (!_set.BreakFreeze()) return false;
            FreezeBroken?.Invoke();
            return true;
        }

        public void ClearAll()
        {
            if (_set == null) return;
            _set.Clear();
            ApplyTint(0);
        }

        private void Update()
        {
            if (_set == null || !_set.HasAny) return;
            if (_health != null && _health.IsDead) { ClearAll(); return; }
            _set.Advance(Time.deltaTime);
            if (_set.FreezeExpired) FreezeBroken?.Invoke();
            if (_set.FireDamage > 0f) Deal(_set.FireDamage, DamageElement.Fire);
            if (_set.PoisonDamage > 0f)
                Deal(_set.PoisonDamage * (_set.IsBurning ? StatusRules.PoisonBurningMultiplier : 1f), DamageElement.Poison);
            ApplyTint(ResolveTint());
        }

        private int ResolveTint()
        {
            if (_set.IsFrozen) return 1;
            if (_set.IsShocked) return 4;
            if (_set.IsBurning) return 2;
            if (_set.PoisonStacks > 0) return 3;
            if (_set.ChillStacks > 0) return 1;
            return 0;
        }

        private void ApplyTint(int state)
        {
            if (state == _tintState || _tintRenderers == null) return;
            _tintState = state;
            Color tint = state == 1 ? _config.IceColor : state == 2 ? _config.FireColor : state == 3 ? _config.PoisonColor : state == 4 ? _config.LightningColor : Color.white;
            for (int i = 0; i < _tintRenderers.Length; i++)
            {
                if (_tintRenderers[i] == null) continue;
                _tintRenderers[i].color = state == 0 ? _baseColors[i] : _baseColors[i] * Color.Lerp(Color.white, tint, _config.TintStrength);
            }
        }

        private void Deal(float amount, DamageElement element)
        {
            if (_health == null || _health.IsDead) return;
            DamageInfo info = new DamageInfo
            {
                Amount = amount * StatusRules.ElementDamageMultiplier,
                Element = element,
                Flags = DamageFlags.DamageOverTime | DamageFlags.IgnoreInvulnerability,
                SourceTeam = Team.Player,
                Source = _source,
                HitPoint = transform.position,
                Direction = Vector2.zero
            };
            _health.ApplyDamage(in info);
        }

        private void OnDamaged(DamageInfo info, DamageResult result)
        {
            if (!result.Applied || result.Killed || (info.Flags & DamageFlags.DamageOverTime) != 0) return;
            if (!_set.IsFrozen) return;
            float extra = result.FinalAmount * (_set.FrozenDamageMultiplier - 1f);
            BreakFreeze();
            if (extra <= 0f) return;
            DamageInfo bonus = info;
            bonus.Amount = extra;
            bonus.Knockback = 0f;
            bonus.Flags = DamageFlags.DamageOverTime | DamageFlags.IgnoreInvulnerability;
            _health.ApplyDamage(in bonus);
        }
    }
}
