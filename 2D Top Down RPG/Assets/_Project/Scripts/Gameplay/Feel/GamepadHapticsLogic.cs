using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>
    /// Plain C# dual-motor rumble state machine (allocation-free). Overlapping pulses keep the strongest low/high
    /// motor intensities and the longest remaining duration. Paused or non-gamepad states immediately yield zero output.
    /// </summary>
    public sealed class GamepadHapticsLogic
    {
        private float _low;
        private float _high;
        private float _remaining;

        public bool IsActive => _remaining > 0f;

        /// <summary>Requests a rumble burst. Overlapping bursts keep max intensities and longest time.</summary>
        public void Pulse(float low, float high, float duration)
        {
            if (duration <= 0f) return;
            float l = Mathf.Clamp01(low);
            float h = Mathf.Clamp01(high);
            if (l <= 0f && h <= 0f) return;
            if (_remaining <= 0f)
            {
                _low = l;
                _high = h;
                _remaining = duration;
                return;
            }
            if (l > _low) _low = l;
            if (h > _high) _high = h;
            if (duration > _remaining) _remaining = duration;
        }

        /// <summary>Advances the timer and outputs the motor speeds to send to the hardware.</summary>
        public void Tick(float dt, bool allowOutput, float scale, out float low, out float high)
        {
            if (_remaining > 0f && dt > 0f)
            {
                _remaining -= dt;
                if (_remaining <= 0f) Stop();
            }

            if (!allowOutput || _remaining <= 0f || scale <= 0f)
            {
                low = 0f;
                high = 0f;
                return;
            }

            float s = Mathf.Clamp01(scale);
            low = Mathf.Clamp01(_low * s);
            high = Mathf.Clamp01(_high * s);
        }

        public void Stop()
        {
            _low = 0f;
            _high = 0f;
            _remaining = 0f;
        }
    }
}
