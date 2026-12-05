using System;
using NUnit.Framework;
using EmberWick.Roguelite.Core;

namespace EmberWick.Roguelite.Tests
{
    public class EasingTests
    {
        private const float Epsilon = 0.0001f;

        [TearDown] public void TearDown() { Services.Reset(); }

        [Test]
        public void AllEases_MapEndpoints()
        {
            foreach (EaseType ease in Enum.GetValues(typeof(EaseType)))
            {
                Assert.AreEqual(0f, Easing.Evaluate(ease, 0f), Epsilon, ease + " at 0");
                Assert.AreEqual(1f, Easing.Evaluate(ease, 1f), Epsilon, ease + " at 1");
            }
        }

        [Test]
        public void Linear_IsIdentity()
        {
            Assert.AreEqual(0.3f, Easing.Evaluate(EaseType.Linear, 0.3f), Epsilon);
        }

        [Test]
        public void QuadAndCubic_Midpoints()
        {
            Assert.AreEqual(0.25f, Easing.Evaluate(EaseType.InQuad, 0.5f), Epsilon);
            Assert.AreEqual(0.75f, Easing.Evaluate(EaseType.OutQuad, 0.5f), Epsilon);
            Assert.AreEqual(0.5f, Easing.Evaluate(EaseType.InOutQuad, 0.5f), Epsilon);
            Assert.AreEqual(0.5f, Easing.Evaluate(EaseType.InOutCubic, 0.5f), Epsilon);
        }

        [Test]
        public void OutBack_Overshoots()
        {
            Assert.Greater(Easing.Evaluate(EaseType.OutBack, 0.7f), 1f);
        }

        [Test]
        public void InputIsClamped()
        {
            Assert.AreEqual(1f, Easing.Evaluate(EaseType.OutCubic, 2f), Epsilon);
            Assert.AreEqual(0f, Easing.Evaluate(EaseType.OutCubic, -1f), Epsilon);
        }
    }
}
