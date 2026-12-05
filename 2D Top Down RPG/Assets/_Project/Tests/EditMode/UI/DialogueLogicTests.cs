using EmberWick.Roguelite.UI;
using NUnit.Framework;

namespace EmberWick.Roguelite.Tests.UI
{
    public class DialogueLogicTests
    {
        [Test]
        public void CountVisible_SkipsRichTextTags()
        {
            Assert.AreEqual(5, TypewriterMath.CountVisible("Merha"));
            Assert.AreEqual(7, TypewriterMath.CountVisible("<color=#FF0000>Merhaba</color>"));
            Assert.AreEqual(4, TypewriterMath.CountVisible("a<b>b</b>c<i>d</i>"));
        }

        [Test]
        public void CountVisible_HandlesEmptyAndStrayBracket()
        {
            Assert.AreEqual(0, TypewriterMath.CountVisible(null));
            Assert.AreEqual(0, TypewriterMath.CountVisible(""));
            Assert.AreEqual(3, TypewriterMath.CountVisible("a<b"));
        }

        [Test]
        public void VisibleAt_RevealsOneGlyphEveryInterval()
        {
            Assert.AreEqual(0, TypewriterMath.VisibleAt(0f, 0.025f, 10));
            Assert.AreEqual(1, TypewriterMath.VisibleAt(0.01f, 0.025f, 10));
            Assert.AreEqual(3, TypewriterMath.VisibleAt(0.06f, 0.025f, 10));
            Assert.AreEqual(10, TypewriterMath.VisibleAt(5f, 0.025f, 10));
            Assert.AreEqual(0, TypewriterMath.VisibleAt(5f, 0.025f, 0));
        }

        [Test]
        public void ShouldBlip_EverySecondGlyph()
        {
            Assert.IsFalse(TypewriterMath.ShouldBlip(0, 1, 2));
            Assert.IsTrue(TypewriterMath.ShouldBlip(1, 2, 2));
            Assert.IsTrue(TypewriterMath.ShouldBlip(0, 5, 2));
            Assert.IsFalse(TypewriterMath.ShouldBlip(2, 2, 2));
            Assert.IsFalse(TypewriterMath.ShouldBlip(0, 5, 0));
        }
    }
}
