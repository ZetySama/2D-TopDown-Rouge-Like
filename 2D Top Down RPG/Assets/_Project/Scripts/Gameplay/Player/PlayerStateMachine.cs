using System;

namespace EmberWick.Roguelite.Gameplay
{
    public enum PlayerState { Idle, Move, Attack, Dash, Hurt, Dead }

    /// <summary>Plain C# state holder with transition rules for the player. Dead is terminal.</summary>
    public sealed class PlayerStateMachine
    {
        public PlayerState State { get; private set; } = PlayerState.Idle;
        public float StateTime { get; private set; }

        public event Action<PlayerState, PlayerState> Changed;

        public void Tick(float dt) => StateTime += dt;

        public bool CanEnter(PlayerState next)
        {
            if (State == PlayerState.Dead) return false;
            switch (next)
            {
                case PlayerState.Attack: return State == PlayerState.Idle || State == PlayerState.Move || State == PlayerState.Attack;
                case PlayerState.Dash: return State != PlayerState.Hurt;
                default: return true;
            }
        }

        public bool TryEnter(PlayerState next)
        {
            if (!CanEnter(next) || (next == State && next != PlayerState.Attack)) return false;
            PlayerState previous = State;
            State = next;
            StateTime = 0f;
            Changed?.Invoke(previous, next);
            return true;
        }
    }
}
