using System;
using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>Three-hit combo plus spin special. Plain C#; time is passed in so it is unit-testable.</summary>
    public sealed class SwordBehaviour : IWeaponBehaviour
    {
        /// <summary>Fraction of recovery that must elapse before a dash may cancel it (last 60% cancels).</summary>
        public const float DashCancelRecoveryFraction = 0.4f;
        private const float MinAttackSpeed = 0.1f;

        private readonly AttackDefinition[] _combo;
        private readonly AttackDefinition _special;
        private readonly float _comboResetTime;
        private readonly float _specialCooldown;

        private AttackDefinition _current;
        private int _currentIndex;
        private bool _currentIsSpecial;
        private float _windupEnd, _activeEnd, _recoveryEnd;
        private int _lastIndex = -1;
        private float _lastEndTime;
        private float _specialReadyTime;
        private float _attackSpeed = 1f;

        public SwordBehaviour(AttackDefinition[] combo, AttackDefinition special, float comboResetTime, float specialCooldown)
        {
            _combo = combo ?? Array.Empty<AttackDefinition>();
            _special = special;
            _comboResetTime = comboResetTime;
            _specialCooldown = specialCooldown;
        }

        public WeaponPhase Phase { get; private set; }
        public bool IsBusy => Phase != WeaponPhase.Idle;
        public float PhaseStartTime { get; private set; }
        public float PhaseEndTime { get; private set; }
        public float AttackSpeed { get => _attackSpeed; set => _attackSpeed = Mathf.Max(MinAttackSpeed, value); }
        public int CurrentComboIndex => _currentIndex;

        public event Action<WeaponPhaseEvent> PhaseEntered;

        public bool IsSpecialReady(float now) => _special != null && now >= _specialReadyTime;

        /// <summary>Combo step the next primary press would start at the given time.</summary>
        public int NextComboIndex(float now)
        {
            bool continues = _lastIndex >= 0 && now - _lastEndTime <= _comboResetTime && _lastIndex + 1 < _combo.Length;
            return continues ? _lastIndex + 1 : 0;
        }

        public bool TryPrimary(float now)
        {
            Tick(now);
            if (Phase != WeaponPhase.Idle || _combo.Length == 0) return false;
            int index = NextComboIndex(now);
            Begin(_combo[index], index, false, now);
            return true;
        }

        public bool TrySecondary(float now)
        {
            Tick(now);
            if (Phase != WeaponPhase.Idle || !IsSpecialReady(now)) return false;
            _specialReadyTime = now + _specialCooldown;
            Begin(_special, -1, true, now);
            return true;
        }

        public void Tick(float now)
        {
            while (Phase != WeaponPhase.Idle)
            {
                if (Phase == WeaponPhase.Windup && now >= _windupEnd) Enter(WeaponPhase.Active, _windupEnd, _activeEnd);
                else if (Phase == WeaponPhase.Active && now >= _activeEnd) Enter(WeaponPhase.Recovery, _activeEnd, _recoveryEnd);
                else if (Phase == WeaponPhase.Recovery && now >= _recoveryEnd)
                {
                    _lastIndex = _currentIsSpecial ? -1 : _currentIndex;
                    _lastEndTime = _recoveryEnd;
                    Enter(WeaponPhase.Idle, _recoveryEnd, _recoveryEnd);
                }
                else break;
            }
        }

        public bool CanCancelIntoDash(float now)
        {
            switch (Phase)
            {
                case WeaponPhase.Idle: return true;
                case WeaponPhase.Windup: return true;
                case WeaponPhase.Active: return false;
                default:
                    float length = PhaseEndTime - PhaseStartTime;
                    return length <= 0f || (now - PhaseStartTime) / length >= DashCancelRecoveryFraction;
            }
        }

        public void Cancel()
        {
            if (Phase == WeaponPhase.Idle) return;
            _lastIndex = -1;
            Phase = WeaponPhase.Idle;
            PhaseEntered?.Invoke(new WeaponPhaseEvent(WeaponPhase.Idle, _current, _currentIndex, _currentIsSpecial));
        }

        private void Begin(AttackDefinition def, int index, bool special, float now)
        {
            _current = def;
            _currentIndex = index;
            _currentIsSpecial = special;
            float speed = _attackSpeed;
            _windupEnd = now + def.Windup / speed;
            _activeEnd = _windupEnd + def.ActiveTime / speed;
            _recoveryEnd = _activeEnd + def.Recovery / speed;
            Enter(WeaponPhase.Windup, now, _windupEnd);
        }

        private void Enter(WeaponPhase phase, float start, float end)
        {
            Phase = phase;
            PhaseStartTime = start;
            PhaseEndTime = end;
            PhaseEntered?.Invoke(new WeaponPhaseEvent(phase, _current, _currentIndex, _currentIsSpecial));
        }
    }
}
