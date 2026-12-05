using System;

namespace EmberWick.Roguelite.UI
{
    /// <summary>
    /// Pure logic for a two-layer bar: the instant fill follows the value, the delayed "chip" fill
    /// waits <c>delay</c> seconds after a decrease, then eases down to the instant value over <c>duration</c>.
    /// </summary>
    public sealed class ChipBarModel
    {
        private readonly float _delay;
        private readonly float _duration;
        private float _chipStart;
        private float _elapsed;

        public float Fill { get; private set; }
        public float Chip { get; private set; }
        public bool IsAnimating => Chip > Fill;

        public ChipBarModel(float delay, float duration)
        {
            _delay = Math.Max(0f, delay);
            _duration = Math.Max(0.0001f, duration);
        }

        /// <summary>Sets the target normalized value (0..1). Heals snap the chip; damage restarts the delay.</summary>
        public void SetValue(float normalized, bool snap = false)
        {
            float v = Clamp01(normalized);
            bool decreased = v < Fill;
            Fill = v;
            if (snap || v >= Chip)
            {
                Chip = v;
                return;
            }
            if (decreased)
            {
                _chipStart = Chip;
                _elapsed = 0f;
            }
        }

        public void Tick(float deltaTime)
        {
            if (Chip <= Fill) return;
            _elapsed += deltaTime;
            if (_elapsed <= _delay) return;
            float t = Clamp01((_elapsed - _delay) / _duration);
            float eased = 1f - (1f - t) * (1f - t) * (1f - t); // ease-out cubic
            Chip = _chipStart + (Fill - _chipStart) * eased;
            if (t >= 1f) Chip = Fill;
        }

        private static float Clamp01(float v) => v < 0f ? 0f : (v > 1f ? 1f : v);
    }
}
