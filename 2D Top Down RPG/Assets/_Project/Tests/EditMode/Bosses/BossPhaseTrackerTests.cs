using EmberWick.Roguelite.Gameplay;
using NUnit.Framework;

namespace EmberWick.Roguelite.Tests
{
    public sealed class BossPhaseTrackerTests
    {
        private static BossPhaseTracker Create()
        {
            var tracker = new BossPhaseTracker();
            tracker.Configure(new[] { 0.66f, 0.33f });
            return tracker;
        }

        [Test]
        public void StartsInPhaseZeroWithThreePhases()
        {
            BossPhaseTracker tracker = Create();
            Assert.AreEqual(0, tracker.Phase);
            Assert.AreEqual(3, tracker.PhaseCount);
        }

        [Test]
        public void StaysInPhaseAboveThreshold()
        {
            BossPhaseTracker tracker = Create();
            Assert.IsFalse(tracker.Update(0.9f, out _));
            Assert.IsFalse(tracker.Update(0.67f, out _));
            Assert.AreEqual(0, tracker.Phase);
        }

        [Test]
        public void EntersPhaseOneExactlyAtThreshold()
        {
            BossPhaseTracker tracker = Create();
            Assert.IsTrue(tracker.Update(0.66f, out int previous));
            Assert.AreEqual(0, previous);
            Assert.AreEqual(1, tracker.Phase);
        }

        [Test]
        public void TransitionFiresOnlyOncePerThreshold()
        {
            BossPhaseTracker tracker = Create();
            Assert.IsTrue(tracker.Update(0.6f, out _));
            Assert.IsFalse(tracker.Update(0.5f, out _));
            Assert.IsTrue(tracker.Update(0.3f, out int previous));
            Assert.AreEqual(1, previous);
            Assert.AreEqual(2, tracker.Phase);
            Assert.IsFalse(tracker.Update(0.1f, out _));
        }

        [Test]
        public void BigHitSkipsToDeepestCrossedPhase()
        {
            BossPhaseTracker tracker = Create();
            Assert.IsTrue(tracker.Update(0.2f, out int previous));
            Assert.AreEqual(0, previous);
            Assert.AreEqual(2, tracker.Phase);
        }

        [Test]
        public void HealingNeverGoesBackAPhase()
        {
            BossPhaseTracker tracker = Create();
            tracker.Update(0.5f, out _);
            Assert.IsFalse(tracker.Update(0.9f, out _));
            Assert.AreEqual(1, tracker.Phase);
        }

        [Test]
        public void ResetReturnsToPhaseZero()
        {
            BossPhaseTracker tracker = Create();
            tracker.Update(0.1f, out _);
            tracker.Reset();
            Assert.AreEqual(0, tracker.Phase);
        }

        [Test]
        public void NoThresholdsMeansSinglePhase()
        {
            var tracker = new BossPhaseTracker();
            tracker.Configure(null);
            Assert.AreEqual(1, tracker.PhaseCount);
            Assert.IsFalse(tracker.Update(0f, out _));
        }
    }
}
