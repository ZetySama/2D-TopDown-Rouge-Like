using System;

namespace EmberWick.Roguelite.Core
{
    /// <summary>Allocation-free countdown timer. Tick returns true only on the tick that completes it.</summary>
    [Serializable]
    public struct GameTimer
    {
        private float _duration;
        private float _remaining;
        private bool _running;

        public bool IsRunning => _running;
        public float Duration => _duration;
        public float Remaining => _remaining;
        /// <summary>0 at start, 1 when finished.</summary>
        public float Normalized => _duration <= 0f ? 1f : 1f - _remaining / _duration;

        public void Start(float duration)
        {
            _duration = duration < 0f ? 0f : duration;
            _remaining = _duration;
            _running = true;
        }

        public void Stop() { _running = false; }

        public bool Tick(float dt)
        {
            if (!_running) return false;
            _remaining -= dt;
            if (_remaining > 0f) return false;
            _remaining = 0f;
            _running = false;
            return true;
        }
    }
}
