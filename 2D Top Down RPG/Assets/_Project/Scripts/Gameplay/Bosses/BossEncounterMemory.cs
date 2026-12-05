using System.Collections.Generic;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>
    /// Session-only record of boss encounters and deaths (drives repeat intros and conditional dialogue).
    /// Static on purpose: Phase 6 moves this into the save system. Not persisted anywhere.
    /// </summary>
    public static class BossEncounterMemory
    {
        private static readonly Dictionary<string, int> Encounters = new Dictionary<string, int>();
        private static readonly Dictionary<string, int> Deaths = new Dictionary<string, int>();

        /// <summary>Weapon / curse info a future meta layer can set; empty / 0 when unknown.</summary>
        public static string CurrentWeaponId { get; set; } = string.Empty;
        public static int CurrentCurseLevel { get; set; }

        public static int GetEncounters(string bossId) => Get(Encounters, bossId);
        public static int GetDeaths(string bossId) => Get(Deaths, bossId);
        public static void RegisterEncounter(string bossId) => Increment(Encounters, bossId);
        public static void RegisterDeath(string bossId) => Increment(Deaths, bossId);

        public static void Reset()
        {
            Encounters.Clear();
            Deaths.Clear();
            CurrentWeaponId = string.Empty;
            CurrentCurseLevel = 0;
        }

        /// <summary>Builds a dialogue context for a boss from the recorded history (first encounter when nothing is known).</summary>
        public static DialogueContext CreateContext(string bossId)
        {
            return new DialogueContext
            {
                PreviousEncounters = GetEncounters(bossId),
                DeathCount = GetDeaths(bossId),
                WeaponId = CurrentWeaponId ?? string.Empty,
                CurseLevel = CurrentCurseLevel
            };
        }

        private static int Get(Dictionary<string, int> map, string id) => id != null && map.TryGetValue(id, out int n) ? n : 0;

        private static void Increment(Dictionary<string, int> map, string id)
        {
            if (string.IsNullOrEmpty(id)) return;
            map[id] = Get(map, id) + 1;
        }
    }
}
