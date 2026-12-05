using NUnit.Framework;
using EmberWick.Roguelite.Core;

namespace EmberWick.Roguelite.Tests
{
    public class EventBusTests
    {
        private struct TestEvent : IEvent { public int Value; }

        private int _sum;
        private int _calls;

        [SetUp] public void SetUp() { EventBus<TestEvent>.Clear(); _sum = 0; _calls = 0; }
        [TearDown] public void TearDown() { Services.Reset(); EventBus<TestEvent>.Clear(); }

        private void Handler(TestEvent e) { _sum += e.Value; _calls++; }

        [Test]
        public void SubscribeRaise_DeliversPayload()
        {
            EventBus<TestEvent>.Subscribe(Handler);
            EventBus<TestEvent>.Raise(new TestEvent { Value = 5 });
            Assert.AreEqual(5, _sum);
        }

        [Test]
        public void Unsubscribe_StopsDelivery()
        {
            EventBus<TestEvent>.Subscribe(Handler);
            EventBus<TestEvent>.Unsubscribe(Handler);
            EventBus<TestEvent>.Raise(new TestEvent { Value = 5 });
            Assert.AreEqual(0, _calls);
        }

        [Test]
        public void DuplicateSubscribe_IsIgnored()
        {
            EventBus<TestEvent>.Subscribe(Handler);
            EventBus<TestEvent>.Subscribe(Handler);
            EventBus<TestEvent>.Raise(new TestEvent { Value = 1 });
            Assert.AreEqual(1, _calls);
        }

        [Test]
        public void UnsubscribeDuringRaise_IsSafe()
        {
            void SelfRemoving(TestEvent e) { _calls++; EventBus<TestEvent>.Unsubscribe(Handler); }
            EventBus<TestEvent>.Subscribe(SelfRemoving);
            EventBus<TestEvent>.Subscribe(Handler);
            Assert.DoesNotThrow(() => EventBus<TestEvent>.Raise(new TestEvent { Value = 1 }));
            // Snapshot semantics: removal takes effect on the next raise.
            _calls = 0;
            EventBus<TestEvent>.Raise(new TestEvent { Value = 1 });
            EventBus<TestEvent>.Unsubscribe(SelfRemoving);
            Assert.AreEqual(1, _calls);
        }

        [Test]
        public void ClearAll_RemovesHandlers()
        {
            EventBus<TestEvent>.Subscribe(Handler);
            EventBusRegistry.ClearAll();
            EventBus<TestEvent>.Raise(new TestEvent { Value = 1 });
            Assert.AreEqual(0, _calls);
            Assert.AreEqual(0, EventBus<TestEvent>.HandlerCount);
        }
    }
}
