using EmberWick.Roguelite.Core;
using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>
    /// Grumhal "Devrilme": a long telegraph line toward the player, then a fast charge along the locked direction.
    /// Hitting a wall stuns the boss (and it takes bonus damage, see BossDefinition); running out of distance just ends the charge.
    /// </summary>
    public sealed class ChargeAttack : BossAttackBase
    {
        private const float WallProbeMargin = 0.15f;

        [SerializeField] private PooledVfx _impactVfx;
        [SerializeField, Min(1f)] private float _distance = 14f;
        [SerializeField, Min(1f)] private float _speed = 18f;
        [SerializeField, Min(0.1f)] private float _lineWidth = 1.6f;
        [SerializeField, Min(0.1f)] private float _bodyRadius = 1.2f;
        [SerializeField, Min(0f)] private float _damage = 35f;
        [SerializeField, Min(0f)] private float _knockback = 4f;
        [SerializeField, Min(0f)] private float _wallStunSeconds = 2f;
        [SerializeField, Min(0f)] private float _wallShake = 2.4f;

        private readonly RaycastHit2D[] _hits = new RaycastHit2D[1];
        private ContactFilter2D _wallFilter;
        private AreaDamage _area;
        private Vector2 _direction = Vector2.right;
        private float _travelled;
        private bool _hitPlayer;

        public override BossAttackKind Kind => BossAttackKind.Charge;

        public override void Initialize(BossBrain boss)
        {
            base.Initialize(boss);
            _area = new AreaDamage(GameLayers.Mask(GameLayers.PlayerHurtbox));
            _wallFilter = new ContactFilter2D { useTriggers = false, useLayerMask = true, layerMask = GameLayers.Mask(GameLayers.Walls) };
        }

        public override void BeginTelegraph(float duration)
        {
            _direction = Boss.DirectionToTarget();
            Boss.SetFacing(_direction.x);
            Boss.Telegraph.ShowLine(Boss.Position, _direction, _distance, _lineWidth, duration, TelegraphColor);
            Boss.Telegraph.FlashSprite(TelegraphColor, duration);
        }

        public override void BeginAttack()
        {
            _travelled = 0f;
            _hitPlayer = false;
            Boss.SetAttackVelocity(_direction * _speed);
        }

        public override bool TickAttack(float dt)
        {
            float step = _speed * dt;
            if (!_hitPlayer) TryHitPlayer();
            if (Physics2D.CircleCast(Boss.Position, _bodyRadius, _direction, _wallFilter, _hits, step + WallProbeMargin) > 0)
            {
                Stop();
                BossFx.SpawnVfx(_impactVfx, Boss.Position + _direction * _bodyRadius);
                BossFx.Shake(_wallShake, _direction);
                BossFx.PlaySfx(SfxId.Explosion, Boss.Position);
                Boss.Stun(_wallStunSeconds);
                return true;
            }
            _travelled += step;
            if (_travelled < _distance) return false;
            Stop();
            return true;
        }

        public override void Cancel() => Stop();

        private void TryHitPlayer()
        {
            DamageInfo info = Boss.CreateDamage(_damage, _knockback, _direction, DamageFlags.Heavy);
            if (_area.Apply(Boss.Position, _bodyRadius, in info, transform) > 0) _hitPlayer = true;
        }

        private void Stop()
        {
            Boss.SetAttackVelocity(Vector2.zero);
            Boss.Telegraph.CancelAll();
        }
    }
}
