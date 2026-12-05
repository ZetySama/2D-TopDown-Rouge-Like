using System;
using System.Collections.Generic;
using EmberWick.Roguelite.Core;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>
    /// Plain C# record of owned boons and levels. Applies each boon level to the StatBlock (SourceId = boon SourceId,
    /// values scaled by rarity) and resolves special effects for allocation-free queries.
    /// </summary>
    public sealed class PlayerBoonState
    {
        private static readonly int EffectCount = Enum.GetValues(typeof(BoonEffectKind)).Length;

        private sealed class Owned
        {
            public BoonDefinition Definition;
            public int Level;
            public Rarity Rarity;
        }

        private readonly StatBlock _stats;
        private readonly BoonOfferSettings _settings;
        private readonly List<Owned> _owned = new List<Owned>();
        private readonly BoonEffect[] _effects = new BoonEffect[EffectCount];
        private readonly bool[] _hasEffect = new bool[EffectCount];

        public PlayerBoonState(StatBlock stats, BoonOfferSettings settings)
        {
            _stats = stats ?? throw new ArgumentNullException(nameof(stats));
            _settings = settings ?? new BoonOfferSettings();
        }

        public int Count => _owned.Count;
        public event Action Changed;

        public BoonDefinition GetDefinition(int index) => _owned[index].Definition;
        public int GetLevelAt(int index) => _owned[index].Level;

        public int GetLevel(string id)
        {
            for (int i = 0; i < _owned.Count; i++) if (_owned[i].Definition.Id == id) return _owned[i].Level;
            return 0;
        }

        public bool Has(string id) => GetLevel(id) > 0;

        public Rarity GetRarity(string id)
        {
            for (int i = 0; i < _owned.Count; i++) if (_owned[i].Definition.Id == id) return _owned[i].Rarity;
            return Rarity.Common;
        }

        /// <summary>Adds the boon at level 1, or raises an owned boon by one level. Returns the new level (0 = already maxed).</summary>
        public int Acquire(BoonDefinition def, Rarity rarity)
        {
            if (def == null || def.MaxLevel == 0) return 0;
            Owned o = Find(def.Id);
            if (o == null)
            {
                o = new Owned { Definition = def, Level = 1, Rarity = rarity };
                _owned.Add(o);
            }
            else
            {
                if (o.Level >= def.MaxLevel) return 0;
                o.Level++;
                if (rarity > o.Rarity) o.Rarity = rarity;
            }
            ApplyStats(o);
            ResolveEffects();
            Changed?.Invoke();
            return o.Level;
        }

        /// <summary>Removes every boon and its modifiers.</summary>
        public void Clear()
        {
            for (int i = 0; i < _owned.Count; i++) _stats.RemoveAllFromSource(_owned[i].Definition.SourceId);
            _owned.Clear();
            ResolveEffects();
            Changed?.Invoke();
        }

        public bool HasEffect(BoonEffectKind kind) => _hasEffect[(int)kind];

        public bool TryGetEffect(BoonEffectKind kind, out BoonEffect effect)
        {
            effect = _effects[(int)kind];
            return _hasEffect[(int)kind];
        }

        private Owned Find(string id)
        {
            for (int i = 0; i < _owned.Count; i++) if (_owned[i].Definition.Id == id) return _owned[i];
            return null;
        }

        private void ApplyStats(Owned o)
        {
            _stats.RemoveAllFromSource(o.Definition.SourceId);
            float mult = _settings.GetMultiplier(o.Rarity);
            BoonStatMod[] mods = o.Definition.GetLevel(o.Level).Stats;
            for (int i = 0; i < mods.Length; i++)
            {
                float v = mods[i].ScaleWithRarity ? mods[i].Value * mult : mods[i].Value;
                _stats.AddModifier(new StatModifier(mods[i].Stat, mods[i].Kind, v, 0, o.Definition.SourceId));
            }
        }

        private void ResolveEffects()
        {
            Array.Clear(_hasEffect, 0, _hasEffect.Length);
            for (int i = 0; i < _owned.Count; i++)
            {
                Owned o = _owned[i];
                float mult = _settings.GetMultiplier(o.Definition.IsDuo ? Rarity.Common : o.Rarity);
                BoonEffect[] list = o.Definition.GetLevel(o.Level).Effects;
                for (int k = 0; k < list.Length; k++)
                {
                    int idx = (int)list[k].Kind;
                    if (_hasEffect[idx]) continue;
                    _effects[idx] = list[k].Scaled(mult);
                    _hasEffect[idx] = true;
                }
            }
        }
    }
}
