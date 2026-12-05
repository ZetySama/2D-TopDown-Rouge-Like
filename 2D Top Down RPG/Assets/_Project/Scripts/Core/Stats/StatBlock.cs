using System;
using System.Collections.Generic;

namespace EmberWick.Roguelite.Core
{
    public enum StatType
    {
        MaxHealth, MoveSpeed, Damage, AttackSpeed, CritChance, CritMultiplier, DashCharges,
        DashCooldown, Armor, KnockbackPower, Luck, GoldGain, HealingReceived, AbilityCooldown
    }

    public enum ModifierKind { Flat, PercentAdd, PercentMult }

    /// <summary>One stat modification. Value for percent kinds is a fraction (0.25 = +25%).</summary>
    [Serializable]
    public struct StatModifier
    {
        public StatType Stat;
        public ModifierKind Kind;
        public float Value;
        public int Order;
        public int SourceId;

        public StatModifier(StatType stat, ModifierKind kind, float value, int order = 0, int sourceId = 0)
        {
            Stat = stat; Kind = kind; Value = value; Order = order; SourceId = sourceId;
        }
    }

    /// <summary>
    /// Base values plus modifiers. Result = (base + Σflat) * (1 + ΣpercentAdd) * Π(1 + percentMult).
    /// Modifiers are kept sorted by (Order, SourceId) for deterministic results. Values are cached per stat.
    /// </summary>
    public sealed class StatBlock
    {
        private static readonly int StatCount = Enum.GetValues(typeof(StatType)).Length;

        private readonly float[] _base = new float[StatCount];
        private readonly float[] _cache = new float[StatCount];
        private readonly bool[] _dirty = new bool[StatCount];
        private readonly float[] _before = new float[StatCount];
        private readonly List<StatModifier> _mods = new List<StatModifier>();

        /// <summary>Raised when a stat's final value changes: (stat, oldValue, newValue).</summary>
        public event Action<StatType, float, float> OnStatChanged;

        public int ModifierCount => _mods.Count;

        public void SetBase(StatType stat, float value)
        {
            Snapshot();
            _base[(int)stat] = value;
            Invalidate(stat);
        }

        public float GetBase(StatType stat) => _base[(int)stat];

        public float Get(StatType stat)
        {
            int i = (int)stat;
            if (_dirty[i])
            {
                _cache[i] = Compute(stat);
                _dirty[i] = false;
            }
            return _cache[i];
        }

        public void AddModifier(in StatModifier mod)
        {
            int index = _mods.Count;
            Snapshot();
            while (index > 0 && Compare(_mods[index - 1], mod) > 0) index--;
            _mods.Insert(index, mod);
            Invalidate(mod.Stat);
        }

        public bool RemoveModifier(in StatModifier mod)
        {
            Snapshot();
            for (int i = 0; i < _mods.Count; i++)
            {
                StatModifier m = _mods[i];
                if (m.Stat == mod.Stat && m.Kind == mod.Kind && m.Value == mod.Value && m.Order == mod.Order && m.SourceId == mod.SourceId)
                {
                    _mods.RemoveAt(i);
                    Invalidate(mod.Stat);
                    return true;
                }
            }
            return false;
        }

        public int RemoveAllFromSource(int sourceId)
        {
            int removed = 0;
            Snapshot();
            for (int i = _mods.Count - 1; i >= 0; i--)
            {
                if (_mods[i].SourceId != sourceId) continue;
                StatType stat = _mods[i].Stat;
                _mods.RemoveAt(i);
                removed++;
                Invalidate(stat);
            }
            return removed;
        }

        private void Invalidate(StatType stat)
        {
            int i = (int)stat;
            _dirty[i] = true;
            if (OnStatChanged == null) return;
            float old = _before[i];
            float now = Get(stat);
            _before[i] = now; // several modifiers of one stat removed in a row must not re-report the same change
            if (old != now) OnStatChanged.Invoke(stat, old, now);
        }

        /// <summary>Captures current final values so change events report the true old value. Only runs with listeners.</summary>
        private void Snapshot()
        {
            if (OnStatChanged == null) return;
            for (int i = 0; i < StatCount; i++) _before[i] = Get((StatType)i);
        }

        private float Compute(StatType stat)
        {
            float flat = 0f, add = 0f, mult = 1f;
            for (int i = 0; i < _mods.Count; i++)
            {
                StatModifier m = _mods[i];
                if (m.Stat != stat) continue;
                switch (m.Kind)
                {
                    case ModifierKind.Flat: flat += m.Value; break;
                    case ModifierKind.PercentAdd: add += m.Value; break;
                    default: mult *= 1f + m.Value; break;
                }
            }
            return (_base[(int)stat] + flat) * (1f + add) * mult;
        }

        private static int Compare(in StatModifier a, in StatModifier b)
        {
            int c = a.Order.CompareTo(b.Order);
            return c != 0 ? c : a.SourceId.CompareTo(b.SourceId);
        }
    }
}
