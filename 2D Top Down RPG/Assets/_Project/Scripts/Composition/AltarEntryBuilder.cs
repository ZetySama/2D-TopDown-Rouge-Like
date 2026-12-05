using System.Collections.Generic;
using EmberWick.Roguelite.Gameplay;
using EmberWick.Roguelite.UI;

namespace EmberWick.Roguelite.Composition
{
    /// <summary>Plain C# conversion of altar definitions plus the meta service state into UI rows.</summary>
    public static class AltarEntryBuilder
    {
        /// <summary>Row for one definition. At max level the cost fields are 0 and CanAfford is false.</summary>
        public static AltarEntryData Build(AltarUpgradeDefinition definition, IMetaProgressionService meta)
        {
            int level = meta.GetAltarLevel(definition.Id);
            var entry = new AltarEntryData
            {
                Id = definition.Id,
                DisplayName = definition.NameTr,
                Description = definition.DescriptionTr,
                Level = level,
                MaxLevel = definition.MaxLevel
            };
            if (definition.TryGetNextTier(level, out AltarTier tier))
            {
                entry.Cost = tier.ShardCost;
                entry.BossHeartCost = tier.HeartCost;
                entry.CanAfford = meta.CanUpgradeAltar(definition);
            }
            return entry;
        }

        /// <summary>Fills <paramref name="buffer"/> (cleared first) with a row per non-null definition.</summary>
        public static void BuildAll(IReadOnlyList<AltarUpgradeDefinition> definitions, IMetaProgressionService meta, List<AltarEntryData> buffer)
        {
            buffer.Clear();
            if (definitions == null) return;
            for (int i = 0; i < definitions.Count; i++)
                if (definitions[i] != null) buffer.Add(Build(definitions[i], meta));
        }

        /// <summary>Definition with the given id, or null.</summary>
        public static AltarUpgradeDefinition Find(IReadOnlyList<AltarUpgradeDefinition> definitions, string id)
        {
            if (definitions == null) return null;
            for (int i = 0; i < definitions.Count; i++)
                if (definitions[i] != null && definitions[i].Id == id) return definitions[i];
            return null;
        }
    }
}
