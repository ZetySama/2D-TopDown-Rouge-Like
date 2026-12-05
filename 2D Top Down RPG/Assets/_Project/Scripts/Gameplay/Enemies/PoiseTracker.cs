using EmberWick.Roguelite.Core;
namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>Plain C# poise bar. Damage drains it, it regenerates fully after a quiet delay; max 0 disables poise.</summary>
    public sealed class PoiseTracker
    {
        private float _max;
        private float _regenDelay;
        private float _sinceHit;

        public float Current { get; private set; }
        public bool Enabled => _max > 0f;

        public void Configure(float max, float regenDelay)
        {
            _max = max < 0f ? 0f : max;
            _regenDelay = regenDelay;
            Reset();
        }

        public void Reset()
        {
            Current = _max;
            _sinceHit = 0f;
        }

        /// <summary>Returns true when this hit breaks the poise bar.</summary>
        public bool Damage(float amount)
        {
            if (!Enabled || amount <= 0f || Current <= 0f) return false;
            _sinceHit = 0f;
            Current -= amount;
            if (Current > 0f) return false;
            Current = 0f;
            return true;
        }

        public void Tick(float dt)
        {
            if (!Enabled || Current >= _max) return;
            _sinceHit += dt;
            if (_sinceHit >= _regenDelay) Current = _max;
        }
    }
}
