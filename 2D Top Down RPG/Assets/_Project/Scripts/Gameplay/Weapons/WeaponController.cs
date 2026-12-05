using System;
using EmberWick.Roguelite.Core;
using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>
    /// Child of the player. Rotates a pivot toward the aim, drives the weapon behaviour, opens the Hitbox for the active
    /// window, sweeps the held sprite and spawns pooled VFX. No animation events are used.
    /// </summary>
    public sealed class WeaponController : MonoBehaviour, IProjectileHitListener
    {
        private const float DefaultCritChance = 0.05f;
        private const float DefaultCritMultiplier = 1.75f;
        private const float FlipAngleMin = 90f;
        private const float FlipAngleMax = 270f;
        private const float FullCircle = 360f;
        private const int BlastQueueCapacity = 4;
        private const int OverlapBuffer = 32;
        private static readonly Func<float> ZeroRoll = () => 0f;

        [SerializeField] private WeaponDefinition _startingWeapon;
        [SerializeField] private GameObject _owner;
        [SerializeField] private Team _team = Team.Player;
        [Tooltip("Rotates toward the aim; the held sprite is its child.")]
        [SerializeField] private Transform _pivot;
        [SerializeField] private SpriteRenderer _heldRenderer;
        [Tooltip("Non-rotating child with Hitbox on the PlayerHitbox layer.")]
        [SerializeField] private Hitbox _hitbox;
        [SerializeField] private Transform _vfxParent;

        private WeaponDefinition _weapon;
        private IWeaponBehaviour _behaviour;
        private IPoolService _pool;
        private Vector2 _aim = Vector2.right;
        private Vector2 _attackAim = Vector2.right;
        private float _swingStartAngle, _swingEndAngle;
        private bool _swingFlip;
        private float _damageStat = 1f;
        private float _critChance = DefaultCritChance;
        private float _critMultiplier = DefaultCritMultiplier;
        private Func<float> _critRoll;
        private float _attackSpeedStat = 1f;
        private float _nextAttackMultiplier = 1f;
        private bool _nextAttackForceCrit;
        private IRangedWeaponBehaviour _ranged;
        private IInputService _input;
        private readonly DelayedBlastQueue _blasts = new DelayedBlastQueue(BlastQueueCapacity);
        private readonly Collider2D[] _blastOverlaps = new Collider2D[OverlapBuffer];
        private readonly IDamageable[] _blastTargets = new IDamageable[OverlapBuffer];
        private ContactFilter2D _blastFilter;
        private bool _glowApplied;
        private System.Random _fallbackRng;
        private Func<float> _fallbackRoll;

        public bool IsBusy => _behaviour != null && _behaviour.IsBusy;
        public WeaponDefinition Weapon => _weapon;
        public Func<float> CritRoll { get => _critRoll; set => _critRoll = value; }
        /// <summary>True while a bow is being charged.</summary>
        public bool IsCharging => _ranged != null && _ranged.IsCharging;
        public float ChargeFraction => _ranged != null ? _ranged.ChargeFraction : 0f;
        /// <summary>Movement multiplier requested by the weapon (bow charge slow). Owner may apply it.</summary>
        public float MoveSpeedMultiplier => IsCharging && _weapon != null ? _weapon.Ranged.ChargeMoveMultiplier : 1f;
        /// <summary>Raised after Equip (boons re-push damage stats).</summary>
        public event Action<WeaponDefinition> Equipped;

        /// <summary>Next attack deals extra damage and/or is a guaranteed critical (stealth opener, Fate Dice).</summary>
        public void QueueNextAttackBonus(float damageMultiplier, bool guaranteedCrit)
        {
            _nextAttackMultiplier = Mathf.Max(_nextAttackMultiplier, damageMultiplier);
            _nextAttackForceCrit |= guaranteedCrit;
        }

        /// <summary>Asks the owner to push itself: direction, distance, duration.</summary>
        public event Action<Vector2, float, float> LungeRequested;
        /// <summary>Raised when an attack's damage window hit a target.</summary>
        public event Action<IDamageable, DamageResult> Hit;

        private void Awake()
        {
            if (_owner == null) _owner = transform.root.gameObject;
            _fallbackRng = new System.Random();
            _fallbackRoll = FallbackRoll;
            _blastFilter = new ContactFilter2D { useTriggers = true, useLayerMask = true, layerMask = GameLayers.Mask(GameLayers.EnemyHurtbox) };
            if (_startingWeapon != null) Equip(_startingWeapon);
        }

        private void OnEnable()
        {
            if (_hitbox != null) _hitbox.OnHit += OnHitboxHit;
            Services.TryGet(out _pool);
            Services.TryGet(out _input);
        }

        private void OnDisable()
        {
            if (_hitbox != null) _hitbox.OnHit -= OnHitboxHit;
            CancelAttack();
        }

        public void Equip(WeaponDefinition weapon)
        {
            CancelAttack();
            if (_behaviour != null) _behaviour.PhaseEntered -= OnPhaseEntered;
            _weapon = weapon;
            _swingFlip = false;
            _ranged = null;
            _glowApplied = false;
            if (_heldRenderer != null) _heldRenderer.color = Color.white;
            if (_heldRenderer != null) _heldRenderer.sprite = weapon != null ? weapon.HeldSprite : null;
            if (weapon == null) { _behaviour = null; return; }
            switch (weapon.Behaviour)
            {
                case WeaponBehaviourKind.Bow:
                    _behaviour = new BowBehaviour(weapon.Combo[0], weapon.Special, weapon.Ranged.ChargeTime, weapon.Ranged.ChargeHold, weapon.Ranged.MinChargeFraction);
                    break;
                case WeaponBehaviourKind.Staff:
                    _behaviour = new StaffBehaviour(weapon.Combo[0], weapon.Special, weapon.SpecialCooldown);
                    break;
                default:
                    _behaviour = new SwordBehaviour(weapon.Combo, weapon.Special, weapon.ComboResetTime, weapon.SpecialCooldown);
                    break;
            }
            _ranged = _behaviour as IRangedWeaponBehaviour;
            _behaviour.AttackSpeed = _attackSpeedStat;
            _behaviour.PhaseEntered += OnPhaseEntered;
            Equipped?.Invoke(weapon);
        }

        /// <summary>Pushes player stats into attack damage and speed.</summary>
        public void SetStats(float damageStat, float attackSpeed, float critChance, float critMultiplier)
        {
            _damageStat = damageStat;
            _critChance = critChance;
            _critMultiplier = critMultiplier;
            _attackSpeedStat = attackSpeed;
            if (_behaviour != null) _behaviour.AttackSpeed = attackSpeed;
        }

        public void SetAim(Vector2 dir)
        {
            if (dir.sqrMagnitude > 0.0001f) _aim = dir.normalized;
        }

        public bool TryPrimary() => _behaviour != null && _behaviour.TryPrimary(Time.time);
        public bool TrySecondary() => _behaviour != null && _behaviour.TrySecondary(Time.time);
        public bool CanCancelIntoDash => _behaviour == null || _behaviour.CanCancelIntoDash(Time.time);

        /// <summary>Aborts the current attack (dash cancel, hurt, death).</summary>
        public void CancelAttack()
        {
            if (_hitbox != null) _hitbox.Deactivate();
            _behaviour?.Cancel();
        }

        private void Update()
        {
            float now = Time.time;
            TickBlasts(now);
            if (_behaviour == null) return;
            if (_ranged != null) _ranged.SetSecondaryHeld(_input != null && _input.SecondaryHeld);
            _behaviour.Tick(now);
            UpdatePivot(now);
            UpdateChargeGlow();
        }

        private void UpdatePivot(float now)
        {
            if (_pivot == null) return;
            float angle;
            if (_ranged != null) angle = Mathf.Atan2(_aim.y, _aim.x) * Mathf.Rad2Deg;
            else switch (_behaviour.Phase)
            {
                case WeaponPhase.Windup: angle = _swingStartAngle; break;
                case WeaponPhase.Active:
                    float length = _behaviour.PhaseEndTime - _behaviour.PhaseStartTime;
                    float t = length > 0f ? Mathf.Clamp01((now - _behaviour.PhaseStartTime) / length) : 1f;
                    float eased = 1f - (1f - t) * (1f - t) * (1f - t);
                    angle = Mathf.LerpUnclamped(_swingStartAngle, _swingEndAngle, eased);
                    break;
                case WeaponPhase.Recovery: angle = _swingEndAngle; break;
                default: angle = Mathf.Atan2(_aim.y, _aim.x) * Mathf.Rad2Deg; break;
            }
            _pivot.localRotation = Quaternion.Euler(0f, 0f, angle);
            if (_heldRenderer != null)
            {
                float norm = Mathf.Repeat(angle, FullCircle);
                bool upsideDown = norm > FlipAngleMin && norm < FlipAngleMax;
                _heldRenderer.flipY = upsideDown ^ (_swingFlip && _behaviour.IsBusy);
            }
        }

        private void OnPhaseEntered(WeaponPhaseEvent e)
        {
            switch (e.Phase)
            {
                case WeaponPhase.Windup: BeginWindup(e); break;
                case WeaponPhase.Active: BeginActive(e); break;
                case WeaponPhase.Idle: if (_hitbox != null) _hitbox.Deactivate(); break;
                case WeaponPhase.Recovery: if (_hitbox != null) _hitbox.Deactivate(); break;
            }
        }

        private void BeginWindup(WeaponPhaseEvent e)
        {
            _attackAim = _aim;
            float aimAngle = Mathf.Atan2(_attackAim.y, _attackAim.x) * Mathf.Rad2Deg;
            float half = e.Attack.SwingArcDegrees * 0.5f;
            // Alternate the sweep direction every hit (right-to-left, then left-to-right).
            float sign = (e.ComboIndex & 1) == 0 ? 1f : -1f;
            _swingStartAngle = aimAngle + sign * half;
            _swingEndAngle = aimAngle - sign * half;
            _swingFlip = sign < 0f;
        }

        private void BeginActive(WeaponPhaseEvent e)
        {
            if (_ranged != null) { FireRanged(e); return; }
            AttackDefinition atk = e.Attack;
            float duration = _behaviour.PhaseEndTime - _behaviour.PhaseStartTime;
            DamageFlags flags = atk.IsHeavy ? DamageFlags.Heavy : DamageFlags.None;
            if (!e.IsSpecial && atk.IsHeavy) flags |= DamageFlags.Finisher;
            ConsumeNextAttack(out float bonusMult, out bool forceCrit);
            Func<float> roll = forceCrit ? ZeroRoll : (_critRoll ?? _fallbackRoll);
            float knockbackForce = KnockbackReceiver.DistanceToForce(atk.Knockback, KnockbackReceiver.DefaultDuration);
            DamageInfo template = DamageCalculator.Build(_weapon.BaseDamage, atk.DamageMultiplier, _damageStat * bonusMult,
                _critChance, _critMultiplier, roll, _team, _owner, knockbackForce, atk.HitstopScale, flags);
            if (_hitbox != null)
                _hitbox.Activate(in template, duration, _attackAim, atk.HitboxRadius, atk.ArcAngle, atk.HitboxOffset);

            if (atk.LungeDistance > 0f) LungeRequested?.Invoke(_attackAim, atk.LungeDistance, duration);

            EventBus<AttackPerformedEvent>.Raise(new AttackPerformedEvent
            {
                Attacker = _owner, Team = _team, ComboIndex = e.ComboIndex, Heavy = atk.IsHeavy,
                Direction = _attackAim, Position = transform.position
            });
            SpawnSlashVfx(e);
        }

        private void SpawnSlashVfx(WeaponPhaseEvent e)
        {
            Component prefab = _weapon.SlashVfxPrefab;
            if (_pool == null) Services.TryGet(out _pool);
            if (prefab == null || _pool == null) return;
            float angle = Mathf.Atan2(_attackAim.y, _attackAim.x) * Mathf.Rad2Deg;
            Component fx = _pool.Spawn(prefab, transform.position, Quaternion.Euler(0f, 0f, angle), _vfxParent);
            float flip = (e.ComboIndex & 1) == 0 ? 1f : -1f;
            fx.transform.localScale = new Vector3(1f, flip, 1f);
            _pool.Despawn(fx, _weapon.VfxLifetime);
        }

        private void OnHitboxHit(IDamageable target, DamageResult result)
        {
            Hit?.Invoke(target, result);
            Component prefab = _weapon != null ? _weapon.HitVfxPrefab : null;
            if (_pool == null) Services.TryGet(out _pool);
            if (prefab == null || _pool == null || target.Transform == null) return;
            Component fx = _pool.Spawn(prefab, target.Transform.position, Quaternion.identity, _vfxParent);
            _pool.Despawn(fx, _weapon.VfxLifetime);
        }

        private void ConsumeNextAttack(out float multiplier, out bool forceCrit)
        {
            multiplier = _nextAttackMultiplier;
            forceCrit = _nextAttackForceCrit;
            _nextAttackMultiplier = 1f;
            _nextAttackForceCrit = false;
        }

        // ------------------------------------------------------------------ ranged weapons

        private void FireRanged(WeaponPhaseEvent e)
        {
            ShotRequest shot = _ranged.PendingShot;
            AttackDefinition atk = shot.Attack ?? e.Attack;
            RangedWeaponStats stats = _weapon.Ranged;
            Vector2 dir = _aim;
            ConsumeNextAttack(out float bonusMult, out bool forceCrit);
            Func<float> roll = forceCrit ? ZeroRoll : (_critRoll ?? _fallbackRoll);
            DamageFlags flags = DamageFlags.Projectile | (shot.Kind == ShotKind.Charged ? DamageFlags.Heavy : DamageFlags.None);
            float knockbackForce = KnockbackReceiver.DistanceToForce(atk.Knockback, KnockbackReceiver.DefaultDuration);
            DamageInfo template = DamageCalculator.Build(_weapon.BaseDamage, shot.DamageMultiplier, _damageStat * bonusMult,
                _critChance, _critMultiplier, roll, _team, _owner, knockbackForce, atk.HitstopScale, flags);
            if (_pool == null) Services.TryGet(out _pool);
            Vector2 origin = (_pivot != null ? (Vector2)_pivot.position : (Vector2)transform.position) + dir * stats.MuzzleOffset;

            if (shot.Kind == ShotKind.Blast) ScheduleBlast(in template, origin + dir * (stats.BlastCastDistance - stats.MuzzleOffset), stats);
            else SpawnProjectile(in template, shot, stats, origin, dir);

            EventBus<AttackPerformedEvent>.Raise(new AttackPerformedEvent
            {
                Attacker = _owner, Team = _team, ComboIndex = shot.Kind == ShotKind.Primary ? 0 : -1,
                Heavy = shot.Kind != ShotKind.Primary, Direction = dir, Position = transform.position
            });
        }

        private void SpawnProjectile(in DamageInfo template, ShotRequest shot, RangedWeaponStats stats, Vector2 origin, Vector2 dir)
        {
            bool charged = shot.Kind == ShotKind.Charged;
            PlayerProjectile prefab = charged ? _weapon.ChargedProjectilePrefab : _weapon.ProjectilePrefab;
            if (prefab == null || _pool == null) return;
            float speed = charged ? stats.ChargedSpeed : stats.ProjectileSpeed;
            float range = charged ? stats.ChargedRange : stats.ProjectileRange;
            PlayerProjectile projectile = _pool.Spawn(prefab, origin, Quaternion.identity);
            projectile.Fire(in template, dir, speed, range / Mathf.Max(0.01f, speed),
                charged ? stats.ChargedMaxHits : stats.PrimaryMaxHits, charged ? 0 : stats.PrimaryBounces, charged, this);
        }

        private void ScheduleBlast(in DamageInfo template, Vector2 center, RangedWeaponStats stats)
        {
            var blast = new PendingBlast { Position = center, DueTime = Time.time + stats.BlastDelay, Radius = stats.BlastRadius, Template = template };
            _blasts.Schedule(in blast);
            if (_pool != null && _weapon.TelegraphPrefab != null)
            {
                TelegraphView ring = _pool.Spawn(_weapon.TelegraphPrefab, center, Quaternion.identity);
                ring.ShowRing(center, stats.BlastRadius, stats.BlastDelay, stats.TelegraphColor);
            }
        }

        private void TickBlasts(float now)
        {
            while (_blasts.TryPopDue(now, out PendingBlast blast)) Explode(in blast);
        }

        private void Explode(in PendingBlast blast)
        {
            if (_pool == null) Services.TryGet(out _pool);
            if (_pool != null && _weapon != null && _weapon.BlastVfxPrefab != null)
                _pool.Spawn(_weapon.BlastVfxPrefab, blast.Position, Quaternion.identity);
            int count = Physics2D.OverlapCircle(blast.Position, blast.Radius, _blastFilter, _blastOverlaps);
            int targets = 0;
            for (int i = 0; i < count; i++)
            {
                Collider2D col = _blastOverlaps[i];
                _blastOverlaps[i] = null;
                if (col == null || !col.TryGetComponent(out Hurtbox hurtbox)) continue;
                IDamageable target = hurtbox.Damageable;
                if (target == null || !target.CanReceiveDamage) continue;
                bool seen = false;
                for (int k = 0; k < targets; k++) if (ReferenceEquals(_blastTargets[k], target)) { seen = true; break; }
                if (seen) continue;
                _blastTargets[targets++] = target;
                DamageInfo info = blast.Template;
                Vector2 to = (Vector2)target.Transform.position - blast.Position;
                info.Direction = to.sqrMagnitude > 0.0001f ? to.normalized : Vector2.up;
                info.HitPoint = target.Transform.position;
                DamageResult result = hurtbox.ReceiveHit(in info);
                if (result.Applied) Hit?.Invoke(target, result);
            }
            for (int k = 0; k < targets; k++) _blastTargets[k] = null;
        }

        private void UpdateChargeGlow()
        {
            if (_heldRenderer == null || _ranged == null) return;
            if (_ranged.IsFullyCharged)
            {
                float t = Mathf.PingPong(Time.time * _weapon.Ranged.ChargeGlowSpeed, 1f);
                _heldRenderer.color = Color.Lerp(Color.white, _weapon.Ranged.ChargeGlowColor, t);
                _glowApplied = true;
            }
            else if (_glowApplied)
            {
                _heldRenderer.color = Color.white;
                _glowApplied = false;
            }
        }

        void IProjectileHitListener.OnProjectileHit(IDamageable target, DamageResult result) => Hit?.Invoke(target, result);

        private float FallbackRoll() => (float)_fallbackRng.NextDouble();
    }
}
