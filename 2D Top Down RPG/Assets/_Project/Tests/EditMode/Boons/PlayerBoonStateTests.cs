using EmberWick.Roguelite.Core;
using EmberWick.Roguelite.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace EmberWick.Roguelite.Tests
{
    public class PlayerBoonStateTests
    {
        private StatBlock _stats;
        private PlayerBoonState _state;

        [SetUp]
        public void SetUp()
        {
            _stats = BoonTestUtil.Stats();
            _state = new PlayerBoonState(_stats, new BoonOfferSettings());
        }

        [Test]
        public void Acquire_AppliesLevelOneModifier()
        {
            var def = BoonTestUtil.Make("A");
            Assert.AreEqual(1, _state.Acquire(def, Rarity.Common));
            Assert.AreEqual(1.1f, _stats.Get(StatType.Damage), 0.0001f);
        }

        [Test]
        public void Upgrade_ReplacesModifierInsteadOfStacking()
        {
            var def = BoonTestUtil.Make("A");
            _state.Acquire(def, Rarity.Common);
            Assert.AreEqual(2, _state.Acquire(def, Rarity.Common));
            Assert.AreEqual(1.2f, _stats.Get(StatType.Damage), 0.0001f);
            Assert.AreEqual(1, _state.Count);
        }

        [Test]
        public void MaxLevel_CannotBeExceeded()
        {
            var def = BoonTestUtil.Make("A", levels: 2);
            _state.Acquire(def, Rarity.Common);
            _state.Acquire(def, Rarity.Common);
            Assert.AreEqual(0, _state.Acquire(def, Rarity.Common));
            Assert.AreEqual(2, _state.GetLevel("A"));
        }

        [Test]
        public void Rarity_ScalesModifierValue()
        {
            var def = BoonTestUtil.Make("A");
            _state.Acquire(def, Rarity.Epic);
            Assert.AreEqual(1f + 0.1f * 2f, _stats.Get(StatType.Damage), 0.0001f);
        }

        [Test]
        public void Clear_RemovesAllModifiers()
        {
            _state.Acquire(BoonTestUtil.Make("A"), Rarity.Common);
            _state.Acquire(BoonTestUtil.Make("B"), Rarity.Common);
            _state.Clear();
            Assert.AreEqual(1f, _stats.Get(StatType.Damage), 0.0001f);
            Assert.AreEqual(0, _state.Count);
        }

        [Test]
        public void Effects_AreResolvedAndScaled()
        {
            var def = ScriptableObject.CreateInstance<BoonDefinition>();
            def.Configure("F", 99, BoonCategory.Element, DamageElement.Fire, Rarity.Common, 1f, false, null, null, null, "F",
                new[] { new BoonLevel("x", 0f, null, new[] { new BoonEffect(BoonEffectKind.OnHitFire, 0.2f) }) });
            _state.Acquire(def, Rarity.Rare);
            Assert.IsTrue(_state.TryGetEffect(BoonEffectKind.OnHitFire, out BoonEffect e));
            Assert.AreEqual(0.3f, e.Chance, 0.0001f);
            Assert.IsFalse(_state.HasEffect(BoonEffectKind.OnHitIce));
        }

        [Test]
        public void HitStreak_TriggersAfterRequiredHitsInsideWindow()
        {
            var t = new HitStreakTracker();
            Assert.IsFalse(t.Register(0f, 3, 2f));
            Assert.IsFalse(t.Register(0.5f, 3, 2f));
            Assert.IsTrue(t.Register(1f, 3, 2f));
            Assert.IsFalse(t.Register(1.2f, 3, 2f));
            Assert.IsFalse(t.Register(5f, 3, 2f)); // window expired, restarts
        }
    }
}
