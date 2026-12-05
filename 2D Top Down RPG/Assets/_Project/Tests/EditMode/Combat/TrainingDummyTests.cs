using EmberWick.Roguelite.Gameplay;
using NUnit.Framework;

namespace EmberWick.Roguelite.Tests
{
    public class TrainingDummyTests
    {
        [Test]
        public void Timer_FiresOnceAfterDelay()
        {
            var t = new RespawnTimer();
            t.Begin(1.5f);
            Assert.IsTrue(t.IsRunning);
            Assert.IsFalse(t.Tick(1.0f));
            Assert.IsTrue(t.Tick(0.5f));
            Assert.IsFalse(t.IsRunning);
            Assert.IsFalse(t.Tick(1f));
        }

        [Test]
        public void Timer_NotRunningNeverFires()
        {
            var t = new RespawnTimer();
            Assert.IsFalse(t.Tick(10f));
        }

        [Test]
        public void Timer_CancelStopsIt()
        {
            var t = new RespawnTimer();
            t.Begin(1f);
            t.Cancel();
            Assert.IsFalse(t.Tick(5f));
        }

        [Test]
        public void Timer_RestartResetsCountdown()
        {
            var t = new RespawnTimer();
            t.Begin(1f);
            t.Tick(0.9f);
            t.Begin(1f);
            Assert.IsFalse(t.Tick(0.5f));
            Assert.IsTrue(t.Tick(0.5f));
        }
    }
}
