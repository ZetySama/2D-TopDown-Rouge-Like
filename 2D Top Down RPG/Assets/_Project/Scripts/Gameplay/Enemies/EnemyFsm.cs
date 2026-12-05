using EmberWick.Roguelite.Core;
using System;

namespace EmberWick.Roguelite.Gameplay
{
    public enum EnemyState { Idle, Chase, Telegraph, Attack, Recover, Stunned, Dead }

    /// <summary>Timing parameters of the enemy FSM (copied from EnemyDefinition, scaled by elite modifiers).</summary>
    public struct EnemyFsmConfig
    {
        public float TelegraphTime;
        public float ActiveTime;
        public float RecoverTime;
        public float Cooldown;
        public float DetectionRange;
    }

    /// <summary>
    /// Plain C# enemy state machine: Idle, Chase, Telegraph, Attack, Recover, plus Stunned and Dead.
    /// Pure timing logic with no Unity dependency; EnemyBrain feeds it and reacts to StateChanged.
    /// </summary>
    public sealed class EnemyFsm
    {
        private EnemyFsmConfig _config;
        private float _stunDuration;
        private bool _alerted;

        /// <summary>True once the enemy knows about the player; alerted enemies chase regardless of detection range.</summary>
        public bool IsAlerted => _alerted;

        /// <summary>Wave-spawned and damaged enemies are alerted: they never fall back to range-based idling.</summary>
        public void Alert() { _alerted = true; }

        public EnemyState State { get; private set; }
        public float StateTime { get; private set; }
        public float CooldownRemaining { get; private set; }

        public event Action<EnemyState, EnemyState> StateChanged;

        public EnemyFsm(EnemyFsmConfig config) { _config = config; }

        public bool CanBeginAttack => (State == EnemyState.Idle || State == EnemyState.Chase) && CooldownRemaining <= 0f;
        public bool IsBusy => State == EnemyState.Telegraph || State == EnemyState.Attack;

        /// <summary>0..1 progress of the current timed state (Telegraph, Attack, Recover, Stunned).</summary>
        public float Normalized
        {
            get
            {
                float d = CurrentDuration();
                return d <= 0f ? 1f : Math.Min(1f, StateTime / d);
            }
        }

        public void Configure(EnemyFsmConfig config) { _config = config; }

        /// <summary>Back to Idle with no cooldown. Does not raise StateChanged.</summary>
        public void Reset()
        {
            State = EnemyState.Idle;
            StateTime = 0f;
            CooldownRemaining = 0f;
            _stunDuration = 0f;
            _alerted = false;
        }

        /// <param name="targetDistance">Distance to the target, negative when there is no target.</param>
        public void Tick(float dt, float targetDistance)
        {
            if (CooldownRemaining > 0f) CooldownRemaining = Math.Max(0f, CooldownRemaining - dt);
            if (State == EnemyState.Dead) return;
            StateTime += dt;
            bool hasTarget = targetDistance >= 0f;

            switch (State)
            {
                case EnemyState.Idle:
                    if (hasTarget && (_alerted || targetDistance <= _config.DetectionRange))
                    {
                        _alerted = true;
                        Transition(EnemyState.Chase);
                    }
                    break;
                case EnemyState.Chase:
                    if (!hasTarget) Transition(EnemyState.Idle);
                    break;
                case EnemyState.Telegraph:
                    if (StateTime >= _config.TelegraphTime) Transition(EnemyState.Attack);
                    break;
                case EnemyState.Attack:
                    if (StateTime >= _config.ActiveTime) EnterRecover();
                    break;
                case EnemyState.Recover:
                    if (StateTime >= _config.RecoverTime) Transition(hasTarget ? EnemyState.Chase : EnemyState.Idle);
                    break;
                case EnemyState.Stunned:
                    if (StateTime >= _stunDuration) Transition(hasTarget ? EnemyState.Chase : EnemyState.Idle);
                    break;
            }
        }

        /// <summary>Starts a telegraph if the FSM is free and off cooldown.</summary>
        public bool BeginTelegraph()
        {
            if (!CanBeginAttack) return false;
            Transition(EnemyState.Telegraph);
            return true;
        }

        /// <summary>Ends the active phase early (attack finished before ActiveTime).</summary>
        public void FinishAttack()
        {
            if (State == EnemyState.Attack) EnterRecover();
        }

        public void Stun(float duration)
        {
            if (State == EnemyState.Dead) return;
            _stunDuration = duration;
            if (State == EnemyState.Stunned) { StateTime = 0f; return; }
            Transition(EnemyState.Stunned);
        }

        public void Die()
        {
            if (State == EnemyState.Dead) return;
            Transition(EnemyState.Dead);
        }

        private void EnterRecover()
        {
            CooldownRemaining = _config.Cooldown;
            Transition(EnemyState.Recover);
        }

        private float CurrentDuration()
        {
            switch (State)
            {
                case EnemyState.Telegraph: return _config.TelegraphTime;
                case EnemyState.Attack: return _config.ActiveTime;
                case EnemyState.Recover: return _config.RecoverTime;
                case EnemyState.Stunned: return _stunDuration;
                default: return 0f;
            }
        }

        private void Transition(EnemyState next)
        {
            EnemyState from = State;
            State = next;
            StateTime = 0f;
            StateChanged?.Invoke(from, next);
        }
    }
}
