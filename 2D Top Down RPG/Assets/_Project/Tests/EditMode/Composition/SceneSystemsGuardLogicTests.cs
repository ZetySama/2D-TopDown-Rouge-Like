using EmberWick.Roguelite.Gameplay;
using NUnit.Framework;

namespace EmberWick.Roguelite.Tests.Composition
{
    public class SceneSystemsGuardLogicTests
    {
        private static readonly string[] Names = { "Audio" };

        [Test]
        public void NoFlow_NothingIsSuppressed()
        {
            Assert.IsFalse(SceneSystemsGuardLogic.ShouldSuppress(false, "Audio", Names));
        }

        [Test]
        public void Flow_SuppressesBootOwnedName()
        {
            Assert.IsTrue(SceneSystemsGuardLogic.ShouldSuppress(true, "Audio", Names));
        }

        [Test]
        public void Flow_KeepsSystemsAndOtherObjects()
        {
            Assert.IsFalse(SceneSystemsGuardLogic.ShouldSuppress(true, "Systems", Names));
            Assert.IsFalse(SceneSystemsGuardLogic.ShouldSuppress(true, "Player", Names));
        }

        [Test]
        public void NullOrEmptyInput_IsKept()
        {
            Assert.IsFalse(SceneSystemsGuardLogic.ShouldSuppress(true, null, Names));
            Assert.IsFalse(SceneSystemsGuardLogic.ShouldSuppress(true, string.Empty, Names));
            Assert.IsFalse(SceneSystemsGuardLogic.ShouldSuppress(true, "Audio", null));
        }
    }
}
