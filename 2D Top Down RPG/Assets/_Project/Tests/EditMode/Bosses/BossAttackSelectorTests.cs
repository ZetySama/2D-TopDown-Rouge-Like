using EmberWick.Roguelite.Core;
using EmberWick.Roguelite.Gameplay;
using NUnit.Framework;

namespace EmberWick.Roguelite.Tests
{
    public sealed class BossAttackSelectorTests
    {
        private const int Samples = 4000;

        [Test]
        public void EmptyOrZeroWeightsReturnMinusOne()
        {
            var selector = new BossAttackSelector();
            var rng = new RunRandom(1);
            Assert.AreEqual(-1, selector.Pick(rng, new float[0], -1));
            Assert.AreEqual(-1, selector.Pick(rng, new[] { 0f, 0f }, -1));
            Assert.AreEqual(-1, selector.Pick(rng, null, -1));
        }

        [Test]
        public void SingleEntryAlwaysPickedEvenAfterItself()
        {
            var selector = new BossAttackSelector();
            var rng = new RunRandom(2);
            for (int i = 0; i < 20; i++) Assert.AreEqual(0, selector.Pick(rng, new[] { 1f }, 0));
        }

        [Test]
        public void NeverRepeatsLastWhenAlternativesExist()
        {
            var selector = new BossAttackSelector();
            var rng = new RunRandom(3);
            var weights = new[] { 3f, 2f, 2f };
            int last = -1;
            for (int i = 0; i < Samples; i++)
            {
                int pick = selector.Pick(rng, weights, last);
                Assert.AreNotEqual(last, pick);
                last = pick;
            }
        }

        [Test]
        public void ZeroWeightEntriesAreNeverPicked()
        {
            var selector = new BossAttackSelector();
            var rng = new RunRandom(4);
            var weights = new[] { 1f, 0f, 1f };
            for (int i = 0; i < Samples; i++) Assert.AreNotEqual(1, selector.Pick(rng, weights, -1));
        }

        [Test]
        public void PicksFollowWeightsRoughly()
        {
            var selector = new BossAttackSelector();
            var rng = new RunRandom(5);
            var weights = new[] { 1f, 3f };
            int heavy = 0;
            for (int i = 0; i < Samples; i++) if (selector.Pick(rng, weights, -1) == 1) heavy++;
            float ratio = heavy / (float)Samples;
            Assert.That(ratio, Is.InRange(0.70f, 0.80f));
        }

        [Test]
        public void SameSeedGivesSameSequence()
        {
            var a = new BossAttackSelector();
            var b = new BossAttackSelector();
            var rngA = new RunRandom(99);
            var rngB = new RunRandom(99);
            var weights = new[] { 2f, 1f, 1f, 3f };
            int lastA = -1, lastB = -1;
            for (int i = 0; i < 50; i++)
            {
                lastA = a.Pick(rngA, weights, lastA);
                lastB = b.Pick(rngB, weights, lastB);
                Assert.AreEqual(lastA, lastB);
            }
        }
    }
}
