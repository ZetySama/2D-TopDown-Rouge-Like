using EmberWick.Roguelite.Core;
using EmberWick.Roguelite.Gameplay;
using NUnit.Framework;

namespace EmberWick.Roguelite.Tests
{
    public class DamageCalculatorTests
    {
        [Test]
        public void NoCrit_AppliesMultipliers()
        {
            float amount = DamageCalculator.ComputeAmount(20f, 1.7f, 1f, 0.05f, 1.75f, () => 0.9f, out bool crit);
            Assert.IsFalse(crit);
            Assert.AreEqual(34f, amount);
        }

        [Test]
        public void Crit_WhenRollBelowChance()
        {
            float amount = DamageCalculator.ComputeAmount(20f, 1f, 1f, 0.05f, 1.75f, () => 0.01f, out bool crit);
            Assert.IsTrue(crit);
            Assert.AreEqual(35f, amount);
        }

        [Test]
        public void ZeroChance_NeverCrits()
        {
            DamageCalculator.ComputeAmount(20f, 1f, 1f, 0f, 2f, () => 0f, out bool crit);
            Assert.IsFalse(crit);
        }

        [Test]
        public void StatMultiplier_Scales()
        {
            float amount = DamageCalculator.ComputeAmount(20f, 1f, 2f, 0f, 1f, () => 0.5f, out _);
            Assert.AreEqual(40f, amount);
        }

        [Test]
        public void Build_SetsCriticalFlagAndTeam()
        {
            DamageInfo info = DamageCalculator.Build(20f, 1f, 1f, 1f, 2f, () => 0f, Team.Player, null, 3f, 1.5f, DamageFlags.Heavy);
            Assert.IsTrue(info.IsCritical);
            Assert.IsTrue(info.IsHeavy);
            Assert.AreEqual(40f, info.Amount);
            Assert.AreEqual(Team.Player, info.SourceTeam);
            Assert.AreEqual(1.5f, info.HitstopScale);
        }
    }
}
