using EmberWick.Roguelite.Gameplay;
using NUnit.Framework;

namespace EmberWick.Roguelite.Tests
{
    public class InputBufferTests
    {
        [Test]
        public void ConsumeWithinWindow_Succeeds_Once()
        {
            var buffer = new InputBuffer(2, 0.15f);
            buffer.Record(0, 1f);
            Assert.IsTrue(buffer.TryConsume(0, 1.1f));
            Assert.IsFalse(buffer.TryConsume(0, 1.1f));
        }

        [Test]
        public void ExpiredPress_IsRejected()
        {
            var buffer = new InputBuffer(2, 0.15f);
            buffer.Record(1, 1f);
            Assert.IsFalse(buffer.TryConsume(1, 1.2f));
        }

        [Test]
        public void WindowOverride_Applies()
        {
            var buffer = new InputBuffer(1, 0.15f);
            buffer.Record(0, 1f);
            Assert.IsFalse(buffer.Peek(0, 1.12f, 0.1f));
            Assert.IsTrue(buffer.Peek(0, 1.12f));
        }

        [Test]
        public void Clear_RemovesPresses()
        {
            var buffer = new InputBuffer(1, 0.15f);
            buffer.Record(0, 1f);
            buffer.Clear();
            Assert.IsFalse(buffer.Peek(0, 1f));
        }
    }
}
