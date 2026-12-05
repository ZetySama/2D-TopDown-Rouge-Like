using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>
    /// Plain C# status state of one entity: burn, poison stacks, chill to freeze, shock, stun and slow.
    /// No allocations; <see cref="Advance"/> accumulates tick damage into FireDamage / PoisonDamage.
    /// </summary>
    public sealed class StatusEffectSet
    {
        private readonly StatusEffectConfig _cfg;
        private float _burnLeft, _burnDps, _burnTimer;
        private int _poisonStacks;
        private float _poisonLeft, _poisonDpsPerStack, _poisonTimer;
        private int _chillStacks;
        private float _chillLeft, _freezeLeft, _immunityLeft;
        private float _shockLeft, _stunLeft, _slowLeft, _slowMult = 1f;

        public StatusEffectSet(StatusEffectConfig config) { _cfg = config ?? new StatusEffectConfig(); }

        /// <summary>Burn damage accumulated by the last Advance call.</summary>
        public float FireDamage { get; private set; }
        public float PoisonDamage { get; private set; }
        /// <summary>True when a freeze ran out during the last Advance call.</summary>
        public bool FreezeExpired { get; private set; }

        public bool IsBurning => _burnLeft > 0f;
        public int PoisonStacks => _poisonStacks;
        public int ChillStacks => _chillStacks;
        public bool IsFrozen => _freezeLeft > 0f;
        public bool IsChilled => _chillStacks > 0 || IsFrozen;
        public bool IsFreezeImmune => _immunityLeft > 0f;
        public bool IsShocked => _shockLeft > 0f;
        public bool IsStunned => _stunLeft > 0f;
        public bool HasAny => IsBurning || _poisonStacks > 0 || IsChilled || IsShocked || IsStunned || _slowLeft > 0f || _immunityLeft > 0f;

        public float SpeedMultiplier
        {
            get
            {
                if (IsFrozen || IsStunned) return 0f;
                float m = 1f - Mathf.Min(1f, _chillStacks * _cfg.ChillSlowPerStack);
                if (_poisonStacks >= _cfg.PoisonMaxStacks) m *= 1f - _cfg.PoisonMaxStackSlow;
                return m * (_slowLeft > 0f ? _slowMult : 1f);
            }
        }

        public float AttackSpeedMultiplier => IsFrozen || IsStunned ? 0f : (_slowLeft > 0f ? _slowMult : 1f);
        public float FrozenDamageMultiplier => IsFrozen ? _cfg.FrozenDamageMultiplier : 1f;

        public void ApplyBurn(float duration, float dps)
        {
            if (_burnLeft <= 0f) { _burnTimer = 0f; _burnDps = dps; }
            else _burnDps = Mathf.Max(_burnDps, dps);
            _burnLeft = duration; // refresh, never stacks
        }

        public void ApplyPoison(int stacks, float duration, float dpsPerStack)
        {
            if (_poisonStacks <= 0) _poisonTimer = 0f;
            _poisonStacks = Mathf.Min(_cfg.PoisonMaxStacks, _poisonStacks + Mathf.Max(0, stacks));
            _poisonLeft = duration;
            _poisonDpsPerStack = Mathf.Max(_poisonDpsPerStack, dpsPerStack);
        }

        public void RemovePoison(int stacks)
        {
            _poisonStacks = Mathf.Max(0, _poisonStacks - stacks);
            if (_poisonStacks == 0) { _poisonLeft = 0f; _poisonDpsPerStack = 0f; }
        }

        /// <summary>Adds chill stacks. Returns true when this call started a freeze.</summary>
        public bool ApplyChill(int stacks, float freezeScale = 1f, float freezeExtra = 0f)
        {
            if (IsFrozen || IsFreezeImmune || stacks <= 0) return false;
            _chillStacks += stacks;
            _chillLeft = _cfg.ChillDuration;
            if (_chillStacks < _cfg.ChillStacksToFreeze) return false;
            _chillStacks = 0;
            _chillLeft = 0f;
            _freezeLeft = Mathf.Max(0.01f, _cfg.FreezeDuration * freezeScale + freezeExtra);
            return true;
        }

        /// <summary>Ends a freeze early and starts the ice immunity. Returns true if it was frozen.</summary>
        public bool BreakFreeze()
        {
            if (!IsFrozen) return false;
            _freezeLeft = 0f;
            _immunityLeft = _cfg.FreezeImmunity;
            return true;
        }

        public void ApplyShock(float duration) => _shockLeft = Mathf.Max(_shockLeft, duration);
        public void ApplyStun(float duration) => _stunLeft = Mathf.Max(_stunLeft, duration);

        public void ApplySlow(float multiplier, float duration)
        {
            _slowMult = _slowLeft > 0f ? Mathf.Min(_slowMult, multiplier) : multiplier;
            _slowLeft = Mathf.Max(_slowLeft, duration);
        }

        public void Clear()
        {
            _burnLeft = _burnTimer = _burnDps = 0f;
            _poisonStacks = 0; _poisonLeft = _poisonTimer = _poisonDpsPerStack = 0f;
            _chillStacks = 0; _chillLeft = _freezeLeft = _immunityLeft = 0f;
            _shockLeft = _stunLeft = _slowLeft = 0f; _slowMult = 1f;
            FireDamage = PoisonDamage = 0f; FreezeExpired = false;
        }

        public void Advance(float dt)
        {
            FireDamage = 0f; PoisonDamage = 0f; FreezeExpired = false;
            float interval = _cfg.TickInterval;

            if (_burnLeft > 0f)
            {
                _burnTimer += Mathf.Min(dt, _burnLeft);
                while (_burnTimer >= interval) { _burnTimer -= interval; FireDamage += _burnDps * interval; }
                _burnLeft -= dt;
                if (_burnLeft <= 0f) { _burnLeft = 0f; _burnTimer = 0f; _burnDps = 0f; }
            }
            if (_poisonStacks > 0)
            {
                _poisonTimer += Mathf.Min(dt, _poisonLeft);
                while (_poisonTimer >= interval) { _poisonTimer -= interval; PoisonDamage += _poisonDpsPerStack * _poisonStacks * interval; }
                _poisonLeft -= dt;
                if (_poisonLeft <= 0f) { _poisonStacks = 0; _poisonLeft = 0f; _poisonTimer = 0f; _poisonDpsPerStack = 0f; }
            }
            if (_chillStacks > 0)
            {
                _chillLeft -= dt;
                if (_chillLeft <= 0f) { _chillStacks = 0; _chillLeft = 0f; }
            }
            if (_freezeLeft > 0f)
            {
                _freezeLeft -= dt;
                if (_freezeLeft <= 0f) { _freezeLeft = 0f; _immunityLeft = _cfg.FreezeImmunity; FreezeExpired = true; }
            }
            else if (_immunityLeft > 0f) _immunityLeft = Mathf.Max(0f, _immunityLeft - dt);
            if (_shockLeft > 0f) _shockLeft = Mathf.Max(0f, _shockLeft - dt);
            if (_stunLeft > 0f) _stunLeft = Mathf.Max(0f, _stunLeft - dt);
            if (_slowLeft > 0f) { _slowLeft -= dt; if (_slowLeft <= 0f) { _slowLeft = 0f; _slowMult = 1f; } }
        }
    }
}
