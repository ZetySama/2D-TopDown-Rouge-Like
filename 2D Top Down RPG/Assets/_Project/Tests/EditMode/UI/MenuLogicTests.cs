using EmberWick.Roguelite.Core;
using EmberWick.Roguelite.UI;
using NUnit.Framework;

namespace EmberWick.Roguelite.Tests.UI
{
    public class MenuLogicTests
    {
        [Test]
        public void CountUp_StartsAtZeroEndsAtTarget()
        {
            Assert.AreEqual(0, CountUpMath.ValueAt(120, 0f));
            Assert.AreEqual(120, CountUpMath.ValueAt(120, 1f));
            Assert.AreEqual(120, CountUpMath.ValueAt(120, 2f));
            Assert.AreEqual(0, CountUpMath.ValueAt(0, 0.5f));
        }

        [Test]
        public void CountUp_IsMonotonicAndEasesOut()
        {
            int prev = -1;
            for (int i = 0; i <= 10; i++)
            {
                int v = CountUpMath.ValueAt(100, i / 10f);
                Assert.GreaterOrEqual(v, prev);
                prev = v;
            }
            Assert.Greater(CountUpMath.ValueAt(100, 0.5f), 50);
        }

        [Test]
        public void FormatDuration_MinutesSecondsAndHours()
        {
            Assert.AreEqual("00:00", CountUpMath.FormatDuration(-3f));
            Assert.AreEqual("07:05", CountUpMath.FormatDuration(425.9f));
            Assert.AreEqual("1:02:03", CountUpMath.FormatDuration(3723f));
        }

        [Test]
        public void PauseGate_OpensOnlyWhenNothingElseHoldsTheGame()
        {
            Assert.IsTrue(PauseGate.CanOpen(false, false, GameStateId.Combat, false));
            Assert.IsFalse(PauseGate.CanOpen(true, false, GameStateId.Combat, false));
            Assert.IsFalse(PauseGate.CanOpen(false, true, GameStateId.Reward, false), "boon screen already paused time");
            Assert.IsFalse(PauseGate.CanOpen(false, false, GameStateId.Combat, true), "dialogue open");
            Assert.IsFalse(PauseGate.CanOpen(false, false, GameStateId.Death, false));
            Assert.IsFalse(PauseGate.CanOpen(false, false, GameStateId.MainMenu, false));
            Assert.IsFalse(PauseGate.CanOpen(false, false, GameStateId.Hub, false, true), "modal overlay open");
        }

        [Test]
        public void MenuText_RegistersTurkishAndEnglish()
        {
            MenuUiText.Ensure();
            Assert.IsTrue(Loc.Has(Language.Turkish, MenuUiText.DeathTitle));
            Assert.IsTrue(Loc.Has(Language.English, MenuUiText.PauseResume));
            Assert.IsTrue(Loc.Has(Language.Turkish, MenuUiText.DialogueSkip));
        }
    }
}
