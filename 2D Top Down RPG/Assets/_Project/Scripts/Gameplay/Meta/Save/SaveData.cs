using System;
using System.Collections.Generic;
using EmberWick.Roguelite.Core;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>Purchased tier of one altar upgrade (JsonUtility cannot store dictionaries).</summary>
    [Serializable]
    public struct AltarLevelEntry
    {
        public string id;
        public int level;
    }

    /// <summary>One boon owned when the run was suspended.</summary>
    [Serializable]
    public struct BoonSnapshot
    {
        public string id;
        public int level;
        public int rarity;
    }

    /// <summary>Lifetime statistics of a profile.</summary>
    [Serializable]
    public sealed class SaveStats
    {
        public int runCount;
        public int deathCount;
        public int victoryCount;
        public int bossKills;
        public int roomsCleared;
        public int furthestBiome;
        /// <summary>Biome indices whose boss was defeated at least once (first-kill rewards).</summary>
        public List<int> bossBiomesKilled = new List<int>();
    }

    /// <summary>Everything needed to continue a run after quitting: run state, player hp, boons, rng (inside RunState), extra life flag.</summary>
    [Serializable]
    public sealed class SuspendedRunData
    {
        public RunState run = new RunState();
        public float playerHp;
        public float playerMaxHp;
        public int gold;
        public bool extraLifeUsed;
        public List<BoonSnapshot> boons = new List<BoonSnapshot>();
        // Run tally (summary and shard payout survive a resume).
        public float elapsedSeconds;
        public int elitesKilled;
        public float damageDealt;
        public int firstTimeBossKills;
        public bool heartPending;
        public List<int> bossBiomes = new List<int>();
    }

    /// <summary>
    /// Root of a slot file (slot_{n}.json). Public fields on purpose: JsonUtility DTO. <see cref="saveVersion"/> drives
    /// <see cref="SaveMigrations"/>; add new fields with safe defaults and bump the version when semantics change.
    /// </summary>
    [Serializable]
    public sealed class SaveData
    {
        public const int CurrentVersion = 1;

        public int saveVersion = CurrentVersion;
        public string profileName = string.Empty;
        public string createdIso = string.Empty;
        public double playSeconds;
        public string lastPlayedIso = string.Empty;

        public int emberShards;
        public int bossHearts;

        public List<AltarLevelEntry> altarLevels = new List<AltarLevelEntry>();
        public List<string> unlockedWeapons = new List<string>();
        public List<string> unlockedAspects = new List<string>();
        /// <summary>Codex discoveries stored as "category:id".</summary>
        public List<string> codex = new List<string>();
        public List<int> seals = new List<int>();
        public int highestCurse;
        /// <summary>Number of curse levels the player currently has switched on (affects reward multiplier).</summary>
        public int activeCurse;

        public SaveStats stats = new SaveStats();
        public List<string> dialogueFlags = new List<string>();

        public bool hasSuspendedRun;
        public SuspendedRunData suspendedRun = new SuspendedRunData();

        /// <summary>Fresh profile.</summary>
        public static SaveData CreateNew(string profileName, string nowIso, IReadOnlyList<string> startingWeapons)
        {
            var data = new SaveData { profileName = profileName ?? string.Empty, createdIso = nowIso ?? string.Empty, lastPlayedIso = nowIso ?? string.Empty };
            if (startingWeapons != null) for (int i = 0; i < startingWeapons.Count; i++) data.unlockedWeapons.Add(startingWeapons[i]);
            return data;
        }

        public int GetAltarLevel(string id)
        {
            for (int i = 0; i < altarLevels.Count; i++) if (altarLevels[i].id == id) return altarLevels[i].level;
            return 0;
        }

        public void SetAltarLevel(string id, int level)
        {
            for (int i = 0; i < altarLevels.Count; i++)
            {
                if (altarLevels[i].id != id) continue;
                altarLevels[i] = new AltarLevelEntry { id = id, level = level };
                return;
            }
            altarLevels.Add(new AltarLevelEntry { id = id, level = level });
        }

        public int GetCurrency(Currency currency)
        {
            switch (currency)
            {
                case Currency.EmberShards: return emberShards;
                case Currency.BossHearts: return bossHearts;
                default: return 0;
            }
        }

        public void SetCurrency(Currency currency, int amount)
        {
            if (currency == Currency.EmberShards) emberShards = amount;
            else if (currency == Currency.BossHearts) bossHearts = amount;
        }

        public bool HasFlag(string flag) => dialogueFlags.Contains(flag);

        public void SetFlag(string flag)
        {
            if (!string.IsNullOrEmpty(flag) && !dialogueFlags.Contains(flag)) dialogueFlags.Add(flag);
        }

        /// <summary>Adds a unique entry; returns true when it was new.</summary>
        public static bool AddUnique(List<string> list, string value)
        {
            if (string.IsNullOrEmpty(value) || list.Contains(value)) return false;
            list.Add(value);
            return true;
        }

        /// <summary>Average of the available progress ratios (altar tiers, weapons, codex) in percent.</summary>
        public float ComputeCompletion(int altarTierTotal, int weaponTotal, int codexTotal)
        {
            float sum = 0f;
            int parts = 0;
            if (altarTierTotal > 0)
            {
                int bought = 0;
                for (int i = 0; i < altarLevels.Count; i++) bought += altarLevels[i].level;
                sum += Math.Min(1f, (float)bought / altarTierTotal);
                parts++;
            }
            if (weaponTotal > 0) { sum += Math.Min(1f, (float)unlockedWeapons.Count / weaponTotal); parts++; }
            if (codexTotal > 0) { sum += Math.Min(1f, (float)codex.Count / codexTotal); parts++; }
            return parts == 0 ? 0f : sum / parts * 100f;
        }
    }
}
