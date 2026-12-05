using EmberWick.Roguelite.Core;
using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>Grumhal "Dal Savurma / Kabuk Ezmesi": wide ring telegraph around the boss, then area damage with strong knockback.</summary>
    public sealed class BarkSlamAttack : BossAttackBase
    {
        [SerializeField] private PooledVfx _slamVfx;
        [SerializeField, Min(0.5f)] private float _radius = 4.5f;
        [SerializeField, Min(0f)] private float _damage = 20f;
        [Tooltip("Knockback distance in units.")]
        [SerializeField, Min(0f)] private float _knockback = 3f;
        [SerializeField, Min(0f)] private float _shake = 1.4f;

        private AreaDamage _area;

        public override BossAttackKind Kind => BossAttackKind.BarkSlam;

        public override void Initialize(BossBrain boss)
        {
            base.Initialize(boss);
            _area = new AreaDamage(GameLayers.Mask(GameLayers.PlayerHurtbox));
        }

        public override void BeginTelegraph(float duration)
        {
            Boss.Telegraph.ShowRing(Boss.Position, _radius, duration, TelegraphColor);
            Boss.Telegraph.FlashSprite(TelegraphColor, duration);
        }

        public override void BeginAttack()
        {
            DamageInfo info = Boss.CreateDamage(_damage, _knockback, Vector2.zero, DamageFlags.Heavy);
            _area.Apply(Boss.Position, _radius, in info, transform);
            BossFx.SpawnVfx(_slamVfx, Boss.Position);
            BossFx.Shake(_shake, Vector2.down);
        }

        public override void Cancel() => Boss.Telegraph.CancelAll();
    }
}
