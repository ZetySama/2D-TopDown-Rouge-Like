using System.Collections.Generic;
using NUnit.Framework;
using EmberWick.Roguelite.Core;

namespace EmberWick.Roguelite.Tests
{
    public class RunRandomTests
    {
        private const int SampleCount = 10000;
        private const float Tolerance = 0.03f;

        [TearDown] public void TearDown() { Services.Reset(); }

        [Test]
        public void SameSeed_SameSequence()
        {
            var a = new RunRandom(1234);
            var b = new RunRandom(1234);
            for (int i = 0; i < 100; i++) Assert.AreEqual(a.NextULong(), b.NextULong());
        }

        [Test]
        public void DifferentSeed_DifferentSequence()
        {
            var a = new RunRandom(1);
            var b = new RunRandom(2);
            Assert.AreNotEqual(a.NextULong(), b.NextULong());
        }

        [Test]
        public void RangesStayInBounds()
        {
            var r = new RunRandom(7);
            for (int i = 0; i < SampleCount; i++)
            {
                int n = r.Range(3, 8);
                Assert.IsTrue(n >= 3 && n < 8);
                float f = r.Range(-1f, 1f);
                Assert.IsTrue(f >= -1f && f < 1f);
                float u = r.NextFloat();
                Assert.IsTrue(u >= 0f && u < 1f);
            }
            Assert.AreEqual(5, r.Range(5, 5));
        }

        [Test]
        public void State_RoundTrip_ContinuesSequence()
        {
            var r = new RunRandom(99);
            for (int i = 0; i < 10; i++) r.NextULong();
            RunRandomState state = r.GetState();
            ulong expected = r.NextULong();
            var other = new RunRandom(0);
            other.SetState(state);
            Assert.AreEqual(expected, other.NextULong());
        }

        [Test]
        public void Streams_AreIndependent()
        {
            var s1 = new RunRandomStreams(42);
            var s2 = new RunRandomStreams(42);
            ulong lootFirst = s1.Loot.NextULong();
            for (int i = 0; i < 50; i++) s2.Combat.NextULong();
            Assert.AreEqual(lootFirst, s2.Loot.NextULong());
            Assert.AreNotEqual(new RunRandomStreams(42).Rooms.NextULong(), new RunRandomStreams(42).Loot.NextULong());
        }

        [Test]
        public void WeightedIndex_MatchesDistribution()
        {
            var weights = new List<float> { 1f, 2f, 7f };
            var counts = new int[3];
            var r = new RunRandom(2024);
            for (int i = 0; i < SampleCount; i++) counts[r.WeightedIndex(weights)]++;
            Assert.AreEqual(0.1f, counts[0] / (float)SampleCount, Tolerance);
            Assert.AreEqual(0.2f, counts[1] / (float)SampleCount, Tolerance);
            Assert.AreEqual(0.7f, counts[2] / (float)SampleCount, Tolerance);
        }

        [Test]
        public void WeightedIndex_EmptyOrZero_ReturnsMinusOne()
        {
            var r = new RunRandom(1);
            Assert.AreEqual(-1, r.WeightedIndex(new List<float>()));
            Assert.AreEqual(-1, r.WeightedIndex(new List<float> { 0f, 0f }));
        }

        [Test]
        public void Shuffle_KeepsElementsAndIsDeterministic()
        {
            var a = new List<int> { 1, 2, 3, 4, 5, 6, 7, 8 };
            var b = new List<int>(a);
            new RunRandom(5).Shuffle(a);
            new RunRandom(5).Shuffle(b);
            CollectionAssert.AreEqual(a, b);
            CollectionAssert.AreEquivalent(new[] { 1, 2, 3, 4, 5, 6, 7, 8 }, a);
        }

        [Test]
        public void Chance_Extremes()
        {
            var r = new RunRandom(3);
            for (int i = 0; i < 100; i++)
            {
                Assert.IsFalse(r.Chance(0f));
                Assert.IsTrue(r.Chance(1f));
            }
        }
    }
}
