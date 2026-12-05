using EmberWick.Roguelite.Gameplay;
using NUnit.Framework;

namespace EmberWick.Roguelite.Tests.Feel
{
    public class GamepadHapticsLogicTests
    {
        [Test]
        public void Pulse_OutputsScaledMotorsUntilDurationExpires()
        {
            var haptics = new GamepadHapticsLogic();
            haptics.Pulse(0.4f, 0.8f, 0.1f);

            haptics.Tick(0.04f, true, 0.5f, out float low, out float high);
            Assert.AreEqual(0.2f, low, 1e-4f);
            Assert.AreEqual(0.4f, high, 1e-4f);
            Assert.IsTrue(haptics.IsActive);

            haptics.Tick(0.08f, true, 0.5f, out low, out high);
            Assert.AreEqual(0f, low, 1e-4f);
            Assert.AreEqual(0f, high, 1e-4f);
            Assert.IsFalse(haptics.IsActive);
        }

        [Test]
        public void OverlappingPulses_KeepStrongestMotorsAndLongestDuration()
        {
            var haptics = new GamepadHapticsLogic();
            haptics.Pulse(0.2f, 0.6f, 0.05f);
            haptics.Pulse(0.7f, 0.3f, 0.15f);

            haptics.Tick(0.02f, true, 1f, out float low, out float high);
            Assert.AreEqual(0.7f, low, 1e-4f);
            Assert.AreEqual(0.6f, high, 1e-4f);
        }

        [Test]
        public void DisallowedOutput_YieldsZeroImmediately()
        {
            var haptics = new GamepadHapticsLogic();
            haptics.Pulse(0.6f, 0.8f, 0.2f);

            haptics.Tick(0.01f, false, 1f, out float low, out float high);
            Assert.AreEqual(0f, low, 1e-4f);
            Assert.AreEqual(0f, high, 1e-4f);
        }

        [Test]
        public void Stop_ClearsActiveRumble()
        {
            var haptics = new GamepadHapticsLogic();
            haptics.Pulse(0.5f, 0.5f, 0.5f);
            haptics.Stop();

            haptics.Tick(0.01f, true, 1f, out float low, out float high);
            Assert.AreEqual(0f, low, 1e-4f);
            Assert.AreEqual(0f, high, 1e-4f);
            Assert.IsFalse(haptics.IsActive);
        }
    }
}
