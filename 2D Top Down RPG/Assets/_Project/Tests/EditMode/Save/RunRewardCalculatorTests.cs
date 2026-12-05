using EmberWick.Roguelite.Gameplay;
using NUnit.Framework;

namespace EmberWick.Roguelite.Tests
{
    public class RunRewardCalculatorTests
    {
        private readonly RunRewardCalculator _calc = new RunRewardCalculator(new EconomySettings());

        [Test]
        public void EmptyRun_GivesNothing()
        {
            Assert.AreEqual(0, _calc.Calculate(default).Shards);
        }

        [Test]
        public void RoomsOnly_ThreePerRoom()
        {
            Assert.AreEqual(30, _calc.Calculate(new RunRewardInput { RoomsCleared = 10 }).Shards);
        }

        [Test]
        public void ElitesAndBosses_AddBonuses()
        {
            RunRewardResult r = _calc.Calculate(new RunRewardInput { RoomsCleared = 5, ElitesKilled = 2, BossesKilled = 1 });
            Assert.AreEqual(5 * 3 + 2 * 10 + 30, r.Shards);
        }

        [Test]
        public void FirstBossKill_AddsBonus()
        {
            RunRewardResult r = _calc.Calculate(new RunRewardInput { BossesKilled = 1, FirstTimeBossKills = 1 });
            Assert.AreEqual(30 + 60, r.Shards);
        }

        [Test]
        public void Victory_AddsBonus()
        {
            Assert.AreEqual(80, _calc.Calculate(new RunRewardInput { Victory = true }).Shards);
        }

        [Test]
        public void CurseLevels_AddTenPercentEach()
        {
            RunRewardResult r = _calc.Calculate(new RunRewardInput { RoomsCleared = 100, ActiveCurseLevels = 3 });
            Assert.AreEqual(300, r.BaseShards);
            Assert.AreEqual(1.3f, r.CurseMultiplier, 1e-5f);
            Assert.AreEqual(390, r.Shards);
        }

        [Test]
        public void NegativeInputs_AreClamped()
        {
            Assert.AreEqual(0, _calc.Calculate(new RunRewardInput { RoomsCleared = -5, ElitesKilled = -1, ActiveCurseLevels = -2 }).Shards);
        }
    }
}
