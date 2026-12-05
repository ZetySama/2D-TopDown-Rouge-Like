using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>Player tuning values (GDD 4.1).</summary>
    [CreateAssetMenu(menuName = "EmberWick/Config/Player", fileName = "PlayerConfig")]
    public sealed class PlayerConfig : ScriptableObject
    {
        [Header("Movement")]
        [SerializeField] private float _moveSpeed = 6f;
        [SerializeField] private float _accelerationTime = 0.06f;
        [SerializeField] private float _decelerationTime = 0.04f;
        [Range(0f, 1f)] [SerializeField] private float _attackMoveMultiplier = 0.35f;
        [SerializeField] private float _aimStickDeadzone = 0.25f;

        [Header("Dash")]
        [SerializeField] private float _dashDistance = 3.5f;
        [SerializeField] private float _dashDuration = 0.18f;
        [SerializeField] private float _dashInvulnerability = 0.22f;
        [SerializeField] private int _dashCharges = 1;
        [SerializeField] private float _dashCooldown = 0.6f;
        [Tooltip("Attack press buffered this long before dash end still fires when the dash ends.")]
        [SerializeField] private float _dashAttackBuffer = 0.1f;

        [Header("Input")]
        [SerializeField] private float _inputBuffer = 0.15f;

        [Header("Health")]
        [SerializeField] private float _maxHealth = 100f;
        [SerializeField] private float _hurtInvulnerability = 0.8f;
        [SerializeField] private float _hurtStun = 0.15f;
        [SerializeField] private float _hurtKnockbackDistance = 1.5f;
        [SerializeField] private float _hurtKnockbackDuration = 0.1f;

        public float MoveSpeed => _moveSpeed;
        public float AccelerationTime => _accelerationTime;
        public float DecelerationTime => _decelerationTime;
        public float AttackMoveMultiplier => _attackMoveMultiplier;
        public float AimStickDeadzone => _aimStickDeadzone;
        public float DashDistance => _dashDistance;
        public float DashDuration => _dashDuration;
        public float DashInvulnerability => _dashInvulnerability;
        public int DashCharges => _dashCharges;
        public float DashCooldown => _dashCooldown;
        public float DashAttackBuffer => _dashAttackBuffer;
        public float InputBuffer => _inputBuffer;
        public float MaxHealth => _maxHealth;
        public float HurtInvulnerability => _hurtInvulnerability;
        public float HurtStun => _hurtStun;
        public float HurtKnockbackDistance => _hurtKnockbackDistance;
        public float HurtKnockbackDuration => _hurtKnockbackDuration;
    }
}
