using EmberWick.Roguelite.Core;
using EmberWick.Roguelite.UI;
using NUnit.Framework;
using UnityEngine;

namespace EmberWick.Roguelite.Tests.UI
{
    public class MenuLocTests
    {
        private Language _previous;

        [SetUp]
        public void SetUp()
        {
            _previous = Loc.Current;
            MainMenuLoc.EnsureRegistered();
        }

        [TearDown]
        public void TearDown() => Loc.Current = _previous;

        [Test]
        public void EveryTurkishKeyHasEnglish()
        {
            string[] keys =
            {
                "menu.play", "menu.settings", "menu.credits", "menu.quit", "slot.empty", "slot.run_badge", "slot.delete_prompt",
                "settings.tab.audio", "settings.controls.rebind", "settings.action.Move", "altar.buy", "hub.ember"
            };
            foreach (string key in keys)
            {
                Assert.IsTrue(Loc.Has(Language.Turkish, key), key);
                Assert.IsTrue(Loc.Has(Language.English, key), key);
            }
        }

        [Test]
        public void TurkishIsPrimary()
        {
            Loc.Current = Language.Turkish;
            Assert.AreEqual("OYNA", Loc.Get("menu.play"));
            Loc.Current = Language.English;
            Assert.AreEqual("PLAY", Loc.Get("menu.play"));
        }

        [Test]
        public void SetLanguage_RaisesChanged()
        {
            int calls = 0;
            void Handler() => calls++;
            MainMenuLoc.Changed += Handler;
            MainMenuLoc.SetLanguage(Language.English);
            MainMenuLoc.Changed -= Handler;
            Assert.AreEqual(1, calls);
            Assert.AreEqual(Language.English, Loc.Current);
        }

        [Test]
        public void DeleteWordPromptContainsTheConfirmationWord()
        {
            Loc.Current = Language.Turkish;
            StringAssert.Contains(SlotSelectLogic.DeleteWord, Loc.Get("slot.delete_prompt"));
        }
    }
}
