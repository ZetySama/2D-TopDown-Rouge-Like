using System;
using EmberWick.Roguelite.Core;
using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>
    /// Thin MonoBehaviour bridge around EnemyFsm: reads the target, moves the Rigidbody2D, asks the attack token
    /// service for permission, drives the IEnemyAttack through the FSM phases and handles poise breaks.
    /// Movement is computed in Update and written in FixedUpdate (skipped while KnockbackReceiver is active).
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(Health))]
    [RequireComponent(typeof(TelegraphEmitter))]
    public sealed class EnemyBrain : MonoBehaviour, IPoolable
    {
        private const float MinDirectionSqr = 0.0001f;
        private const float ContactHitDuration = 0.1f;
        private const float FullArc = 360f;

        [SerializeField] private EnemyDefinition _definition;
        [SerializeField] private Rigidbody2D _body;
        [SerializeField] private Health _health;
        [SerializeField] private KnockbackReceiver _knockback;
        [SerializeField] private Hitbox _hitbox;
        [SerializeField] private EnemySeparation _separation;
        [SerializeField] private TelegraphEmitter _telegraph;
        [Tooltip("MonoBehaviour implementing IEnemyAttack (LungeAttack, ProjectileAttack, ...). Falls back to GetComponent.")]
        [SerializeField] private MonoBehaviour _attackBehaviour;

        private readonly EnemyFsm _fsm = new EnemyFsm(default);
        private readonly PoiseTracker _poise = new PoiseTracker();
        private IEnemyAttack _attack;
        private AttackTokenService _tokens;
        private StatusEffectHost _status;
        private float _statusSpeed = 1f;
        private Transform _target;
        private Vector3 _baseScale = Vector3.one;
        private Vector2 _desiredVelocity;
        private Vector2 _attackVelocity;
        private float _contactTimer;
        private float _damageMultiplier = 1f;
        private bool _applyingBonus;
        private bool _facingRight = true;

        public EnemyDefinition Definition => _definition;
        public EnemyState State => _fsm.State;
        public bool IsDead => _fsm.State == EnemyState.Dead;
        public bool IsElite { get; private set; }
        public float DamageMultiplier => _damageMultiplier;
        public bool FacingRight => _facingRight;
        public Health Health => _health;
        public Hitbox Hitbox => _hitbox;
        public TelegraphEmitter Telegraph => _telegraph;
        public Rigidbody2D Body => _body;
        public Vector2 Position => _body != null ? _body.position : (Vector2)transform.position;
        public bool HasTarget => _target != null;
        public Vector2 TargetPosition => _target != null ? (Vector2)_target.position : Position;
        /// <summary>The attack component that summoned this enemy (null for wave enemies); lets summoners count their minions.</summary>
        public object Summoner { get; set; }

        public event Action<EnemyState, EnemyState> StateChanged;

        private void Awake()
        {
            if (_body == null) _body = GetComponent<Rigidbody2D>();
            if (_health == null) _health = GetComponent<Health>();
            if (_knockback == null) _knockback = GetComponent<KnockbackReceiver>();
            if (_telegraph == null) _telegraph = GetComponent<TelegraphEmitter>();
            if (_attackBehaviour != null) _attack = _attackBehaviour as IEnemyAttack;
            if (_attack == null) _attack = GetComponent<IEnemyAttack>();
            _status = GetComponent<StatusEffectHost>();
            if (_hitbox != null) _hitbox.Team = Team.Enemy;
            _baseScale = transform.localScale;
            _attack?.Initialize(this);
            _fsm.StateChanged += OnFsmStateChanged;
        }

        private void OnEnable()
        {
            _health.Died += OnHealthDied;
            EventBus<DamageAppliedEvent>.Subscribe(OnDamageApplied);
            EventBus<PlayerSpawnedEvent>.Subscribe(OnPlayerSpawned);
            EventBus<PlayerDiedEvent>.Subscribe(OnPlayerDied);
        }

        private void OnDisable()
        {
            _health.Died -= OnHealthDied;
            EventBus<DamageAppliedEvent>.Unsubscribe(OnDamageApplied);
            EventBus<PlayerSpawnedEvent>.Unsubscribe(OnPlayerSpawned);
            EventBus<PlayerDiedEvent>.Unsubscribe(OnPlayerDied);
            ReleaseToken();
        }

        private void OnDestroy() => _fsm.StateChanged -= OnFsmStateChanged;

        public void OnSpawned() => ApplyDefinition(_definition, false);

        public void OnDespawned()
        {
            ReleaseToken();
            _attack?.Cancel();
            _attack?.ResetState();
            _telegraph?.CancelAll();
            _desiredVelocity = Vector2.zero;
            _attackVelocity = Vector2.zero;
            if (_body != null) _body.linearVelocity = Vector2.zero;
        }

        /// <summary>Applies a definition (and optional elite scaling) after the enemy was taken from the pool.</summary>
        public void Configure(EnemyDefinition definition, bool elite) => ApplyDefinition(definition, elite);

        /// <summary>Overrides the target (tests / scripted encounters). Normally resolved from IPlayerTarget.</summary>
        public void SetTarget(Transform target) => _target = target;

        /// <summary>Makes the enemy hunt the player immediately (wave spawns, getting hit).</summary>
        public void Alert() => _fsm.Alert();

        public void SetAttackVelocity(Vector2 velocity) => _attackVelocity = velocity;

        public void SetFacing(float x)
        {
            if (x > MinDirectionSqr) _facingRight = true;
            else if (x < -MinDirectionSqr) _facingRight = false;
        }

        /// <summary>Builds an enemy DamageInfo scaled by the elite multiplier. Knockback is given as distance in units.</summary>
        public DamageInfo CreateDamage(float baseAmount, float knockbackDistance, Vector2 direction, DamageFlags flags = DamageFlags.None)
        {
            return new DamageInfo
            {
                Amount = baseAmount * _damageMultiplier,
                Element = DamageElement.None,
                Flags = flags,
                Knockback = KnockbackReceiver.DistanceToForce(knockbackDistance, KnockbackReceiver.DefaultDuration),
                Direction = direction,
                HitPoint = Position,
                SourceTeam = Team.Enemy,
                Source = gameObject,
                HitstopScale = 1f
            };
        }

        /// <summary>Instantly kills this enemy (explosion suicide, summoner death).</summary>
        public void Kill()
        {
            if (IsDead || _health.IsDead) return;
            DamageInfo info = new DamageInfo
            {
                Amount = _health.Current,
                Flags = DamageFlags.IgnoreInvulnerability,
                SourceTeam = Team.Neutral,
                Source = gameObject,
                HitPoint = Position,
                Direction = Vector2.zero
            };
            _health.ApplyDamage(in info);
        }

        private void ApplyDefinition(EnemyDefinition def, bool elite)
        {
            _definition = def;
            if (def == null) return;
            IsElite = elite;
            _damageMultiplier = elite ? def.EliteDamageMultiplier : 1f;
            transform.localScale = elite ? _baseScale * def.EliteScaleMultiplier : _baseScale;
            _health.Configure(elite ? def.MaxHealth * def.EliteHealthMultiplier : def.MaxHealth, 0f);
            _poise.Configure(def.Poise, def.PoiseRegenDelay);
            _fsm.Configure(new EnemyFsmConfig
            {
                TelegraphTime = def.TelegraphTime,
                ActiveTime = def.ActiveTime,
                RecoverTime = def.RecoverTime,
                Cooldown = def.AttackCooldown,
                DetectionRange = def.DetectionRange
            });
            _fsm.Reset();
            if (_separation != null) _separation.Configure(def.SeparationRadius, def.SeparationStrength);
            _applyingBonus = false;
            _contactTimer = def.ContactInterval;
            _desiredVelocity = Vector2.zero;
            _attackVelocity = Vector2.zero;
            Summoner = null;
            _attack?.ResetState();
            if (Services.TryGet(out IPlayerTarget provider)) _target = provider.Player;
            Services.TryGet(out _tokens);
        }

        private void Update()
        {
            if (_definition == null) return;
            float dt = Time.deltaTime;
            _statusSpeed = _status != null ? _status.SpeedMultiplier : 1f;
            if (_status != null && (_status.IsFrozen || _status.IsStunned))
            {
                // Frozen / stunned: no thinking, no moving; timers resume when the effect ends.
                _desiredVelocity = Vector2.zero;
                return;
            }
            // A stealthed player is invisible to enemies: they lose the target until stealth ends.
            bool targetVisible = _target != null && !PlayerStealth.Active;
            float distance = targetVisible ? Vector2.Distance(Position, _target.position) : -1f;
            _poise.Tick(dt);
            float attackSpeed = _status != null ? _status.AttackSpeedMultiplier : 1f;
            _fsm.Tick(dt * attackSpeed, distance);

            switch (_fsm.State)
            {
                case EnemyState.Idle:
                    _desiredVelocity = SeparationPush();
                    break;
                case EnemyState.Chase:
                    UpdateChase(distance);
                    TickContact(dt);
                    break;
                case EnemyState.Telegraph:
                    _desiredVelocity = Vector2.zero;
                    FaceTarget();
                    _attack?.TickTelegraph(dt, _fsm.Normalized);
                    break;
                case EnemyState.Attack:
                    _desiredVelocity = _attackVelocity;
                    if (_attack == null || _attack.TickAttack(dt, _fsm.Normalized)) _fsm.FinishAttack();
                    break;
                case EnemyState.Recover:
                    _desiredVelocity = SeparationPush();
                    TickContact(dt);
                    break;
                case EnemyState.Stunned:
                    _desiredVelocity = Vector2.zero;
                    break;
                case EnemyState.Dead:
                    _desiredVelocity = Vector2.zero;
                    _attack?.TickDead(dt);
                    break;
            }
        }

        private void FixedUpdate()
        {
            if (_body == null || (_knockback != null && _knockback.IsKnockedBack)) return;
            _body.linearVelocity = _desiredVelocity * _statusSpeed;
        }

        private void UpdateChase(float distance)
        {
            if (_target == null) { _desiredVelocity = Vector2.zero; return; }
            Vector2 to = (Vector2)_target.position - Position;
            Vector2 dir = distance > MinDirectionSqr ? to / distance : Vector2.zero;
            SetFacing(dir.x);

            Vector2 move = Vector2.zero;
            float retreat = _definition.PreferredRange * _definition.RetreatRangeRatio;
            if (_definition.RetreatRangeRatio > 0f && distance < retreat) move = -dir * _definition.MoveSpeed;
            else if (distance > _definition.PreferredRange) move = dir * _definition.MoveSpeed;
            _desiredVelocity = move + SeparationPush();

            if (_fsm.CanBeginAttack && distance <= _definition.AttackRange && TryAcquireToken())
                _fsm.BeginTelegraph();
        }

        private Vector2 SeparationPush() => _separation != null ? _separation.Push : Vector2.zero;

        private void FaceTarget()
        {
            if (_target != null) SetFacing(_target.position.x - Position.x);
        }

        private void TickContact(float dt)
        {
            if (_definition.ContactDamage <= 0f || _hitbox == null || _hitbox.IsActive) return;
            _contactTimer -= dt;
            if (_contactTimer > 0f) return;
            _contactTimer = _definition.ContactInterval;
            DamageInfo info = CreateDamage(_definition.ContactDamage, 0f, Vector2.zero);
            _hitbox.Activate(in info, ContactHitDuration, Vector2.right, _definition.ContactRadius, FullArc, 0f);
        }

        private bool TryAcquireToken()
        {
            if (_tokens == null && !Services.TryGet(out _tokens)) return true;
            return _tokens.TryAcquire(this);
        }

        private void ReleaseToken() => _tokens?.Release(this);

        private void OnFsmStateChanged(EnemyState from, EnemyState to)
        {
            bool wasAttacking = from == EnemyState.Telegraph || from == EnemyState.Attack;
            if (to != EnemyState.Telegraph && to != EnemyState.Attack) ReleaseToken();
            _attackVelocity = Vector2.zero;

            switch (to)
            {
                case EnemyState.Telegraph:
                    PlaySfx(SfxId.EnemyTelegraph);
                    _attack?.BeginTelegraph(_definition.TelegraphTime);
                    break;
                case EnemyState.Attack:
                    PlaySfx(SfxId.EnemyAttack);
                    EventBus<AttackPerformedEvent>.Raise(new AttackPerformedEvent
                    {
                        Attacker = gameObject, Team = Team.Enemy, Direction = _facingRight ? Vector2.right : Vector2.left, Position = transform.position
                    });
                    _attack?.BeginAttack(_definition.ActiveTime);
                    break;
                case EnemyState.Recover:
                    _attack?.BeginRecover();
                    break;
                case EnemyState.Stunned:
                    if (wasAttacking) _attack?.Cancel();
                    _telegraph?.CancelAll();
                    break;
                case EnemyState.Dead:
                    _telegraph?.CancelAll();
                    _attack?.OnOwnerDied();
                    break;
            }
            if (_fsm.State == to) StateChanged?.Invoke(from, to);
        }

        private void PlaySfx(SfxId id)
        {
            if (Services.TryGet(out IAudioService audio)) audio.PlaySfx(id, transform.position);
        }

        private void OnHealthDied() => _fsm.Die();

        private void OnDamageApplied(DamageAppliedEvent evt)
        {
            if (_applyingBonus || evt.Target != gameObject || !evt.Result.Applied || evt.Result.Killed) return;
            if (_definition == null || IsDead) return;

            if (_fsm.State == EnemyState.Stunned)
            {
                // Health has no damage-modifier hook, so the bonus is applied as an extra hit while stunned.
                float bonus = evt.Result.FinalAmount * _definition.PoiseBreakDamageBonus;
                if (bonus <= 0f) return;
                DamageInfo extra = evt.Info;
                extra.Amount = bonus;
                extra.Knockback = 0f;
                extra.Flags |= DamageFlags.IgnoreInvulnerability;
                _applyingBonus = true;
                _health.ApplyDamage(in extra);
                _applyingBonus = false;
            }
            else if (_poise.Damage(evt.Result.FinalAmount))
            {
                _fsm.Stun(_definition.PoiseBreakStun);
                _poise.Reset();
            }
        }

        private void OnPlayerSpawned(PlayerSpawnedEvent evt) => _target = evt.Player != null ? evt.Player.transform : null;

        private void OnPlayerDied(PlayerDiedEvent evt) => _target = null;
    }
}
