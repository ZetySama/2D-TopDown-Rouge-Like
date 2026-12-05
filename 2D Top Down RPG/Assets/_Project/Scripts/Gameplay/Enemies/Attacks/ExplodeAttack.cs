using EmberWick.Roguelite.Core;
using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>
    /// boom_shroom: stops, swells and blinks red, then explodes (hurts player and enemies) and dies.
    /// When killed first it still explodes after DeathExplosionDelay, with the radius ring shown as a warning.
    /// </summary>
    public sealed class ExplodeAttack : EnemyAttackBase
    {
        [SerializeField] private PooledVfx _explosionVfx;
        [SerializeField] private float _swellScale = 0.35f;
        [SerializeField] private float _pulseIntervalStart = 0.25f;
        [SerializeField] private float _pulseIntervalEnd = 0.08f;
        [SerializeField] private Color _pulseColor = new Color(1f, 0.1f, 0.1f, 1f);

        private AreaDamage _area;
        private Vector3 _scaleAtStart;
        private float _pulseTimer;
        private float _deathTimer;
        private bool _swelling;
        private bool _exploded;
        private bool _deathPending;

        public override void Initialize(EnemyBrain brain)
        {
            base.Initialize(brain);
            int mask = GameLayers.Mask(GameLayers.PlayerHurtbox) | GameLayers.Mask(GameLayers.EnemyHurtbox);
            _area = new AreaDamage(mask);
        }

        public override void ResetState()
        {
            RestoreScale();
            _exploded = false;
            _deathPending = false;
        }

        public override void BeginTelegraph(float duration)
        {
            _scaleAtStart = transform.localScale;
            _swelling = true;
            _pulseTimer = 0f;
            Brain.Telegraph.ShowRing(Brain.Position, Def.AreaRadius, duration, Def.TelegraphColor);
        }

        public override void TickTelegraph(float dt, float normalized)
        {
            if (!_swelling) return;
            transform.localScale = _scaleAtStart * (1f + _swellScale * normalized);
            _pulseTimer -= dt;
            if (_pulseTimer > 0f) return;
            float interval = Mathf.Lerp(_pulseIntervalStart, _pulseIntervalEnd, normalized);
            _pulseTimer = interval;
            Brain.Telegraph.FlashSprite(_pulseColor, interval * 0.5f);
        }

        public override void BeginAttack(float duration) => Explode();

        public override bool TickAttack(float dt, float normalized)
        {
            Brain.Kill();
            return true;
        }

        public override void Cancel()
        {
            RestoreScale();
            Brain.Telegraph.CancelAll();
        }

        public override void OnOwnerDied()
        {
            RestoreScale();
            if (_exploded) return;
            _deathPending = true;
            _deathTimer = Def.DeathExplosionDelay;
            Brain.Telegraph.ShowRing(Brain.Position, Def.AreaRadius, _deathTimer, Def.TelegraphColor);
            Brain.Telegraph.FlashSprite(_pulseColor, _deathTimer);
        }

        public override void TickDead(float dt)
        {
            if (!_deathPending) return;
            _deathTimer -= dt;
            if (_deathTimer <= 0f) Explode();
        }

        private void Explode()
        {
            if (_exploded) return;
            _exploded = true;
            _deathPending = false;
            RestoreScale();
            Brain.Telegraph.CancelAll();
            DamageInfo info = Brain.CreateDamage(Def.AttackDamage, Def.AttackKnockback, Vector2.zero, DamageFlags.Heavy);
            info.SourceTeam = Team.Neutral; // Neutral so the blast also hurts other enemies.
            _area.Apply(Brain.Position, Def.AreaRadius, in info, transform);
            SpawnVfx(_explosionVfx, Brain.Position);
            if (Services.TryGet(out IAudioService audio)) audio.PlaySfx(SfxId.Explosion, Brain.Position);
        }

        private void RestoreScale()
        {
            if (!_swelling) return;
            _swelling = false;
            transform.localScale = _scaleAtStart;
        }
    }
}
