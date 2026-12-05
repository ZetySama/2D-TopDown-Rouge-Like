using EmberWick.Roguelite.Core;
using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>thorn_spitter: glows while aiming (tracks the target), then fires one pooled EnemyProjectile.</summary>
    public sealed class ProjectileAttack : EnemyAttackBase
    {
        [SerializeField] private EnemyProjectile _projectilePrefab;
        [Tooltip("Optional spawn point; defaults to the enemy position.")]
        [SerializeField] private Transform _muzzle;

        private Vector2 _aim = Vector2.right;

        public override void BeginTelegraph(float duration)
        {
            _aim = DirectionToTarget();
            Brain.Telegraph.FlashSprite(Def.TelegraphColor, duration);
        }

        public override void TickTelegraph(float dt, float normalized)
        {
            _aim = DirectionToTarget();
            Brain.SetFacing(_aim.x);
        }

        public override void BeginAttack(float duration)
        {
            if (_projectilePrefab == null || !Services.TryGet(out IPoolService pool)) return;
            Vector3 origin = _muzzle != null ? _muzzle.position : (Vector3)Brain.Position;
            EnemyProjectile projectile = pool.Spawn(_projectilePrefab, origin, Quaternion.identity);
            DamageInfo info = Brain.CreateDamage(Def.AttackDamage, Def.AttackKnockback, _aim, DamageFlags.Projectile);
            projectile.Fire(in info, _aim, Def.ProjectileSpeed, Def.ProjectileLifetime);
        }

        public override void Cancel() => Brain.Telegraph.CancelAll();
    }
}
