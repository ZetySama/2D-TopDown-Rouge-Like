using System.Collections.Generic;

namespace EmberWick.Roguelite.Audio
{
    /// <summary>
    /// Plain C# spam limiter: per sound key enforces a minimum interval between starts and a cap on
    /// simultaneously playing instances. Time is supplied by the caller so it is fully testable.
    /// </summary>
    public sealed class SfxThrottle
    {
        private sealed class State
        {
            public double LastStart = double.NegativeInfinity;
            public readonly List<double> EndTimes = new List<double>(8);
        }

        private readonly Dictionary<int, State> _states = new Dictionary<int, State>(64);

        /// <summary>Returns true and records the play when allowed; false when throttled.</summary>
        public bool TryPlay(int key, double now, double clipLength, float minInterval, int maxConcurrent)
        {
            if (!_states.TryGetValue(key, out var s)) { s = new State(); _states[key] = s; }

            if (now - s.LastStart < minInterval) return false;

            for (int i = s.EndTimes.Count - 1; i >= 0; i--)
                if (s.EndTimes[i] <= now) s.EndTimes.RemoveAt(i);

            if (maxConcurrent > 0 && s.EndTimes.Count >= maxConcurrent) return false;

            s.LastStart = now;
            s.EndTimes.Add(now + clipLength);
            return true;
        }

        public int ActiveCount(int key, double now)
        {
            if (!_states.TryGetValue(key, out var s)) return 0;
            int n = 0;
            for (int i = 0; i < s.EndTimes.Count; i++) if (s.EndTimes[i] > now) n++;
            return n;
        }

        public void Clear() => _states.Clear();
    }
}
