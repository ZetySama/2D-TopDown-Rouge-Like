using System;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>What happened in a run, as far as rewards care.</summary>
    public struct RunRewardInput
    {
        public int RoomsCleared;
        public int ElitesKilled;
        public int BossesKilled;
        /// <summary>Bosses killed for the first time on this profile.</summary>
        public int FirstTimeBossKills;
        public bool Victory;
        /// <summary>Number of active curse levels.</summary>
        public int ActiveCurseLevels;
    }

    public struct RunRewardResult
    {
        public int BaseShards;
        public float CurseMultiplier;
        public int Shards;
    }

    /// <summary>Plain C# Ember Shard payout of a finished run (GDD 11.4): rooms, elites, bosses, victory, curse multiplier.</summary>
    public sealed class RunRewardCalculator
    {
        private readonly EconomySettings _economy;

        public RunRewardCalculator(EconomySettings economy) { _economy = economy ?? new EconomySettings(); }

        public RunRewardResult Calculate(in RunRewardInput input)
        {
            int baseShards = Math.Max(0, input.RoomsCleared) * _economy.ShardsPerRoom
                           + Math.Max(0, input.ElitesKilled) * _economy.ShardsPerElite
                           + Math.Max(0, input.BossesKilled) * _economy.ShardsPerBoss
                           + Math.Max(0, input.FirstTimeBossKills) * _economy.ShardsFirstBossKill
                           + (input.Victory ? _economy.ShardsVictory : 0);
            float multiplier = 1f + Math.Max(0, input.ActiveCurseLevels) * _economy.CurseBonusPerLevel;
            return new RunRewardResult
            {
                BaseShards = baseShards,
                CurseMultiplier = multiplier,
                Shards = (int)Math.Round(baseShards * multiplier, MidpointRounding.AwayFromZero)
            };
        }
    }
}
