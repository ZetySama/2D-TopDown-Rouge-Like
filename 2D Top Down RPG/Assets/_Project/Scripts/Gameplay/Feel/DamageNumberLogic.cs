using EmberWick.Roguelite.Core;
using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>Resolved look of one damage number.</summary>
    public struct DamageNumberStyle
    {
        public Color Color;
        public float Scale;
        public bool Critical;
    }

    /// <summary>Picks colour and scale: player damage red, then crit, then element colour, else white.</summary>
    public static class DamageNumberStyleResolver
    {
        public static DamageNumberStyle Resolve(FeelSettings settings, bool targetIsPlayer, bool critical, DamageElement element)
        {
            DamageNumberStyle style = new DamageNumberStyle { Color = settings.DamageNormalColor, Scale = 1f, Critical = critical };
            if (critical) style.Scale = settings.DamageCritScale;

            if (targetIsPlayer) style.Color = settings.DamagePlayerColor;
            else if (critical) style.Color = settings.DamageCritColor;
            else
            {
                switch (element)
                {
                    case DamageElement.Fire: style.Color = settings.DamageFireColor; break;
                    case DamageElement.Poison: style.Color = settings.DamagePoisonColor; break;
                    case DamageElement.Ice: style.Color = settings.DamageIceColor; break;
                    case DamageElement.Lightning: style.Color = settings.DamageLightningColor; break;
                }
            }
            return style;
        }
    }

    /// <summary>
    /// Merges hits on the same target that arrive within a window. Fixed capacity, no allocation after construction.
    /// Returns the slot index so callers can keep a parallel array of their own objects.
    /// </summary>
    public sealed class DamageNumberStacker
    {
        private struct Entry
        {
            public int Key;
            public float LastTime;
            public int Total;
            public bool Used;
        }

        private readonly Entry[] _entries;

        public DamageNumberStacker(int capacity) { _entries = new Entry[Mathf.Max(1, capacity)]; }

        public int Capacity => _entries.Length;

        /// <summary>Adds amount. stacked=true when merged into a live entry; total is the accumulated amount.</summary>
        public int Add(int key, float now, float window, int amount, out int total, out bool stacked)
        {
            int freeSlot = -1, oldestSlot = 0;
            float oldestTime = float.MaxValue;
            for (int i = 0; i < _entries.Length; i++)
            {
                ref Entry e = ref _entries[i];
                if (e.Used && e.Key == key && now - e.LastTime <= window)
                {
                    e.Total += amount; e.LastTime = now;
                    total = e.Total; stacked = true;
                    return i;
                }
                if (!e.Used || now - e.LastTime > window) { if (freeSlot < 0) freeSlot = i; }
                if (e.LastTime < oldestTime) { oldestTime = e.LastTime; oldestSlot = i; }
            }
            int slot = freeSlot >= 0 ? freeSlot : oldestSlot;
            _entries[slot] = new Entry { Key = key, LastTime = now, Total = amount, Used = true };
            total = amount; stacked = false;
            return slot;
        }

        public void Clear() { for (int i = 0; i < _entries.Length; i++) _entries[i] = default; }
    }

    /// <summary>Writes non-negative integers into a char buffer without allocating (for TMP SetCharArray).</summary>
    public static class DamageNumberFormatter
    {
        public const int BufferSize = 11;
        private const int Base = 10;
        private const char Zero = '0';

        public static int Write(int value, char[] buffer)
        {
            if (value < 0) value = 0;
            int digits = 1;
            for (int v = value; v >= Base; v /= Base) digits++;
            int length = Mathf.Min(digits, buffer.Length);
            for (int i = length - 1; i >= 0; i--) { buffer[i] = (char)(Zero + value % Base); value /= Base; }
            return length;
        }
    }
}
