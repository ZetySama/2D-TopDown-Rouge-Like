using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>Plays the directional player clips by state name and handles sprite flipping.</summary>
    public sealed class PlayerAnimator : MonoBehaviour
    {
        private const float HorizontalBias = 0.8f;
        private const float FlipDeadzone = 0.05f;

        // Index: 0 = south, 1 = east, 2 = north.
        private static readonly int[] Idle = { Animator.StringToHash("idle_s"), Animator.StringToHash("idle_e"), Animator.StringToHash("idle_n") };
        private static readonly int[] Run = { Animator.StringToHash("run_s"), Animator.StringToHash("run_e"), Animator.StringToHash("run_n") };
        private static readonly int[] Dash = { Animator.StringToHash("dash_s"), Animator.StringToHash("dash_e"), Animator.StringToHash("dash_n") };
        private static readonly int[] Hurt = { Animator.StringToHash("hurt_s"), Animator.StringToHash("hurt_e"), Animator.StringToHash("hurt_n") };
        private static readonly int Death = Animator.StringToHash("death_s");

        [SerializeField] private Animator _animator;
        [SerializeField] private SpriteRenderer _renderer;

        private int _currentHash;

        private void Reset()
        {
            _animator = GetComponentInChildren<Animator>();
            _renderer = GetComponentInChildren<SpriteRenderer>();
        }

        /// <summary>Selects the clip for the state and facing; only calls Play when the clip changes.</summary>
        public void Apply(PlayerState state, Vector2 facing, bool moving)
        {
            if (_animator == null) return;
            int dir = DirectionIndex(facing);
            if (dir == 1 && _renderer != null && Mathf.Abs(facing.x) > FlipDeadzone) _renderer.flipX = facing.x < 0f;

            int hash;
            switch (state)
            {
                case PlayerState.Dead: hash = Death; break;
                case PlayerState.Dash: hash = Dash[dir]; break;
                case PlayerState.Hurt: hash = Hurt[dir]; break;
                case PlayerState.Move: hash = Run[dir]; break;
                case PlayerState.Attack: hash = moving ? Run[dir] : Idle[dir]; break;
                default: hash = Idle[dir]; break;
            }
            if (hash == _currentHash) return;
            _currentHash = hash;
            _animator.Play(hash, 0, 0f);
        }

        private static int DirectionIndex(Vector2 facing)
        {
            if (Mathf.Abs(facing.x) > Mathf.Abs(facing.y) * HorizontalBias) return 1;
            return facing.y > 0f ? 2 : 0;
        }
    }
}
