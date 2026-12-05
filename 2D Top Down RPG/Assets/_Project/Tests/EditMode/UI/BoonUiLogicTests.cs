using EmberWick.Roguelite.Core;
using EmberWick.Roguelite.UI;
using NUnit.Framework;
using UnityEngine;

namespace EmberWick.Roguelite.Tests
{
    public class BoonUiLogicTests
    {
        private const float Eps = 0.0001f;

        [Test]
        public void Layout_SingleCard_IsCentered()
        {
            Assert.AreEqual(0f, BoonCardLayout.GetX(1, 0, 100f, 12f), Eps);
        }

        [Test]
        public void Layout_ThreeCards_AreSymmetric()
        {
            float step = 112f;
            Assert.AreEqual(-step, BoonCardLayout.GetX(3, 0, 100f, 12f), Eps);
            Assert.AreEqual(0f, BoonCardLayout.GetX(3, 1, 100f, 12f), Eps);
            Assert.AreEqual(step, BoonCardLayout.GetX(3, 2, 100f, 12f), Eps);
        }

        [Test]
        public void Layout_TwoCards_StraddleCenter()
        {
            Assert.AreEqual(-56f, BoonCardLayout.GetX(2, 0, 100f, 12f), Eps);
            Assert.AreEqual(56f, BoonCardLayout.GetX(2, 1, 100f, 12f), Eps);
        }

        [Test]
        public void Layout_ZeroCards_ReturnsZero()
        {
            Assert.AreEqual(0f, BoonCardLayout.GetX(0, 0, 100f, 12f), Eps);
            Assert.AreEqual(0f, BoonCardLayout.GetTotalWidth(0, 100f, 12f), Eps);
        }

        [Test]
        public void Layout_TotalWidth_IncludesGaps()
        {
            Assert.AreEqual(324f, BoonCardLayout.GetTotalWidth(3, 100f, 12f), Eps);
        }

        [Test]
        public void Stagger_DelayIsLinear()
        {
            Assert.AreEqual(0f, BoonStagger.GetDelay(0, 0.08f), Eps);
            Assert.AreEqual(0.16f, BoonStagger.GetDelay(2, 0.08f), Eps);
            Assert.AreEqual(0f, BoonStagger.GetDelay(-1, 0.08f), Eps);
        }

        [Test]
        public void Stagger_TotalDuration_IsLastDelayPlusCardDuration()
        {
            Assert.AreEqual(0.16f + 0.35f, BoonStagger.GetTotalDuration(3, 0.08f, 0.35f), Eps);
            Assert.AreEqual(0f, BoonStagger.GetTotalDuration(0, 0.08f, 0.35f), Eps);
        }

        [Test]
        public void RarityColors_MatchPalette()
        {
            Assert.AreEqual(new Color32(0xD8, 0xD2, 0xC4, 0xFF), BoonRarityPalette.GetRarityColor(Rarity.Common));
            Assert.AreEqual(new Color32(0x3F, 0xA7, 0xFF, 0xFF), BoonRarityPalette.GetRarityColor(Rarity.Rare));
            Assert.AreEqual(new Color32(0xB4, 0x52, 0xF0, 0xFF), BoonRarityPalette.GetRarityColor(Rarity.Epic));
            Assert.AreEqual(new Color32(0xFF, 0xB0, 0x20, 0xFF), BoonRarityPalette.GetRarityColor(Rarity.Legendary));
        }

        [Test]
        public void ElementColor_FallsBackToRarityForNone()
        {
            Assert.AreEqual(BoonRarityPalette.Fire, BoonRarityPalette.GetElementColor(DamageElement.Fire, Rarity.Epic));
            Assert.AreEqual(BoonRarityPalette.Ice, BoonRarityPalette.GetElementColor(DamageElement.Ice, Rarity.Common));
            Assert.AreEqual(BoonRarityPalette.Rare, BoonRarityPalette.GetElementColor(DamageElement.None, Rarity.Rare));
        }

        [Test]
        public void RevealEffects_ScaleWithRarity()
        {
            Assert.AreEqual(0f, BoonRarityPalette.GetRevealGlowAlpha(Rarity.Common), Eps);
            Assert.Greater(BoonRarityPalette.GetRevealGlowAlpha(Rarity.Legendary), BoonRarityPalette.GetRevealGlowAlpha(Rarity.Epic));
            Assert.AreEqual(0f, BoonRarityPalette.GetRevealFlashAlpha(Rarity.Rare), Eps);
            Assert.Greater(BoonRarityPalette.GetRevealFlashAlpha(Rarity.Legendary), 0f);
            Assert.IsTrue(BoonRarityPalette.LoopsGlow(Rarity.Legendary));
            Assert.IsFalse(BoonRarityPalette.LoopsGlow(Rarity.Epic));
        }

        [Test]
        public void Highest_ReturnsStrongestRarityWithinCount()
        {
            var cards = new[]
            {
                new BoonCardData { Rarity = Rarity.Rare },
                new BoonCardData { Rarity = Rarity.Epic },
                new BoonCardData { Rarity = Rarity.Legendary },
            };
            Assert.AreEqual(Rarity.Epic, BoonRarityPalette.Highest(cards, 2));
            Assert.AreEqual(Rarity.Legendary, BoonRarityPalette.Highest(cards, 3));
            Assert.AreEqual(Rarity.Common, BoonRarityPalette.Highest(null, 3));
        }

        [Test]
        public void Pips_LitUpToLevel_AndClamped()
        {
            Assert.IsTrue(BoonLevelPips.IsLit(0, 1));
            Assert.IsFalse(BoonLevelPips.IsLit(1, 1));
            Assert.IsTrue(BoonLevelPips.IsLit(1, 2));
            Assert.IsTrue(BoonLevelPips.IsLit(2, 9));
            Assert.IsTrue(BoonLevelPips.IsLit(0, 0));
            Assert.AreEqual("I", BoonLevelPips.Roman(0));
            Assert.AreEqual("III", BoonLevelPips.Roman(2));
        }

        [Test]
        public void UiText_RegistersWithoutOverridingExisting()
        {
            Loc.Set(Language.Turkish, BoonUiText.KeyDuo, "OVERRIDE");
            BoonUiText.Ensure();
            Assert.AreEqual("OVERRIDE", Loc.Get(BoonUiText.KeyDuo));
            Assert.AreEqual("YÜKSELTME", Loc.Get(BoonUiText.KeyUpgrade));
            Loc.Set(Language.Turkish, BoonUiText.KeyDuo, "DUO");
        }
    }
}
