using EmberWick.Roguelite.Core;
using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>bark_brute: ground ring telegraph around the enemy, then area damage + knockback to the player.</summary>
    public sealed class SlamAttack : EnemyAttackBase
    {
        [SerializeField] private PooledVfx _slamVfx;

        private AreaDamage _area;

        public override void Initialize(EnemyBrain brain)
        {
            base.Initialize(brain);
            _area = new AreaDamage(GameLayers.Mask(GameLayers.PlayerHurtbox));
        }

        public override void BeginTelegraph(float duration)
        {
            Brain.Telegraph.ShowRing(Brain.Position, Def.AreaRadius, duration, Def.TelegraphColor);
            Brain.Telegraph.FlashSprite(Def.TelegraphColor, duration);
        }

        public override void BeginAttack(float duration)
        {
            DamageInfo info = Brain.CreateDamage(Def.AttackDamage, Def.AttackKnockback, Vector2.zero, DamageFlags.Heavy);
            _area.Apply(Brain.Position, Def.AreaRadius, in info, transform);
            SpawnVfx(_slamVfx, Brain.Position);
        }

        public override void Cancel() => Brain.Telegraph.CancelAll();
    }
}
