using NUnit.Framework;
using EmberWick.Roguelite.Core;

namespace EmberWick.Roguelite.Tests
{
    public class GameTimerTests
    {
        private const float Epsilon = 0.0001f;

        [TearDown] public void TearDown() { Services.Reset(); }

        [Test]
        public void Tick_FinishesOnceAndTracksProgress()
        {
            var t = new GameTimer();
            t.Start(1f);
            Assert.IsFalse(t.Tick(0.4f));
            Assert.AreEqual(0.6f, t.Remaining, Epsilon);
            Assert.AreEqual(0.4f, t.Normalized, Epsilon);
            Assert.IsTrue(t.Tick(0.7f));
            Assert.AreEqual(0f, t.Remaining, Epsilon);
            Assert.AreEqual(1f, t.Normalized, Epsilon);
            Assert.IsFalse(t.IsRunning);
            Assert.IsFalse(t.Tick(1f));
        }

        [Test]
        public void NotStarted_NeverFinishes()
        {
            var t = new GameTimer();
            Assert.IsFalse(t.Tick(5f));
        }

        [Test]
        public void ZeroDuration_FinishesOnFirstTick()
        {
            var t = new GameTimer();
            t.Start(0f);
            Assert.IsTrue(t.Tick(0.01f));
        }

        [Test]
        public void Stop_HaltsTimer()
        {
            var t = new GameTimer();
            t.Start(1f);
            t.Stop();
            Assert.IsFalse(t.Tick(2f));
        }
    }
}
