using System.Collections.Generic;
using EmberWick.Roguelite.Core;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>One card of an offer.</summary>
    public readonly struct BoonOfferEntry
    {
        public readonly BoonDefinition Definition;
        public readonly Rarity Rarity;
        /// <summary>Level after picking (1..3).</summary>
        public readonly int Level;
        public readonly bool IsUpgrade;

        public BoonOfferEntry(BoonDefinition definition, Rarity rarity, int level, bool isUpgrade)
        {
            Definition = definition; Rarity = rarity; Level = level; IsUpgrade = isUpgrade;
        }

        public bool IsDuo => Definition != null && Definition.IsDuo;
    }

    /// <summary>Situation of an offer: depth, room type, luck and the first-offer element guarantee.</summary>
    public struct OfferContext
    {
        public int BiomeIndex;
        public bool EliteRoom;
        public float Luck;
        public bool GuaranteeElement;
    }

    /// <summary>
    /// Plain C# card picker. Rolls a rarity per card (biome odds + Luck), then picks a boon whose minimum rarity fits,
    /// from new boons, upgrades of owned boons and duos whose prerequisites are owned. No repeats inside one offer.
    /// </summary>
    public sealed class BoonOfferGenerator
    {
        private struct Candidate
        {
            public BoonOfferEntry Entry;
            public float Weight;
        }

        private readonly IReadOnlyList<BoonDefinition> _pool;
        private readonly BoonOfferSettings _settings;
        private readonly float[] _odds = new float[BoonOfferSettings.RarityCount];
        private readonly List<Candidate> _candidates = new List<Candidate>(64);
        private readonly List<float> _weights = new List<float>(64);

        public BoonOfferGenerator(IReadOnlyList<BoonDefinition> pool, BoonOfferSettings settings)
        {
            _pool = pool;
            _settings = settings ?? new BoonOfferSettings();
        }

        /// <summary>
        /// Fills <paramref name="results"/> (cleared first) with up to CardCount entries. Ids in <paramref name="exclude"/>
        /// are skipped unless nothing else is left. Returns the number of cards.
        /// </summary>
        public int Generate(RunRandom rng, PlayerBoonState owned, in OfferContext ctx, ICollection<string> exclude, List<BoonOfferEntry> results)
        {
            results.Clear();
            _settings.GetOdds(ctx.BiomeIndex, ctx.EliteRoom, ctx.Luck, _odds);
            for (int slot = 0; slot < _settings.CardCount; slot++)
            {
                Rarity rarity = RollRarity(rng);
                if (!PickInto(rng, owned, rarity, exclude, results, false) && !PickInto(rng, owned, rarity, exclude, results, true)) break;
            }
            if (ctx.GuaranteeElement && results.Count > 0 && !ContainsElement(results)) ForceElement(rng, owned, results);
            return results.Count;
        }

        private Rarity RollRarity(RunRandom rng)
        {
            float roll = rng.NextFloat();
            for (int i = 0; i < _odds.Length; i++)
            {
                if (roll < _odds[i]) return (Rarity)i;
                roll -= _odds[i];
            }
            for (int i = _odds.Length - 1; i >= 0; i--) if (_odds[i] > 0f) return (Rarity)i;
            return Rarity.Common;
        }

        private bool PickInto(RunRandom rng, PlayerBoonState owned, Rarity rarity, ICollection<string> exclude, List<BoonOfferEntry> results, bool relax)
        {
            Collect(owned, rarity, exclude, results, relax, false);
            if (_candidates.Count == 0) return false;
            int index = rng.WeightedIndex(_weights);
            if (index < 0) return false;
            results.Add(_candidates[index].Entry);
            return true;
        }

        private void Collect(PlayerBoonState owned, Rarity rarity, ICollection<string> exclude, List<BoonOfferEntry> results, bool relax, bool elementOnly)
        {
            _candidates.Clear();
            _weights.Clear();
            for (int i = 0; i < _pool.Count; i++)
            {
                BoonDefinition def = _pool[i];
                if (def == null || def.MaxLevel == 0 || def.MinRarity > rarity) continue;
                if (elementOnly && (def.Category != BoonCategory.Element || def.IsDuo)) continue;
                if (InResults(results, def.Id)) continue;
                if (!relax && exclude != null && exclude.Contains(def.Id)) continue;
                int level = owned != null ? owned.GetLevel(def.Id) : 0;
                if (level >= def.MaxLevel) continue;
                if (level == 0 && def.IsDuo && !PrerequisitesMet(def, owned)) continue;
                bool upgrade = level > 0;
                Rarity cardRarity = upgrade ? owned.GetRarity(def.Id) : (def.IsDuo ? Rarity.Epic : rarity);
                float weight = def.Weight * (upgrade ? _settings.UpgradeWeight : 1f);
                if (weight <= 0f) continue;
                _candidates.Add(new Candidate { Entry = new BoonOfferEntry(def, cardRarity, level + 1, upgrade), Weight = weight });
                _weights.Add(weight);
            }
        }

        private static bool PrerequisitesMet(BoonDefinition def, PlayerBoonState owned)
        {
            if (owned == null) return false;
            string[] req = def.Prerequisites;
            if (req == null || req.Length == 0) return false;
            for (int i = 0; i < req.Length; i++) if (!owned.Has(req[i])) return false;
            return true;
        }

        private static bool InResults(List<BoonOfferEntry> results, string id)
        {
            for (int i = 0; i < results.Count; i++) if (results[i].Definition.Id == id) return true;
            return false;
        }

        private static bool ContainsElement(List<BoonOfferEntry> results)
        {
            for (int i = 0; i < results.Count; i++)
                if (results[i].Definition.Category == BoonCategory.Element) return true;
            return false;
        }

        private void ForceElement(RunRandom rng, PlayerBoonState owned, List<BoonOfferEntry> results)
        {
            int slot = rng.Range(0, results.Count);
            BoonOfferEntry removed = results[slot];
            results.RemoveAt(slot);
            Collect(owned, Rarity.Common, null, results, true, true);
            int index = _candidates.Count > 0 ? rng.WeightedIndex(_weights) : -1;
            if (index >= 0) results.Insert(slot, _candidates[index].Entry);
            else results.Insert(slot, removed);
        }
    }
}
