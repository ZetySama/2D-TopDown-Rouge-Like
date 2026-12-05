using EmberWick.Roguelite.Core;
using EmberWick.Roguelite.Gameplay;
using NUnit.Framework;

namespace EmberWick.Roguelite.Tests
{
    public class WaveProgressTests
    {
        private static WaveProgress Create(params int[] sizes)
        {
            var p = new WaveProgress();
            p.Configure(sizes);
            return p;
        }

        [Test]
        public void NotCleared_BeforeStart()
        {
            var p = Create(2);
            Assert.IsFalse(p.Started);
            Assert.IsFalse(p.IsCleared);
            Assert.IsTrue(p.CanAdvance(0));
        }

        [Test]
        public void SingleWave_ClearsOnLastKill()
        {
            var p = Create(2);
            p.BeginNextWave();
            p.NotifySpawnStarted();
            p.NotifySpawnStarted();
            Assert.IsFalse(p.NotifyKilled());
            Assert.IsTrue(p.NotifyKilled());
            Assert.IsTrue(p.IsCleared);
        }

        [Test]
        public void NotCleared_WhileEnemiesStillToSpawn()
        {
            var p = Create(3);
            p.BeginNextWave();
            p.NotifySpawnStarted();
            Assert.IsFalse(p.NotifyKilled());
            Assert.IsFalse(p.IsCleared);
            Assert.AreEqual(2, p.RemainingToSpawnInWave);
        }

        [Test]
        public void MultiWave_AdvancesOnlyWhenCurrentFullySpawnedAndCleared()
        {
            var p = Create(1, 2);
            p.BeginNextWave();
            Assert.IsFalse(p.CanAdvance(0), "wave 0 not spawned yet");
            p.NotifySpawnStarted();
            Assert.IsFalse(p.CanAdvance(0), "enemy alive");
            Assert.IsFalse(p.NotifyKilled(), "more waves remain, room not cleared");
            Assert.IsTrue(p.CanAdvance(0));
            Assert.IsTrue(p.BeginNextWave());
            p.NotifySpawnStarted();
            p.NotifySpawnStarted();
            p.NotifyKilled();
            Assert.IsTrue(p.NotifyKilled());
            Assert.AreEqual(3, p.TotalKilled);
        }

        [Test]
        public void AdvanceThreshold_AllowsEarlyNextWave()
        {
            var p = Create(2, 1);
            p.BeginNextWave();
            p.NotifySpawnStarted();
            p.NotifySpawnStarted();
            p.NotifyKilled();
            Assert.IsFalse(p.CanAdvance(0));
            Assert.IsTrue(p.CanAdvance(1));
        }

        [Test]
        public void CanSpawn_RespectsSimultaneousCap()
        {
            var p = Create(6);
            p.BeginNextWave();
            for (int i = 0; i < 5; i++) { Assert.IsTrue(p.CanSpawn(5)); p.NotifySpawnStarted(); }
            Assert.IsFalse(p.CanSpawn(5));
            p.NotifyKilled();
            Assert.IsTrue(p.CanSpawn(5));
        }

        [Test]
        public void BeginNextWave_FalseWhenNoneLeft()
        {
            var p = Create(1);
            Assert.IsTrue(p.BeginNextWave());
            Assert.IsFalse(p.BeginNextWave());
        }

        [Test]
        public void ExtraKills_AreIgnored()
        {
            var p = Create(1);
            p.BeginNextWave();
            Assert.IsFalse(p.NotifyKilled());
            Assert.AreEqual(0, p.TotalKilled);
        }

        [Test]
        public void Reset_ClearsEverything()
        {
            var p = Create(1);
            p.BeginNextWave();
            p.NotifySpawnStarted();
            p.Reset();
            Assert.IsFalse(p.Started);
            Assert.AreEqual(0, p.Alive);
        }
    }
}
