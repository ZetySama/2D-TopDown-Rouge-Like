using System;
using UnityEngine;
using EmberWick.Roguelite.Core;

namespace EmberWick.Roguelite.Gameplay
{
    public enum ShotKind { Primary, Charged, Blast }

    /// <summary>What a ranged weapon wants fired when it enters its Active phase.</summary>
    public readonly struct ShotRequest
    {
        public readonly ShotKind Kind;
        public readonly float DamageMultiplier;
        public readonly float ChargeFraction;
        public readonly AttackDefinition Attack;

        public ShotRequest(ShotKind kind, float damageMultiplier, float chargeFraction, AttackDefinition attack)
        {
            Kind = kind; DamageMultiplier = damageMultiplier; ChargeFraction = chargeFraction; Attack = attack;
        }
    }

    /// <summary>Projectile weapon behaviour: WeaponController spawns the shot described by PendingShot on Active.</summary>
    public interface IRangedWeaponBehaviour : IWeaponBehaviour
    {
        bool IsCharging { get; }
        float ChargeFraction { get; }
        bool IsFullyCharged { get; }
        ShotRequest PendingShot { get; }
        /// <summary>Fed every frame by the controller with the secondary button state.</summary>
        void SetSecondaryHeld(bool held);
    }

    /// <summary>Receives hit notifications from pooled player projectiles (implemented by WeaponController).</summary>
    public interface IProjectileHitListener
    {
        void OnProjectileHit(IDamageable target, DamageResult result);
    }

    /// <summary>Shared phase timing (windup, active, recovery) for Bow and Staff. Plain C#, time is passed in.</summary>
    public abstract class RangedBehaviourBase : IRangedWeaponBehaviour
    {
        private const float MinAttackSpeed = 0.1f;

        protected readonly AttackDefinition PrimaryDef;
        protected readonly AttackDefinition SpecialDef;
        private AttackDefinition _current;
        private bool _currentIsSpecial;
        private float _windupEnd, _activeEnd, _recoveryEnd;
        private float _attackSpeed = 1f;

        protected RangedBehaviourBase(AttackDefinition primary, AttackDefinition special)
        {
            PrimaryDef = primary;
            SpecialDef = special;
        }

        public WeaponPhase Phase { get; protected set; }
        public bool IsBusy => Phase != WeaponPhase.Idle;
        public float PhaseStartTime { get; protected set; }
        public float PhaseEndTime { get; protected set; }
        public float AttackSpeed { get => _attackSpeed; set => _attackSpeed = Mathf.Max(MinAttackSpeed, value); }
        public ShotRequest PendingShot { get; protected set; }
        public virtual bool IsCharging => false;
        public virtual float ChargeFraction => 0f;
        public virtual bool IsFullyCharged => false;

        public event Action<WeaponPhaseEvent> PhaseEntered;

        public virtual void SetSecondaryHeld(bool held) { }
        public abstract bool TrySecondary(float now);

        public bool TryPrimary(float now)
        {
            Tick(now);
            if (Phase != WeaponPhase.Idle || PrimaryDef == null) return false;
            Begin(PrimaryDef, new ShotRequest(ShotKind.Primary, PrimaryDef.DamageMultiplier, 0f, PrimaryDef), false, now, true);
            return true;
        }

        public virtual void Tick(float now)
        {
            while (Phase != WeaponPhase.Idle)
            {
                if (Phase == WeaponPhase.Windup && now >= _windupEnd) Enter(WeaponPhase.Active, _windupEnd, _activeEnd);
                else if (Phase == WeaponPhase.Active && now >= _activeEnd) Enter(WeaponPhase.Recovery, _activeEnd, _recoveryEnd);
                else if (Phase == WeaponPhase.Recovery && now >= _recoveryEnd) Enter(WeaponPhase.Idle, _recoveryEnd, _recoveryEnd);
                else break;
            }
        }

        public bool CanCancelIntoDash(float now) => Phase != WeaponPhase.Active;

        public virtual void Cancel()
        {
            if (Phase == WeaponPhase.Idle) return;
            Phase = WeaponPhase.Idle;
            PhaseEntered?.Invoke(new WeaponPhaseEvent(WeaponPhase.Idle, _current, 0, _currentIsSpecial));
        }

        /// <summary>Starts an attack. With <paramref name="withWindup"/> false it jumps straight into the Active phase.</summary>
        protected void Begin(AttackDefinition def, ShotRequest shot, bool special, float now, bool withWindup)
        {
            _current = def;
            _currentIsSpecial = special;
            PendingShot = shot;
            float speed = _attackSpeed;
            _windupEnd = withWindup ? now + def.Windup / speed : now;
            _activeEnd = _windupEnd + def.ActiveTime / speed;
            _recoveryEnd = _activeEnd + def.Recovery / speed;
            if (withWindup) Enter(WeaponPhase.Windup, now, _windupEnd);
            else Enter(WeaponPhase.Active, now, _activeEnd);
        }

        /// <summary>Enters a phase without scheduling (charge window).</summary>
        protected void EnterPhase(WeaponPhase phase, float start, float end, AttackDefinition def, bool special)
        {
            _current = def;
            _currentIsSpecial = special;
            Enter(phase, start, end);
        }

        private void Enter(WeaponPhase phase, float start, float end)
        {
            Phase = phase;
            PhaseStartTime = start;
            PhaseEndTime = end;
            PhaseEntered?.Invoke(new WeaponPhaseEvent(phase, _current, _currentIsSpecial ? -1 : 0, _currentIsSpecial));
        }
    }
}
