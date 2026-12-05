using System;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>
    /// Plain C# boss phase logic. Thresholds are descending HP fractions (e.g. 0.66, 0.33); phases only ever advance.
    /// Phase 0 is the opening phase, phase N is reached when HP fraction drops to or below threshold N-1.
    /// </summary>
    public sealed class BossPhaseTracker
    {
        private float[] _thresholds = Array.Empty<float>();

        public int Phase { get; private set; }
        public int PhaseCount => _thresholds.Length + 1;

        public void Configure(float[] thresholds)
        {
            _thresholds = thresholds ?? Array.Empty<float>();
            Phase = 0;
        }

        public void Reset() => Phase = 0;

        /// <summary>
        /// Feeds the current HP fraction (0..1). Returns true when a new phase was entered (skipping straight
        /// to the deepest crossed threshold); the previous phase is reported through <paramref name="previous"/>.
        /// </summary>
        public bool Update(float healthFraction, out int previous)
        {
            previous = Phase;
            int target = Phase;
            for (int i = Phase; i < _thresholds.Length; i++)
            {
                if (healthFraction <= _thresholds[i]) target = i + 1;
                else break;
            }
            if (target == Phase) return false;
            Phase = target;
            return true;
        }
    }
}
