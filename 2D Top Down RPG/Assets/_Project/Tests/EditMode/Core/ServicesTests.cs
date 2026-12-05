using System;
using NUnit.Framework;
using EmberWick.Roguelite.Core;

namespace EmberWick.Roguelite.Tests
{
    public class ServicesTests
    {
        private sealed class FakeTime : ITimeService
        {
            public bool IsPaused => false;
            public bool IsInHitstop => false;
            public void RequestHitstop(float seconds) { }
            public void RequestSlowMotion(float timeScale, float seconds) { }
            public void SetPaused(bool paused) { }
            public void ClearAll() { }
        }

        [TearDown] public void TearDown() { Services.Reset(); }

        [Test]
        public void RegisterGet_ReturnsSameInstance()
        {
            var fake = new FakeTime();
            Services.Register<ITimeService>(fake);
            Assert.AreSame(fake, Services.Get<ITimeService>());
            Assert.IsTrue(Services.Has<ITimeService>());
            Assert.IsTrue(Services.TryGet(out ITimeService found));
            Assert.AreSame(fake, found);
        }

        [Test]
        public void Reset_ClearsServices()
        {
            Services.Register<ITimeService>(new FakeTime());
            Services.Reset();
            Assert.IsFalse(Services.Has<ITimeService>());
            Assert.IsFalse(Services.TryGet(out ITimeService _));
        }

        [Test]
        public void Get_Missing_Throws()
        {
            Assert.Throws<InvalidOperationException>(() => Services.Get<ITimeService>());
        }

        [Test]
        public void Unregister_OnlyRemovesMatchingInstance()
        {
            var a = new FakeTime();
            var b = new FakeTime();
            Services.Register<ITimeService>(a);
            Services.Unregister<ITimeService>(b);
            Assert.IsTrue(Services.Has<ITimeService>());
            Services.Unregister<ITimeService>(a);
            Assert.IsFalse(Services.Has<ITimeService>());
        }
    }
}
