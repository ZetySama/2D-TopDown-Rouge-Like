using EmberWick.Roguelite.Core;
using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>
    /// Thin bridge between input, Rigidbody2D, Health, WeaponController and animation.
    /// Reads input in Update, applies velocity in FixedUpdate. Rules live in PlayerStateMachine / InputBuffer.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(Health))]
    public sealed class PlayerController : MonoBehaviour
    {
        private const int CmdAttack = 0;
        private const int CmdSpecial = 1;
        private const int CmdDash = 2;
        private const int CommandCount = 3;
        private const float MoveInputEpsilon = 0.0001f;

        [SerializeField] private PlayerConfig _config;
        [SerializeField] private Health _health;
        [SerializeField] private Rigidbody2D _body;
        [SerializeField] private WeaponController _weapon;
        [SerializeField] private PlayerAnimator _animator;
        [SerializeField] private KnockbackReceiver _knockback;
        [Tooltip("Used when no IInputService is registered.")]
        [SerializeField] private InputService _inputFallback;
        [SerializeField] private Camera _camera;

        private readonly PlayerStateMachine _fsm = new PlayerStateMachine();
        private IInputService _input;
        private InputBuffer _buffer;
        private AimProvider _aimProvider;
        private Vector2 _moveInput;
        private Vector2 _aim = Vector2.down;
        private Vector2 _dashDir;
        private float _dashSpeed;
        private float _moveSpeed;
        private int _charges;
        private float _rechargeTimer;
        private Vector2 _lungeVelocity;
        private float _lungeTimeLeft;
        private bool _subscribed;

        public PlayerState State => _fsm.State;
        public Vector2 Aim => _aim;
        public int DashCharges => _charges;

        private void Awake()
        {
            if (_body == null) _body = GetComponent<Rigidbody2D>();
            if (_health == null) _health = GetComponent<Health>();
            if (_weapon == null) _weapon = GetComponentInChildren<WeaponController>();
            if (_animator == null) _animator = GetComponentInChildren<PlayerAnimator>();
            if (_knockback == null) _knockback = GetComponent<KnockbackReceiver>();
            if (_camera == null) _camera = Camera.main; // once, never per frame

            _body.gravityScale = 0f;
            _body.freezeRotation = true;
            _body.linearDamping = 0f;

            _buffer = new InputBuffer(CommandCount, _config.InputBuffer);
            _aimProvider = new AimProvider(_config.AimStickDeadzone);
            _aimProvider.SetCamera(_camera);
            _moveSpeed = _config.MoveSpeed;
            _dashSpeed = _config.DashDistance / _config.DashDuration;
            _charges = _config.DashCharges;
            _health.SetTeam(Team.Player);
            _health.Configure(_config.MaxHealth, _config.HurtInvulnerability);
        }

        private void OnEnable()
        {
            if (!Services.TryGet(out _input) && _inputFallback != null) _input = _inputFallback;
            if (_input == null) { Debug.LogWarning("PlayerController: no IInputService available.", this); return; }
            _input.PrimaryPressed += OnPrimaryPressed;
            _input.SecondaryPressed += OnSecondaryPressed;
            _input.DashPressed += OnDashPressed;
            _health.Damaged += OnDamaged;
            _health.Died += OnDied;
            if (_weapon != null) _weapon.LungeRequested += OnLunge;
            _subscribed = true;
        }

        private void OnDisable()
        {
            if (!_subscribed) return;
            _subscribed = false;
            _input.PrimaryPressed -= OnPrimaryPressed;
            _input.SecondaryPressed -= OnSecondaryPressed;
            _input.DashPressed -= OnDashPressed;
            _health.Damaged -= OnDamaged;
            _health.Died -= OnDied;
            if (_weapon != null) _weapon.LungeRequested -= OnLunge;
        }

        private void Start()
        {
            EventBus<PlayerSpawnedEvent>.Raise(new PlayerSpawnedEvent { Player = gameObject });
            _health.PublishState();
            RaiseCharges();
        }

        public void SetCamera(Camera camera) { _camera = camera; _aimProvider?.SetCamera(camera); }
        public void SetMoveSpeed(float speed) => _moveSpeed = speed;

        /// <summary>Updates dash charge capacity (meta/boons). Cooldown restarts if below max.</summary>
        public void SetMaxDashCharges(int max)
        {
            _maxChargesOverride = max;
            _charges = Mathf.Min(_charges, max);
            RaiseCharges();
        }

        /// <summary>Scales the dash recharge time (boons: 0.85 = 15% faster).</summary>
        public void SetDashCooldownMultiplier(float multiplier) => _dashCooldownMultiplier = Mathf.Max(0.05f, multiplier);

        private float _dashCooldownMultiplier = 1f;
        private float DashCooldown => _config.DashCooldown * _dashCooldownMultiplier;
        private int _maxChargesOverride = -1;
        private int MaxCharges => _maxChargesOverride >= 0 ? _maxChargesOverride : _config.DashCharges;

        private void OnPrimaryPressed() => _buffer.Record(CmdAttack, Time.unscaledTime);
        private void OnSecondaryPressed() => _buffer.Record(CmdSpecial, Time.unscaledTime);
        private void OnDashPressed() => _buffer.Record(CmdDash, Time.unscaledTime);

        private void Update()
        {
            if (_input == null || _fsm.State == PlayerState.Dead)
            {
                _animator?.Apply(_fsm.State, _aim, false);
                return;
            }
            float dt = Time.deltaTime;
            float now = Time.unscaledTime;
            _fsm.Tick(dt);
            _moveInput = Vector2.ClampMagnitude(_input.Move, 1f);
            bool hasMove = _moveInput.sqrMagnitude > MoveInputEpsilon;
            _aim = _aimProvider.Evaluate(_input, _body.position, hasMove ? _moveInput : Vector2.zero, dt);
            if (_weapon != null) _weapon.SetAim(_aim);

            if (_input.PrimaryHeld) _buffer.Record(CmdAttack, now);
            TickRecharge(dt);
            if (_lungeTimeLeft > 0f) _lungeTimeLeft -= dt;

            switch (_fsm.State)
            {
                case PlayerState.Dash: UpdateDash(now); break;
                case PlayerState.Hurt:
                    if (_fsm.StateTime >= _config.HurtStun) _fsm.TryEnter(hasMove ? PlayerState.Move : PlayerState.Idle);
                    break;
                default: UpdateActive(now, hasMove); break;
            }

            bool moving = hasMove && _fsm.State != PlayerState.Hurt;
            Vector2 facing = _fsm.State == PlayerState.Dash ? _dashDir : _aim;
            _animator?.Apply(_fsm.State, facing, moving);
        }

        private void UpdateActive(float now, bool hasMove)
        {
            if (_fsm.State == PlayerState.Attack && (_weapon == null || !_weapon.IsBusy))
                _fsm.TryEnter(hasMove ? PlayerState.Move : PlayerState.Idle);

            if (_buffer.Peek(CmdDash, now) && _charges > 0 && (_weapon == null || _weapon.CanCancelIntoDash))
            {
                _buffer.TryConsume(CmdDash, now);
                StartDash(hasMove);
                return;
            }

            if (_weapon != null)
            {
                if (_buffer.Peek(CmdSpecial, now) && _weapon.TrySecondary())
                {
                    _buffer.TryConsume(CmdSpecial, now);
                    _fsm.TryEnter(PlayerState.Attack);
                }
                else if (_buffer.Peek(CmdAttack, now) && _weapon.TryPrimary())
                {
                    _buffer.TryConsume(CmdAttack, now);
                    _fsm.TryEnter(PlayerState.Attack);
                }
            }

            if (_fsm.State == PlayerState.Idle && hasMove) _fsm.TryEnter(PlayerState.Move);
            else if (_fsm.State == PlayerState.Move && !hasMove) _fsm.TryEnter(PlayerState.Idle);
        }

        private void StartDash(bool hasMove)
        {
            if (_weapon != null) _weapon.CancelAttack();
            _lungeTimeLeft = 0f;
            _dashDir = hasMove ? _moveInput.normalized : _aim;
            _charges--;
            if (_rechargeTimer <= 0f) _rechargeTimer = DashCooldown;
            RaiseCharges();
            _health.SetInvulnerable(_config.DashInvulnerability);
            _fsm.TryEnter(PlayerState.Dash);
            EventBus<PlayerDashedEvent>.Raise(new PlayerDashedEvent
            {
                Player = gameObject, From = _body.position, Direction = _dashDir, Duration = _config.DashDuration
            });
        }

        private void UpdateDash(float now)
        {
            if (_fsm.StateTime < _config.DashDuration) return;
            bool hasMove = _moveInput.sqrMagnitude > MoveInputEpsilon;
            _fsm.TryEnter(hasMove ? PlayerState.Move : PlayerState.Idle);
            if (_weapon != null && _buffer.Peek(CmdAttack, now, _config.DashAttackBuffer) && _weapon.TryPrimary())
            {
                _buffer.TryConsume(CmdAttack, now, _config.DashAttackBuffer);
                _fsm.TryEnter(PlayerState.Attack);
            }
        }

        private void TickRecharge(float dt)
        {
            if (_charges >= MaxCharges) { _rechargeTimer = 0f; return; }
            if (_rechargeTimer <= 0f) _rechargeTimer = DashCooldown;
            _rechargeTimer -= dt;
            if (_rechargeTimer > 0f) return;
            _charges++;
            _rechargeTimer = _charges < MaxCharges ? DashCooldown : 0f;
            RaiseCharges();
        }

        private void RaiseCharges() =>
            EventBus<PlayerDashChargesChangedEvent>.Raise(new PlayerDashChargesChangedEvent { Current = _charges, Max = MaxCharges });

        private void OnLunge(Vector2 dir, float distance, float duration)
        {
            if (duration <= 0f) return;
            _lungeVelocity = dir * (distance / duration);
            _lungeTimeLeft = duration;
        }

        private void OnDamaged(DamageInfo info, DamageResult result)
        {
            if (!result.Applied || result.Killed) return;
            if (_weapon != null) _weapon.CancelAttack();
            _lungeTimeLeft = 0f;
            _fsm.TryEnter(PlayerState.Hurt);
            if (info.Knockback <= 0f && _knockback != null && _config.HurtKnockbackDistance > 0f)
            {
                float force = KnockbackReceiver.DistanceToForce(_config.HurtKnockbackDistance, _config.HurtKnockbackDuration);
                _knockback.Apply(info.Direction, force, _config.HurtKnockbackDuration);
            }
        }

        private void OnDied()
        {
            if (_weapon != null) _weapon.CancelAttack();
            _fsm.TryEnter(PlayerState.Dead);
            if (_knockback == null || !_knockback.IsKnockedBack) _body.linearVelocity = Vector2.zero;
        }

        private void FixedUpdate()
        {
            switch (_fsm.State)
            {
                case PlayerState.Dead: return;
                case PlayerState.Hurt:
                    if (_knockback == null || !_knockback.IsKnockedBack) _body.linearVelocity = Vector2.zero;
                    return;
                case PlayerState.Dash:
                    _body.linearVelocity = _dashDir * _dashSpeed;
                    return;
            }
            if (_knockback != null && _knockback.IsKnockedBack) return;

            if (_lungeTimeLeft > 0f && _fsm.State == PlayerState.Attack)
            {
                _body.linearVelocity = _lungeVelocity;
                return;
            }

            float speed = _moveSpeed * (_fsm.State == PlayerState.Attack ? _config.AttackMoveMultiplier : 1f);
            Vector2 target = _moveInput * speed;
            bool accelerating = target.sqrMagnitude > MoveInputEpsilon;
            float time = accelerating ? _config.AccelerationTime : _config.DecelerationTime;
            float rate = time > 0f ? _moveSpeed / time : float.MaxValue;
            _body.linearVelocity = Vector2.MoveTowards(_body.linearVelocity, target, rate * Time.fixedDeltaTime);
        }
    }
}
