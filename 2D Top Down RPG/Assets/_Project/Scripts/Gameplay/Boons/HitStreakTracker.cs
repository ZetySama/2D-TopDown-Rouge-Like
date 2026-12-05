namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>Counts hits inside a sliding window; Register returns true once <c>required</c> hits landed (then resets).</summary>
    public sealed class HitStreakTracker
    {
        private int _count;
        private float _windowStart;

        public int Count => _count;

        public bool Register(float now, int required, float window)
        {
            if (_count == 0 || now - _windowStart > window) { _count = 0; _windowStart = now; }
            _count++;
            if (_count < required) return false;
            _count = 0;
            return true;
        }

        public void Reset() => _count = 0;
    }
}
