using System;
using System.Collections.Generic;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>Which encounter counts a dialogue is valid for.</summary>
    public enum EncounterFilter { Any = 0, FirstOnly = 1, RepeatOnly = 2 }

    /// <summary>Facts a dialogue condition is evaluated against. Defaults describe a first encounter with no meta data.</summary>
    public struct DialogueContext
    {
        /// <summary>How many times the player already started this encounter before (0 = first encounter).</summary>
        public int PreviousEncounters;
        /// <summary>Times the player died against this speaker.</summary>
        public int DeathCount;
        /// <summary>Id of the weapon the player carries (empty = unknown).</summary>
        public string WeaponId;
        public int CurseLevel;

        public static DialogueContext Default => new DialogueContext { WeaponId = string.Empty };
    }

    /// <summary>Serializable condition block stored on a DialogueDefinition. Zero / empty fields mean "no constraint".</summary>
    [Serializable]
    public struct DialogueConditionData
    {
        public EncounterFilter Encounter;
        [UnityEngine.Min(0)] public int MinDeathCount;
        public string WeaponId;
        [UnityEngine.Min(0)] public int MinCurseLevel;
    }

    /// <summary>Plain C# condition evaluation and selection (no Unity objects, fully testable).</summary>
    public static class DialogueConditions
    {
        public static bool Matches(in DialogueConditionData data, in DialogueContext ctx)
        {
            if (data.Encounter == EncounterFilter.FirstOnly && ctx.PreviousEncounters > 0) return false;
            if (data.Encounter == EncounterFilter.RepeatOnly && ctx.PreviousEncounters <= 0) return false;
            if (ctx.DeathCount < data.MinDeathCount) return false;
            if (ctx.CurseLevel < data.MinCurseLevel) return false;
            if (!string.IsNullOrEmpty(data.WeaponId) && !string.Equals(data.WeaponId, ctx.WeaponId, StringComparison.Ordinal)) return false;
            return true;
        }

        /// <summary>Number of active constraints; the most specific matching candidate wins.</summary>
        public static int Specificity(in DialogueConditionData data)
        {
            int n = 0;
            if (data.Encounter != EncounterFilter.Any) n++;
            if (data.MinDeathCount > 0) n += data.MinDeathCount; // higher death thresholds beat lower ones
            if (!string.IsNullOrEmpty(data.WeaponId)) n++;
            if (data.MinCurseLevel > 0) n += data.MinCurseLevel;
            return n;
        }

        /// <summary>Index of the best matching candidate (highest specificity, first wins ties), or -1.</summary>
        public static int SelectIndex(IReadOnlyList<DialogueConditionData> candidates, in DialogueContext ctx)
        {
            int best = -1;
            int bestScore = -1;
            if (candidates == null) return best;
            for (int i = 0; i < candidates.Count; i++)
            {
                DialogueConditionData c = candidates[i];
                if (!Matches(in c, in ctx)) continue;
                int score = Specificity(in c);
                if (score > bestScore) { best = i; bestScore = score; }
            }
            return best;
        }

        /// <summary>Picks the best matching dialogue from a list; null when nothing matches.</summary>
        public static DialogueDefinition Select(IReadOnlyList<DialogueDefinition> candidates, in DialogueContext ctx)
        {
            DialogueDefinition best = null;
            int bestScore = -1;
            if (candidates == null) return null;
            for (int i = 0; i < candidates.Count; i++)
            {
                DialogueDefinition d = candidates[i];
                if (d == null) continue;
                DialogueConditionData c = d.Conditions;
                if (!Matches(in c, in ctx)) continue;
                int score = Specificity(in c);
                if (score > bestScore) { best = d; bestScore = score; }
            }
            return best;
        }
    }
}
