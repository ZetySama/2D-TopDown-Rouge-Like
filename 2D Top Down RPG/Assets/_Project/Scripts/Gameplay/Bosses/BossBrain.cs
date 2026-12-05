using System;
using System.Collections.Generic;
using EmberWick.Roguelite.Core;
using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    public enum BossState { Inactive, Intro, Reposition, Telegraph, Attack, Recover, Transition, Stunned, Dead }

    /// <summary>
    /// Boss FSM (independent of EnemyBrain): Intro, Reposition, Telegraph, Attack, Recover, plus Transition (phase change),
    /// Stunned and Dead. Attacks are IBossAttack components picked by weight from the current phase pool; every attack is
    /// telegraphed. Phase logic lives in BossPhaseTracker, selection in BossAttackSelector.
    /// Movement is computed in Update and written in FixedUpdate. The boss is immune to knockback and freeze / stun.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(Health))]
    [RequireComponent(typeof(TelegraphEmitter))]
    public sealed class BossBrain : MonoBehaviour, IPoolable
    {
        private const float MinDirectionSqr = 0.0001f;
        private const int AttackKindCount = 8;
        private const int PoolCapacity = 8;

        private static readonly int IdleHash = Animator.StringToHash("idle");
        private static readonly int TelegraphHash = Animator.StringToHash("telegraph");
        private static readonly int AttackHash = Animator.StringToHash("attack");
        private static readonly int HurtHash = Animator.StringToHash("hurt");
        private static readonly int DeathHash = Animator.StringToHash("death");

        [SerializeField] private BossDefinition _definition;
        [SerializeField] private Rigidbody2D _body;
        [SerializeField] private Health _health;
        [SerializeField] private TelegraphEmitter _telegraph;
        [SerializeField] private Animator _animator;
        [SerializeField] private SpriteRenderer _sprite;
        [SerializeField] private SpriteFlash _flash;
        [SerializeField] private bool _artFacesRight = true;
        [SerializeField, Min(0f)] private float _damageMultiplier = 1f;
        [SerializeField] private Color _transitionFlashColor = new Color(1f, 0.6f, 0.2f, 1f);
        [SerializeField, Min(0.01f)] private float _transitionFlashSeconds = 0.5f;

        private readonly BossPhaseTracker _tracker = new BossPhaseTracker();
        private readonly BossAttackSelector _selector = new BossAttackSelector();
        private readonly IBossAttack[] _attacksByKind = new IBossAttack[AttackKindCount];
        private readonly List<float> _weights = new List<float>(PoolCapacity);
        private readonly List<IBossAttack> _pool = new List<IBossAttack>(PoolCapacity);
        private readonly bool[] _hasState = new bool[5];

        private BossState _state = BossState.Inactive;
        private IBossAttack _current;
        private IBossAttack[] _allAttacks = Array.Empty<IBossAttack>();
        private StatusEffectHost _status;
        private DialoguePlayer _dialogue;
        private BossArena _arena;
        private Transform _target;
        private Vector2 _desiredVelocity;
        private Vector2 _attackVelocity;
        private float _stateTime;
        private float _stateDuration;
        private int _lastPoolIndex = -1;
        private int _poolPhase = -1;
        private bool _facingRight = true;
        private bool _applyingBonus;
        private bool _playerDead;
        private bool _statesChecked;

        public BossDefinition Definition => _definition;
        public BossState State => _state;
        public int Phase => _tracker.Phase;
        public bool IsDead => _state == BossState.Dead;
        public bool IsStunned => _state == BossState.Stunned;
        public Health Health => _health;
        public TelegraphEmitter Telegraph => _telegraph;
        public Rigidbody2D Body => _body;
        public Transform SummonParent { get; private set; }
        public DialoguePlayer Dialogue => _dialogue;
        public SpriteRenderer Sprite => _sprite;
        public bool FacingRight => _facingRight;
        public Vector2 Position => _body != null ? _body.position : (Vector2)transform.position;
        public bool HasTarget => _target != null;
        public Vector2 TargetPosition => _target != null ? (Vector2)_target.position : Position;
        /// <summary>Telegraph time multiplier of the current phase.</summary>
        public float TelegraphScale => _definition != null && _definition.PhaseCount > 0 ? _definition.GetPhase(_tracker.Phase).TelegraphScale : 1f;

        public event Action<BossState, BossState> StateChanged;
        /// <summary>Raised on a phase change: new phase index, previous phase index.</summary>
        public event Action<int, int> PhaseChanged;

        private void Awake()
        {
            if (_body == null) _body = GetComponent<Rigidbody2D>();
            if (_health == null) _health = GetComponent<Health>();
            if (_telegraph == null) _telegraph = GetComponent<TelegraphEmitter>();
            if (_animator == null) _animator = GetComponentInChildren<Animator>(true);
            if (_sprite == null) _sprite = GetComponentInChildren<SpriteRenderer>(true);
            if (_flash == null) _flash = GetComponentInChildren<SpriteFlash>(true);
            _status = GetComponent<StatusEffectHost>();

            _allAttacks = GetComponents<IBossAttack>();
            for (int i = 0; i < _allAttacks.Length; i++)
            {
                _allAttacks[i].Initialize(this);
                int index = (int)_allAttacks[i].Kind;
                if (index >= 0 && index < AttackKindCount) _attacksByKind[index] = _allAttacks[i];
            }
        }

        private void OnEnable()
        {
            _health.Damaged += OnHealthDamaged;
            _health.Died += OnHealthDied;
            EventBus<DamageAppliedEvent>.Subscribe(OnDamageApplied);
            EventBus<PlayerSpawnedEvent>.Subscribe(OnPlayerSpawned);
            EventBus<PlayerDiedEvent>.Subscribe(OnPlayerDied);
        }

        private void OnDisable()
        {
            _health.Damaged -= OnHealthDamaged;
            _health.Died -= OnHealthDied;
            EventBus<DamageAppliedEvent>.Unsubscribe(OnDamageApplied);
            EventBus<PlayerSpawnedEvent>.Unsubscribe(OnPlayerSpawned);
            EventBus<PlayerDiedEvent>.Unsubscribe(OnPlayerDied);
            CancelCurrent();
        }

        public void OnSpawned()
        {
            _state = BossState.Inactive;
            _desiredVelocity = Vector2.zero;
            _attackVelocity = Vector2.zero;
            _current = null;
            _lastPoolIndex = -1;
            _poolPhase = -1;
        }

        public void OnDespawned()
        {
            CancelCurrent();
            _desiredVelocity = Vector2.zero;
            if (_body != null) _body.linearVelocity = Vector2.zero;
        }

        /// <summary>Configures the boss for a fresh encounter (full HP, phase 0, Intro state) and wires encounter-level helpers.</summary>
        public void Prepare(BossDefinition definition, DialoguePlayer dialogue, BossArena arena, Transform summonParent)
        {
            _definition = definition;
            _dialogue = dialogue;
            _arena = arena;
            SummonParent = summonParent;
            _health.Configure(definition.MaxHealth, 0f);
            _tracker.Configure(definition.PhaseThresholds);
            _lastPoolIndex = -1;
            _poolPhase = -1;
            _attackVelocity = Vector2.zero;
            _desiredVelocity = Vector2.zero;
            _playerDead = false;
            if (Services.TryGet(out IPlayerTarget provider)) _target = provider.Player;
            SetState(BossState.Intro);
        }

        /// <summary>Ends the intro: the boss starts moving and attacking.</summary>
        public void BeginFight()
        {
            if (_state != BossState.Intro) return;
            EnterReposition();
        }

        public void SetAttackVelocity(Vector2 velocity) => _attackVelocity = velocity;

        public void SetFacing(float x)
        {
            if (x > MinDirectionSqr) _facingRight = true;
            else if (x < -MinDirectionSqr) _facingRight = false;
        }

        public Vector2 DirectionToTarget()
        {
            Vector2 to = TargetPosition - Position;
            return to.sqrMagnitude > MinDirectionSqr ? to.normalized : (_facingRight ? Vector2.right : Vector2.left);
        }

        /// <summary>Builds a boss DamageInfo. Knockback is a distance in units.</summary>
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

        /// <summary>Interrupts the current attack and leaves the boss helpless (and taking bonus damage) for a while.</summary>
        public void Stun(float seconds)
        {
            if (_state == BossState.Dead || _state == BossState.Transition) return;
            CancelCurrent();
            _stateDuration = seconds;
            SetState(BossState.Stunned);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (_target == null && !_playerDead && _state != BossState.Inactive && Services.TryGet(out IPlayerTarget provider)) _target = provider.Player;

            switch (_state)
            {
                case BossState.Reposition: TickReposition(dt); break;
                case BossState.Telegraph:
                    _desiredVelocity = Vector2.zero;
                    _stateTime += dt;
                    FaceTarget();
                    _current?.TickTelegraph(dt, Normalized());
                    if (_stateTime >= _stateDuration) EnterAttack();
                    break;
                case BossState.Attack:
                    _desiredVelocity = _attackVelocity;
                    _stateTime += dt;
                    if (_current == null || _current.TickAttack(dt))
                    {
                        if (_state == BossState.Attack) EnterRecover();
                    }
                    break;
                case BossState.Recover:
                case BossState.Transition:
                case BossState.Stunned:
                    _desiredVelocity = Vector2.zero;
                    _stateTime += dt;
                    if (_stateTime >= _stateDuration) EnterReposition();
                    break;
                default:
                    _desiredVelocity = Vector2.zero;
                    break;
            }
        }

        private void FixedUpdate()
        {
            if (_body == null) return;
            float speed = _status != null ? _status.SpeedMultiplier : 1f;
            _body.linearVelocity = _desiredVelocity * speed;
        }

        private void LateUpdate()
        {
            if (_sprite != null) _sprite.flipX = _artFacesRight ? !_facingRight : _facingRight;
        }

        private float Normalized() => _stateDuration <= 0f ? 1f : Mathf.Min(1f, _stateTime / _stateDuration);

        private void FaceTarget()
        {
            if (_target != null) SetFacing(_target.position.x - Position.x);
        }

        private void TickReposition(float dt)
        {
            BossPhaseData phase = _definition.GetPhase(_tracker.Phase);
            _stateTime += dt;
            Vector2 move = Vector2.zero;
            if (_target != null)
            {
                Vector2 to = (Vector2)_target.position - Position;
                float distance = to.magnitude;
                SetFacing(to.x);
                if (distance > phase.PreferredRange && distance > MinDirectionSqr) move = to / distance * phase.MoveSpeed;
            }
            _desiredVelocity = move;
            if (_stateTime >= _stateDuration && _target != null) EnterTelegraph();
        }

        private void EnterReposition()
        {
            _current = null;
            _stateDuration = _definition.GetPhase(_tracker.Phase).IdleTime;
            SetState(BossState.Reposition);
        }

        private void EnterTelegraph()
        {
            BuildPool();
            int pick = _selector.Pick(EnemyRandom.Get(), _weights, _lastPoolIndex);
            if (pick < 0) { _stateDuration = _definition.GetPhase(_tracker.Phase).IdleTime; _stateTime = 0f; return; }
            _lastPoolIndex = pick;
            _current = _pool[pick];
            _stateDuration = _current.TelegraphTime * TelegraphScale;
            SetState(BossState.Telegraph);
            BossFx.PlaySfx(SfxId.EnemyTelegraph, transform.position);
            _current.BeginTelegraph(_stateDuration);
        }

        private void EnterAttack()
        {
            _stateDuration = float.MaxValue;
            SetState(BossState.Attack);
            BossFx.PlaySfx(SfxId.EnemyAttack, transform.position);
            EventBus<AttackPerformedEvent>.Raise(new AttackPerformedEvent
            {
                Attacker = gameObject, Team = Team.Enemy, Heavy = true,
                Direction = _facingRight ? Vector2.right : Vector2.left, Position = transform.position
            });
            _current?.BeginAttack();
        }

        private void EnterRecover()
        {
            _stateDuration = _current != null ? _current.RecoverTime : 0f;
            SetState(BossState.Recover);
        }

        private void EnterTransition(int phase, int previous)
        {
            CancelCurrent();
            _stateDuration = _definition.TransitionDuration;
            SetState(BossState.Transition);
            _health.SetInvulnerable(_stateDuration);
            if (_flash != null) _flash.Flash(_transitionFlashColor, _transitionFlashSeconds);
            BossFx.Shake(_definition.TransitionShake, Vector2.down);
            _arena?.ApplyPhase(phase);
            PlayPhaseDialogue(phase);
            PhaseChanged?.Invoke(phase, previous);
        }

        private void PlayPhaseDialogue(int phase)
        {
            if (_dialogue == null) return;
            DialogueContext ctx = BossEncounterMemory.CreateContext(_definition.Id);
            DialogueDefinition dialogue = DialogueConditions.Select(_definition.GetPhase(phase).TransitionDialogues, in ctx);
            if (dialogue != null) _dialogue.Play(dialogue, false);
        }

        /// <summary>Rebuilds the weight / attack lists when the phase changed. Only attacks present on the prefab are selectable.</summary>
        private void BuildPool()
        {
            if (_poolPhase == _tracker.Phase) return;
            _poolPhase = _tracker.Phase;
            _lastPoolIndex = -1;
            _weights.Clear();
            _pool.Clear();
            BossAttackEntry[] entries = _definition.GetPhase(_poolPhase).Attacks;
            if (entries == null) return;
            for (int i = 0; i < entries.Length; i++)
            {
                int kind = (int)entries[i].Attack;
                IBossAttack attack = kind >= 0 && kind < AttackKindCount ? _attacksByKind[kind] : null;
                if (attack == null) continue;
                _pool.Add(attack);
                _weights.Add(entries[i].Weight);
            }
        }

        private void CancelCurrent()
        {
            _attackVelocity = Vector2.zero;
            if (_current != null) _current.Cancel();
            if (_telegraph != null) _telegraph.CancelAll();
        }

        private void SetState(BossState next)
        {
            BossState previous = _state;
            _state = next;
            _stateTime = 0f;
            if (next != BossState.Attack) _attackVelocity = Vector2.zero;
            PlayAnimation(next);
            StateChanged?.Invoke(previous, next);
        }

        private void PlayAnimation(BossState state)
        {
            if (_animator == null) return;
            if (!_statesChecked)
            {
                _hasState[0] = _animator.HasState(0, IdleHash);
                _hasState[1] = _animator.HasState(0, TelegraphHash);
                _hasState[2] = _animator.HasState(0, AttackHash);
                _hasState[3] = _animator.HasState(0, HurtHash);
                _hasState[4] = _animator.HasState(0, DeathHash);
                _statesChecked = true;
            }
            int index;
            int hash;
            switch (state)
            {
                case BossState.Telegraph: index = 1; hash = TelegraphHash; break;
                case BossState.Attack: index = 2; hash = AttackHash; break;
                case BossState.Stunned: index = 3; hash = HurtHash; break;
                case BossState.Dead: index = 4; hash = DeathHash; break;
                default: index = 0; hash = IdleHash; break;
            }
            if (_hasState[index]) _animator.CrossFadeInFixedTime(hash, 0f);
        }

        private void OnHealthDamaged(DamageInfo info, DamageResult result)
        {
            if (!result.Applied || result.Killed || _state == BossState.Dead || _state == BossState.Intro || _state == BossState.Inactive) return;
            if (_tracker.Update(_health.Current / _health.Max, out int previous)) EnterTransition(_tracker.Phase, previous);
        }

        private void OnHealthDied()
        {
            CancelCurrent();
            for (int i = 0; i < _allAttacks.Length; i++) _allAttacks[i].OnBossDied();
            _current = null;
            SetState(BossState.Dead);
        }

        /// <summary>Health has no damage-modifier hook, so the stun bonus is applied as an extra hit (same approach as EnemyBrain).</summary>
        private void OnDamageApplied(DamageAppliedEvent evt)
        {
            if (_applyingBonus || evt.Target != gameObject || !evt.Result.Applied || evt.Result.Killed) return;
            if (_state != BossState.Stunned || _definition == null) return;
            float bonus = evt.Result.FinalAmount * (_definition.StunDamageMultiplier - 1f);
            if (bonus <= 0f) return;
            DamageInfo extra = evt.Info;
            extra.Amount = bonus;
            extra.Knockback = 0f;
            extra.Flags |= DamageFlags.IgnoreInvulnerability;
            _applyingBonus = true;
            _health.ApplyDamage(in extra);
            _applyingBonus = false;
        }

        private void OnPlayerSpawned(PlayerSpawnedEvent evt)
        {
            _playerDead = false;
            _target = evt.Player != null ? evt.Player.transform : null;
        }

        private void OnPlayerDied(PlayerDiedEvent evt)
        {
            _playerDead = true;
            _target = null;
        }
    }
}
