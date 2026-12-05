using EmberWick.Roguelite.Gameplay;
using NUnit.Framework;

namespace EmberWick.Roguelite.Tests
{
    public class EnemyFacingTests
    {
        private const int All = 0b111;
        private const int EastOnly = 1 << (int)EnemyDir.East;

        [TestCase(1f, 0f, EnemyDir.East)]
        [TestCase(-1f, 0f, EnemyDir.East)]
        [TestCase(0f, 1f, EnemyDir.North)]
        [TestCase(0f, -1f, EnemyDir.South)]
        [TestCase(1f, 1f, EnemyDir.East)]
        [TestCase(1f, -1f, EnemyDir.East)]
        [TestCase(0.7f, 1f, EnemyDir.North)]
        [TestCase(0.7f, -1f, EnemyDir.South)]
        [TestCase(0f, 0f, EnemyDir.South)]
        public void Select_FollowsPlayerAnimatorRule(float x, float y, EnemyDir expected)
        {
            Assert.AreEqual(expected, EnemyFacing.Select(x, y));
        }

        [Test] public void Resolve_UsesWantedDirectionWhenAvailable()
        {
            Assert.AreEqual((int)EnemyDir.North, EnemyFacing.Resolve(EnemyDir.North, All));
        }

        [Test] public void Resolve_FallsBackToEast_ThenToLegacy()
        {
            Assert.AreEqual((int)EnemyDir.East, EnemyFacing.Resolve(EnemyDir.South, EastOnly));
            Assert.AreEqual(-1, EnemyFacing.Resolve(EnemyDir.South, 0));
        }

        [Test] public void ShouldFlip_OnlyForEastOrLegacyArt()
        {
            Assert.IsTrue(EnemyFacing.ShouldFlip((int)EnemyDir.East, false, true));
            Assert.IsFalse(EnemyFacing.ShouldFlip((int)EnemyDir.East, true, true));
            Assert.IsTrue(EnemyFacing.ShouldFlip(-1, false, true));
            Assert.IsFalse(EnemyFacing.ShouldFlip((int)EnemyDir.South, false, true));
            Assert.IsFalse(EnemyFacing.ShouldFlip((int)EnemyDir.North, false, true));
            Assert.IsTrue(EnemyFacing.ShouldFlip((int)EnemyDir.East, true, false));
        }
    }
}
