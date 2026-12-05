using EmberWick.Roguelite.UI;
using NUnit.Framework;

namespace EmberWick.Roguelite.Tests.UI
{
    public class SlotSelectLogicTests
    {
        [TestCase(0d, "0:00")]
        [TestCase(59d, "0:00")]
        [TestCase(60d, "0:01")]
        [TestCase(3600d, "1:00")]
        [TestCase(3725d, "1:02")]
        [TestCase(443100d, "123:05")]
        [TestCase(-5d, "0:00")]
        public void PlayTime_FormatsHoursAndMinutes(double seconds, string expected)
        {
            Assert.AreEqual(expected, SlotSelectLogic.FormatPlayTime(seconds));
        }

        [Test]
        public void PlayTime_NaNAndInfinityAreZero()
        {
            Assert.AreEqual("0:00", SlotSelectLogic.FormatPlayTime(double.NaN));
            Assert.AreEqual("0:00", SlotSelectLogic.FormatPlayTime(double.PositiveInfinity));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("not a date")]
        public void LastPlayed_InvalidGivesPlaceholder(string iso)
        {
            Assert.AreEqual("-", SlotSelectLogic.FormatLastPlayed(iso));
        }

        [Test]
        public void LastPlayed_UnspecifiedKindKeepsWallClock()
        {
            Assert.AreEqual("04.12.2026 14:30", SlotSelectLogic.FormatLastPlayed("2026-12-04T14:30:00"));
        }

        [Test]
        public void LastPlayed_UtcIsConvertedToLocalWithoutThrowing()
        {
            string text = SlotSelectLogic.FormatLastPlayed("2026-12-04T14:30:00Z");
            Assert.AreEqual(16, text.Length);
            Assert.AreEqual('.', text[2]);
        }

        [TestCase(0f, "%0")]
        [TestCase(42.4f, "%42")]
        [TestCase(42.5f, "%43")]
        [TestCase(100f, "%100")]
        [TestCase(250f, "%100")]
        [TestCase(-3f, "%0")]
        [TestCase(float.NaN, "%0")]
        public void Completion_ClampsAndRounds(float percent, string expected)
        {
            Assert.AreEqual(expected, SlotSelectLogic.FormatCompletion(percent));
        }

        [Test]
        public void FurthestBiome_ZeroIsPlaceholder_OtherwiseFormatted()
        {
            Assert.AreEqual("-", SlotSelectLogic.FormatFurthestBiome(0, "Bölge {0}"));
            Assert.AreEqual("Bölge 2", SlotSelectLogic.FormatFurthestBiome(2, "Bölge {0}"));
        }

        [Test]
        public void SlotNumber_IsOneBasedTwoDigits()
        {
            Assert.AreEqual("01", SlotSelectLogic.FormatSlotNumber(0));
            Assert.AreEqual("10", SlotSelectLogic.FormatSlotNumber(9));
        }

        [TestCase("SİL", true)]
        [TestCase("SIL", true)]
        [TestCase("sil", true)]
        [TestCase("sİl", true)]
        [TestCase("  SİL  ", true)]
        [TestCase("", false)]
        [TestCase(null, false)]
        [TestCase("SİLL", false)]
        [TestCase("SI", false)]
        [TestCase("delete", false)]
        public void DeleteConfirmation_RequiresTheWord(string input, bool expected)
        {
            Assert.AreEqual(expected, SlotSelectLogic.IsDeleteConfirmed(input));
        }

        [Test]
        public void Name_TrimsAndAccepts()
        {
            Assert.IsTrue(SlotSelectLogic.TryNormalizeName("  Şahin Çağrı  ", out string name));
            Assert.AreEqual("Şahin Çağrı", name);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("   ")]
        [TestCase("12345678901234567")]
        [TestCase("Ab\ncd")]
        public void Name_RejectsInvalid(string raw)
        {
            Assert.IsFalse(SlotSelectLogic.TryNormalizeName(raw, out string name));
            Assert.AreEqual(string.Empty, name);
        }

        [Test]
        public void Name_MaxLengthIsAccepted()
        {
            Assert.IsTrue(SlotSelectLogic.TryNormalizeName(new string('ğ', SlotSelectLogic.NameMaxLength), out _));
        }

        [Test]
        public void DefaultProfileName_FormatsAndRespectsMaxLength()
        {
            Assert.AreEqual("Gezgin 01", SlotSelectLogic.DefaultProfileName(0, "Gezgin {0}"));
            Assert.AreEqual("Wanderer 10", SlotSelectLogic.DefaultProfileName(9, "Wanderer {0}"));
            string longName = SlotSelectLogic.DefaultProfileName(0, "VeryLongProfilePrefixName {0}");
            Assert.LessOrEqual(longName.Length, SlotSelectLogic.NameMaxLength);
            Assert.IsTrue(SlotSelectLogic.TryNormalizeName(longName, out _));
        }
    }
}
