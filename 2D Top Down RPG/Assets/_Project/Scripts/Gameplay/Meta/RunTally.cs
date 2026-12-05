using System.Collections.Generic;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>Per-run counters (elites, bosses, damage, killer) collected from events by the flow controller.</summary>
    public sealed class RunTally
    {
        private readonly List<int> _bossBiomes = new List<int>(4);

        public int ElitesKilled { get; private set; }
        public int BossesKilled => _bossBiomes.Count;
        public int FirstTimeBossKills { get; private set; }
        public bool HeartPending { get; private set; }
        public float DamageDealt { get; private set; }
        public string KilledBy { get; private set; } = string.Empty;
        public float StartTime { get; set; }
        /// <summary>Time already played before this session (resumed run).</summary>
        public float CarriedSeconds { get; set; }
        public int ActiveCurseLevels { get; set; }

        public void Reset()
        {
            _bossBiomes.Clear();
            ElitesKilled = 0; FirstTimeBossKills = 0; HeartPending = false; DamageDealt = 0f; KilledBy = string.Empty;
            StartTime = 0f; CarriedSeconds = 0f;
        }

        public void AddElite() => ElitesKilled++;
        public void AddDamage(float amount) { if (amount > 0f) DamageDealt += amount; }
        public void SetKiller(string name) { if (!string.IsNullOrEmpty(name)) KilledBy = name; }

        /// <summary>Registers a boss kill. <paramref name="firstEver"/> grants the first-kill bonus and one Boss Heart.</summary>
        public void AddBoss(int biomeIndex, bool firstEver)
        {
            if (_bossBiomes.Contains(biomeIndex)) return;
            _bossBiomes.Add(biomeIndex);
            if (!firstEver) return;
            FirstTimeBossKills++;
            HeartPending = true;
        }

        public bool ConsumeHeart()
        {
            if (!HeartPending) return false;
            HeartPending = false;
            return true;
        }

        /// <summary>Copies the counters into a suspended-run record.</summary>
        public void Export(SuspendedRunData dest, float now)
        {
            dest.elapsedSeconds = ElapsedSeconds(now);
            dest.elitesKilled = ElitesKilled;
            dest.damageDealt = DamageDealt;
            dest.firstTimeBossKills = FirstTimeBossKills;
            dest.heartPending = HeartPending;
            dest.bossBiomes.Clear();
            dest.bossBiomes.AddRange(_bossBiomes);
        }

        /// <summary>Restores counters from a suspended run; the clock restarts at <paramref name="now"/>.</summary>
        public void Import(SuspendedRunData src, float now)
        {
            Reset();
            StartTime = now;
            CarriedSeconds = src.elapsedSeconds;
            ElitesKilled = src.elitesKilled;
            DamageDealt = src.damageDealt;
            FirstTimeBossKills = src.firstTimeBossKills;
            HeartPending = src.heartPending;
            _bossBiomes.AddRange(src.bossBiomes);
        }

        public float ElapsedSeconds(float now) => CarriedSeconds + (now > StartTime ? now - StartTime : 0f);
    }
}
