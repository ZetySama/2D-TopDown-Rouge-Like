using EmberWick.Roguelite.Core;
using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>
    /// Child of the player. Q (IInputService.AbilityPressed) uses the equipped ability, runs its timers and cooldown and
    /// raises AbilityCooldownChangedEvent for the HUD radial.
    /// </summary>
    public sealed class AbilityController : MonoBehaviour
    {
        private const int HitBuffer = 32;

        [SerializeField] private AbilityDefinition _startingAbility;
        [SerializeField] private Health _health;
        [SerializeField] private WeaponController _weapon;
        [SerializeField] private PlayerBoonBridge _boons;
        [Tooltip("Renderers faded during Shadow Cloak.")]
        [SerializeField] private SpriteRenderer[] _fadeRenderers;

        private readonly Collider2D[] _overlaps = new Collider2D[HitBuffer];
        private readonly IDamageable[] _seen = new IDamageable[HitBuffer];
        private ContactFilter2D _enemyFilter;
        private IInputService _input;
        private AbilityDefinition _ability;
        private float _cooldownEnd;
        private float _cooldownTotal;
        private float _effectEnd;
        private bool _effectActive;
        private bool _wasReady = true;
        private bool _shieldUsed;
        private float[] _baseAlpha;

        public AbilityDefinition Current => _ability;
        /// <summary>Scales cooldown length (set by PlayerBoonBridge; 0.6 = 40% faster).</summary>
        public float CooldownMultiplier { get; set; } = 1f;
        public bool IsReady => _ability != null && Time.time >= _cooldownEnd;

        private void Awake()
        {
            if (_health == null) _health = GetComponentInParent<Health>();
            if (_weapon == null) _weapon = GetComponentInParent<WeaponController>();
            if (_weapon == null) _weapon = transform.root.GetComponentInChildren<WeaponController>();
            _enemyFilter = new ContactFilter2D { useTriggers = true, useLayerMask = true, layerMask = GameLayers.Mask(GameLayers.EnemyHurtbox) };
            _baseAlpha = new float[_fadeRenderers != null ? _fadeRenderers.Length : 0];
        }

        private void OnEnable()
        {
            if (Services.TryGet(out _input)) _input.AbilityPressed += OnAbilityPressed;
            EventBus<AttackPerformedEvent>.Subscribe(OnAttackPerformed);
            if (_startingAbility != null && _ability == null) Equip(_startingAbility);
        }

        private void OnDisable()
        {
            if (_input != null) _input.AbilityPressed -= OnAbilityPressed;
            _input = null;
            EventBus<AttackPerformedEvent>.Unsubscribe(OnAttackPerformed);
            EndEffect();
        }

        /// <summary>Replaces the carried ability (ready immediately).</summary>
        public void Equip(AbilityDefinition ability)
        {
            EndEffect();
            _ability = ability;
            _cooldownEnd = 0f;
            _wasReady = true;
            EventBus<AbilityEquippedEvent>.Raise(new AbilityEquippedEvent
            {
                Id = ability != null ? ability.Id : null, Icon = ability != null ? ability.Icon : null, HasAbility = ability != null
            });
            RaiseCooldown(0f, ability != null ? ability.Cooldown : 0f);
        }

        private void OnAbilityPressed() => TryActivate();

        public bool TryActivate()
        {
            if (!IsReady || _effectActive) return false;
            float total = _ability.Cooldown * CooldownMultiplier;
            _cooldownTotal = total;
            _cooldownEnd = Time.time + total;
            _wasReady = false;
            Vector3 pos = transform.position;
            if (_ability.ActivateVfx != null && Services.TryGet(out IPoolService pool)) pool.Spawn(_ability.ActivateVfx, pos, Quaternion.identity);
            switch (_ability.Kind)
            {
                case AbilityKind.ShadowCloak: BeginCloak(); break;
                case AbilityKind.WarCry: WarCry(); break;
                case AbilityKind.TimeWarp: TimeWarp(); break;
                case AbilityKind.ShieldShard: BeginShield(); break;
                case AbilityKind.SpiritCall: SpiritCall(); break;
            }
            EventBus<AbilityActivatedEvent>.Raise(new AbilityActivatedEvent { Kind = _ability.Kind, Position = pos });
            return true;
        }

        private void Update()
        {
            float now = Time.time;
            if (_effectActive && now >= _effectEnd) EndEffect();
            if (_ability == null) return;
            if (now < _cooldownEnd) RaiseCooldown(_cooldownEnd - now, _cooldownTotal);
            else if (!_wasReady) { _wasReady = true; RaiseCooldown(0f, _cooldownTotal); }
        }

        private void RaiseCooldown(float remaining, float total) =>
            EventBus<AbilityCooldownChangedEvent>.Raise(new AbilityCooldownChangedEvent { Remaining = remaining, Total = total, Ready = remaining <= 0f });

        // ---------------------------------------------------------------- abilities

        private void BeginCloak()
        {
            _effectActive = true;
            _effectEnd = Time.time + _ability.Duration;
            PlayerStealth.Set(true);
            if (_weapon != null) _weapon.QueueNextAttackBonus(_ability.FirstHitMultiplier, true);
            if (_boons != null) _boons.AddAbilityBuff(StatType.MoveSpeed, ModifierKind.PercentAdd, _ability.SpeedBonus, _ability.Duration);
            for (int i = 0; i < _baseAlpha.Length; i++)
            {
                if (_fadeRenderers[i] == null) continue;
                Color c = _fadeRenderers[i].color;
                _baseAlpha[i] = c.a;
                c.a = _ability.CloakAlpha;
                _fadeRenderers[i].color = c;
            }
        }

        private void OnAttackPerformed(AttackPerformedEvent evt)
        {
            if (_effectActive && _ability != null && _ability.Kind == AbilityKind.ShadowCloak && evt.Attacker == transform.root.gameObject)
                EndEffect();
        }

        private void WarCry()
        {
            int n = GatherEnemies(transform.position, _ability.Radius);
            for (int i = 0; i < n; i++)
            {
                IDamageable target = _seen[i];
                if (_ability.Damage > 0f)
                {
                    DamageInfo info = new DamageInfo
                    {
                        Amount = _ability.Damage, Flags = DamageFlags.DamageOverTime, SourceTeam = Team.Player, Source = gameObject,
                        HitPoint = target.Transform.position
                    };
                    target.ApplyDamage(in info);
                }
                if (!target.Transform.TryGetComponent(out StatusEffectHost host)) continue;
                bool elite = target.Transform.TryGetComponent(out EnemyBrain brain) && brain.IsElite;
                host.ApplyStun(elite ? _ability.Duration * _ability.EliteDurationScale : _ability.Duration);
            }
        }

        private void TimeWarp()
        {
            var hosts = StatusEffectHost.Hosts;
            for (int i = 0; i < hosts.Count; i++)
            {
                StatusEffectHost host = hosts[i];
                if (host.Health != null && host.Health.Team == Team.Enemy && !host.Health.IsDead)
                    host.ApplySlow(_ability.SlowFactor, _ability.Duration);
            }
        }

        private void BeginShield()
        {
            if (_health == null) return;
            _effectActive = true;
            _shieldUsed = false;
            _effectEnd = Time.time + _ability.Duration;
            _health.BlockHit = OnShieldHit;
        }

        private bool OnShieldHit(DamageInfo info)
        {
            if (_shieldUsed || !_effectActive) return false;
            _shieldUsed = true;
            if (info.Source != null && info.Source.TryGetComponent(out Health attacker) && !attacker.IsDead)
            {
                DamageInfo reflected = info;
                reflected.Amount = info.Amount * _ability.ReflectMultiplier;
                reflected.SourceTeam = Team.Player;
                reflected.Source = gameObject;
                reflected.Flags = (info.Flags | DamageFlags.IgnoreInvulnerability) & ~DamageFlags.Critical;
                attacker.ApplyDamage(in reflected);
            }
            _effectEnd = Time.time; // shield breaks after one hit; Update ends it next frame
            return true;
        }

        private void SpiritCall()
        {
            if (_ability.SummonPrefab == null || !Services.TryGet(out IPoolService pool)) return;
            int count = Mathf.Max(1, _ability.SummonCount);
            for (int i = 0; i < count; i++)
            {
                SpiritOrb orb = pool.Spawn(_ability.SummonPrefab, transform.position, Quaternion.identity);
                orb.Begin(transform.root, _ability, Mathf.PI * 2f * i / count);
            }
        }

        private void EndEffect()
        {
            if (!_effectActive) return;
            _effectActive = false;
            if (_ability == null) return;
            if (_ability.Kind == AbilityKind.ShadowCloak)
            {
                PlayerStealth.Set(false);
                for (int i = 0; i < _baseAlpha.Length; i++)
                {
                    if (_fadeRenderers[i] == null) continue;
                    Color c = _fadeRenderers[i].color;
                    c.a = _baseAlpha[i];
                    _fadeRenderers[i].color = c;
                }
            }
            else if (_ability.Kind == AbilityKind.ShieldShard && _health != null) _health.BlockHit = null;
        }

        private int GatherEnemies(Vector2 center, float radius)
        {
            int count = Physics2D.OverlapCircle(center, radius, _enemyFilter, _overlaps);
            int n = 0;
            for (int i = 0; i < count; i++)
            {
                Collider2D col = _overlaps[i];
                _overlaps[i] = null;
                if (col == null || !col.TryGetComponent(out Hurtbox hb)) continue;
                IDamageable t = hb.Damageable;
                if (t == null || !t.CanReceiveDamage) continue;
                bool dup = false;
                for (int k = 0; k < n; k++) if (ReferenceEquals(_seen[k], t)) { dup = true; break; }
                if (!dup) _seen[n++] = t;
            }
            return n;
        }
    }
}
