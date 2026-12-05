using EmberWick.Roguelite.UI;
using NUnit.Framework;

namespace EmberWick.Roguelite.Tests.UI
{
    public class BossLogicTests
    {
        [Test]
        public void Letterbox_FullBarIsTwelvePercentOfHeight()
        {
            Assert.AreEqual(0.12f, LetterboxMath.BarFraction(0.12f, 1f), 1e-5f);
            Assert.AreEqual(32.4f, LetterboxMath.BarHeight(270f, 0.12f, 1f), 1e-3f);
        }

        [Test]
        public void Letterbox_ProgressScalesAndClamps()
        {
            Assert.AreEqual(0.06f, LetterboxMath.BarFraction(0.12f, 0.5f), 1e-5f);
            Assert.AreEqual(0f, LetterboxMath.BarFraction(0.12f, -1f), 1e-5f);
            Assert.AreEqual(0.12f, LetterboxMath.BarFraction(0.12f, 3f), 1e-5f);
        }

        [Test]
        public void BossBar_NormalizeClampsAndHandlesZeroMax()
        {
            Assert.AreEqual(0.5f, BossBarMath.Normalize(50f, 100f), 1e-5f);
            Assert.AreEqual(0f, BossBarMath.Normalize(-5f, 100f), 1e-5f);
            Assert.AreEqual(1f, BossBarMath.Normalize(500f, 100f), 1e-5f);
            Assert.AreEqual(0f, BossBarMath.Normalize(10f, 0f), 1e-5f);
        }

        [Test]
        public void BossBar_NotchCountIgnoresEdgesAndRespectsCap()
        {
            Assert.AreEqual(2, BossBarMath.CountNotches(new[] { 0.66f, 0.33f, 0f, 1f }, 6));
            Assert.AreEqual(1, BossBarMath.CountNotches(new[] { 0.66f, 0.33f }, 1));
            Assert.AreEqual(0, BossBarMath.CountNotches(null, 6));
        }

        [Test]
        public void NameCard_LettersSlamFortyMillisecondsApart()
        {
            Assert.AreEqual(0.12f, BossNameCardTiming.LetterDelay(3, 0.04f), 1e-5f);
            Assert.AreEqual(0.12f + 0.18f, BossNameCardTiming.SlamEndTime(4, 0.04f, 0.18f), 1e-5f);
            Assert.AreEqual(0f, BossNameCardTiming.SlamEndTime(0, 0.04f, 0.18f), 1e-5f);
        }
    }
}
