using EmberWick.Roguelite.Core;
using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>moss_slime / sprout_minion: telegraph line, then a fast lunge along the locked direction with a body hitbox.</summary>
    public sealed class LungeAttack : EnemyAttackBase
    {
        private const float FullArc = 360f;

        [SerializeField] private float _lineWidth = 0.5f;
        [SerializeField] private float _hitRadius = 0.6f;

        private Vector2 _direction;
        private float _lungeTime;
        private float _elapsed;

        public override void BeginTelegraph(float duration)
        {
            _direction = DirectionToTarget();
            Brain.SetFacing(_direction.x);
            Brain.Telegraph.ShowLine(Brain.Position, _direction, Def.LungeDistance, _lineWidth, duration, Def.TelegraphColor);
            Brain.Telegraph.FlashSprite(Def.TelegraphColor, duration);
        }

        public override void BeginAttack(float duration)
        {
            _elapsed = 0f;
            _lungeTime = Def.LungeSpeed > 0f ? Def.LungeDistance / Def.LungeSpeed : 0f;
            Brain.SetAttackVelocity(_direction * Def.LungeSpeed);
            if (Brain.Hitbox == null) return;
            DamageInfo info = Brain.CreateDamage(Def.AttackDamage, Def.AttackKnockback, _direction);
            Brain.Hitbox.Activate(in info, _lungeTime, _direction, _hitRadius, FullArc, 0f);
        }

        public override bool TickAttack(float dt, float normalized)
        {
            _elapsed += dt;
            return _elapsed >= _lungeTime;
        }

        public override void BeginRecover() => Stop();

        public override void Cancel() => Stop();

        private void Stop()
        {
            Brain.SetAttackVelocity(Vector2.zero);
            if (Brain.Hitbox != null) Brain.Hitbox.Deactivate();
            Brain.Telegraph.CancelAll();
        }
    }
}
