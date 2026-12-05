using EmberWick.Roguelite.Audio;
using NUnit.Framework;

namespace EmberWick.Roguelite.Tests.Audio
{
    public class SfxThrottleTests
    {
        [Test] public void FirstPlay_Allowed()
            => Assert.IsTrue(new SfxThrottle().TryPlay(1, 0, 1.0, 0.05f, 4));

        [Test] public void WithinMinInterval_Blocked()
        {
            var t = new SfxThrottle();
            Assert.IsTrue(t.TryPlay(1, 0.0, 1.0, 0.05f, 4));
            Assert.IsFalse(t.TryPlay(1, 0.03, 1.0, 0.05f, 4));
            Assert.IsTrue(t.TryPlay(1, 0.06, 1.0, 0.05f, 4));
        }

        [Test] public void MaxConcurrent_Blocks_ThenFreesWhenClipEnds()
        {
            var t = new SfxThrottle();
            for (int i = 0; i < 4; i++) Assert.IsTrue(t.TryPlay(1, i * 0.1, 1.0, 0.05f, 4));
            Assert.IsFalse(t.TryPlay(1, 0.5, 1.0, 0.05f, 4));
            Assert.IsTrue(t.TryPlay(1, 1.05, 1.0, 0.05f, 4));
        }

        [Test] public void KeysAreIndependent()
        {
            var t = new SfxThrottle();
            Assert.IsTrue(t.TryPlay(1, 0, 1.0, 0.5f, 1));
            Assert.IsTrue(t.TryPlay(2, 0, 1.0, 0.5f, 1));
        }

        [Test] public void ActiveCount_TracksEndTimes()
        {
            var t = new SfxThrottle();
            t.TryPlay(1, 0, 1.0, 0f, 4);
            Assert.AreEqual(1, t.ActiveCount(1, 0.5));
            Assert.AreEqual(0, t.ActiveCount(1, 1.5));
        }
    }
}
