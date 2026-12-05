using EmberWick.Roguelite.Core;
using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>Grumhal "Yaprak Yağmuru": a fan of pooled thorn projectiles aimed at the player; later phases add more thorns.</summary>
    public sealed class ThornVolleyAttack : BossAttackBase
    {
        [SerializeField] private EnemyProjectile _projectilePrefab;
        [SerializeField, Min(1)] private int _baseCount = 5;
        [Tooltip("Extra thorns per phase index (phase 2 adds this once, phase 3 twice).")]
        [SerializeField, Min(0)] private int _extraPerPhase = 2;
        [SerializeField, Range(10f, 360f)] private float _fanDegrees = 70f;
        [SerializeField, Min(1f)] private float _speed = 8f;
        [SerializeField, Min(0.5f)] private float _lifetime = 3.5f;
        [SerializeField, Min(0f)] private float _damage = 10f;
        [SerializeField, Min(0f)] private float _knockback = 0.5f;
        [SerializeField, Min(0f)] private float _lineWidth = 0.6f;
        [SerializeField, Min(1f)] private float _lineLength = 8f;

        private Vector2 _aim = Vector2.right;

        public override BossAttackKind Kind => BossAttackKind.ThornVolley;

        public override void BeginTelegraph(float duration)
        {
            _aim = Boss.DirectionToTarget();
            Boss.SetFacing(_aim.x);
            Boss.Telegraph.ShowLine(Boss.Position, _aim, _lineLength, _lineWidth, duration, TelegraphColor);
            Boss.Telegraph.FlashSprite(TelegraphColor, duration);
        }

        public override void TickTelegraph(float dt, float normalized)
        {
            _aim = Boss.DirectionToTarget();
            Boss.SetFacing(_aim.x);
        }

        public override void BeginAttack()
        {
            if (_projectilePrefab == null || !Services.TryGet(out IPoolService pool)) return;
            int count = _baseCount + _extraPerPhase * Boss.Phase;
            float baseAngle = Mathf.Atan2(_aim.y, _aim.x) * Mathf.Rad2Deg;
            float step = count > 1 ? _fanDegrees / (count - 1) : 0f;
            float first = baseAngle - (count > 1 ? _fanDegrees * 0.5f : 0f);
            for (int i = 0; i < count; i++)
            {
                float rad = (first + step * i) * Mathf.Deg2Rad;
                Vector2 dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
                EnemyProjectile projectile = pool.Spawn(_projectilePrefab, Boss.Position, Quaternion.identity);
                DamageInfo info = Boss.CreateDamage(_damage, _knockback, dir, DamageFlags.Projectile);
                projectile.Fire(in info, dir, _speed, _lifetime);
            }
        }

        public override void Cancel() => Boss.Telegraph.CancelAll();
    }
}
