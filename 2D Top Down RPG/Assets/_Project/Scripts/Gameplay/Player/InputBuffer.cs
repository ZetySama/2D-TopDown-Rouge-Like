namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>Remembers the latest press time per command so presses made slightly early still fire. Allocation-free.</summary>
    public sealed class InputBuffer
    {
        private const float Never = float.NegativeInfinity;
        private readonly float[] _times;
        private readonly float _window;

        public InputBuffer(int commandCount, float window)
        {
            _times = new float[commandCount];
            _window = window;
            Clear();
        }

        public void Record(int command, float now) => _times[command] = now;

        /// <summary>True when the command was recorded within the window (default or override) without consuming it.</summary>
        public bool Peek(int command, float now, float windowOverride = -1f)
        {
            float window = windowOverride >= 0f ? windowOverride : _window;
            return now - _times[command] <= window;
        }

        /// <summary>Consumes the command if it is still inside the window.</summary>
        public bool TryConsume(int command, float now, float windowOverride = -1f)
        {
            if (!Peek(command, now, windowOverride)) return false;
            _times[command] = Never;
            return true;
        }

        public void Clear()
        {
            for (int i = 0; i < _times.Length; i++) _times[i] = Never;
        }
    }
}
