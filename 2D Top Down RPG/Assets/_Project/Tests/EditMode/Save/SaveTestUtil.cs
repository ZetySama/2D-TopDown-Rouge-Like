using System;
using System.IO;
using EmberWick.Roguelite.Core;
using EmberWick.Roguelite.Gameplay;
using UnityEngine;

namespace EmberWick.Roguelite.Tests
{
    internal static class SaveTestUtil
    {
        public static string NewTempDir()
        {
            string dir = Path.Combine(Path.GetTempPath(), "EmberWickSaveTests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            return dir;
        }

        public static void DeleteDir(string dir)
        {
            if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir)) Directory.Delete(dir, true);
        }

        public static SaveData MakeRich(string name, int seed)
        {
            SaveData d = SaveData.CreateNew(name, "2026-01-02T03:04:05.0000000Z", new[] { "sword" });
            d.playSeconds = 1234.5;
            d.emberShards = 150 + seed;
            d.bossHearts = 2;
            d.SetAltarLevel("maxHealth", 3);
            d.SetAltarLevel("luck", 1);
            d.unlockedWeapons.Add("bow");
            d.unlockedAspects.Add("sword_ember");
            d.codex.Add("enemy:slime");
            d.seals.Add(1);
            d.highestCurse = 4;
            d.activeCurse = 2;
            d.stats.runCount = 7;
            d.stats.deathCount = 6;
            d.stats.bossKills = 1;
            d.stats.furthestBiome = 2;
            d.stats.bossBiomesKilled.Add(0);
            d.SetFlag("met_mira");
            d.hasSuspendedRun = true;
            var run = new RunState
            {
                Seed = seed, BiomeIndex = 1, CurrentNodeId = 5, PlayerHp = 55.5f, PlayerMaxHp = 120f, Gold = 77, RoomsCleared = 9,
                Rng = new RunRandomStreams(seed).GetState()
            };
            run.VisitedPath.Add(0); run.VisitedPath.Add(2); run.VisitedPath.Add(5);
            d.suspendedRun = new SuspendedRunData { run = run, playerHp = 55.5f, playerMaxHp = 120f, gold = 77, extraLifeUsed = true };
            d.suspendedRun.boons.Add(new BoonSnapshot { id = "B_AS_01", level = 2, rarity = 1 });
            d.suspendedRun.bossBiomes.Add(0);
            return d;
        }

        public static string Json(SaveData d) => JsonUtility.ToJson(d);
    }
}
