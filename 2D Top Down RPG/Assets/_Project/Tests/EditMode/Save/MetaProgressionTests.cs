using System.Collections.Generic;
using EmberWick.Roguelite.Core;
using EmberWick.Roguelite.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace EmberWick.Roguelite.Tests
{
    public class MetaProgressionTests
    {
        private sealed class FakeProvider : ISaveDataProvider { public SaveData ActiveData { get; set; } }

        private sealed class FakeSave : ISaveService
        {
            public int Saves;
            public int SlotCount => 10;
            public int ActiveSlot => 0;
            public SlotSummary GetSummary(int slot) => default;
            public bool CreateSlot(int slot, string profileName) => true;
            public bool LoadSlot(int slot) => true;
            public bool DeleteSlot(int slot) => true;
            public bool RenameSlot(int slot, string profileName) => true;
            public void SaveActive() => Saves++;
            public event System.Action<int> SlotChanged { add { } remove { } }
        }

        private FakeProvider _provider;
        private FakeSave _save;
        private MetaProgressionService _meta;
        private AltarUpgradeDefinition _health, _dash, _life, _damage;
        private readonly List<CurrencyChangedEvent> _events = new List<CurrencyChangedEvent>();

        private static AltarUpgradeDefinition Def(string id, AltarEffectKind kind, params AltarTier[] tiers)
        {
            var def = ScriptableObject.CreateInstance<AltarUpgradeDefinition>();
            def.Configure(id, id, string.Empty, kind, tiers);
            return def;
        }

        [SetUp]
        public void SetUp()
        {
            _health = Def("maxHealth", AltarEffectKind.MaxHealth, new AltarTier(30, 0, 10f), new AltarTier(60, 0, 10f), new AltarTier(100, 0, 10f));
            _damage = Def("damage", AltarEffectKind.Damage, new AltarTier(40, 0, 0.04f), new AltarTier(80, 0, 0.04f));
            _dash = Def("dash", AltarEffectKind.DashCharges, new AltarTier(150, 0, 1f), new AltarTier(400, 1, 1f));
            _life = Def("life", AltarEffectKind.ExtraLife, new AltarTier(300, 1, 0.30f), new AltarTier(700, 3, 0.50f));
            _provider = new FakeProvider { ActiveData = SaveData.CreateNew("T", "now", new[] { "sword" }) };
            _save = new FakeSave();
            _meta = new MetaProgressionService(_provider, _save, new[] { _health, _damage, _dash, _life });
            _events.Clear();
            EventBus<CurrencyChangedEvent>.Subscribe(OnCurrency);
        }

        [TearDown]
        public void TearDown()
        {
            EventBus<CurrencyChangedEvent>.Unsubscribe(OnCurrency);
            foreach (var d in new[] { _health, _damage, _dash, _life }) Object.DestroyImmediate(d);
        }

        private void OnCurrency(CurrencyChangedEvent e) => _events.Add(e);

        [Test]
        public void AddCurrency_ChangesBalance_AndRaisesEvent()
        {
            _meta.AddCurrency(Currency.EmberShards, 50);
            Assert.AreEqual(50, _meta.GetBalance(Currency.EmberShards));
            Assert.AreEqual(1, _events.Count);
            Assert.AreEqual(50, _events[0].Amount);
            Assert.AreEqual(50, _events[0].Delta);
        }

        [Test]
        public void TrySpend_FailsWhenShort_AndKeepsBalance()
        {
            _meta.AddCurrency(Currency.EmberShards, 20);
            Assert.IsFalse(_meta.TrySpend(Currency.EmberShards, 21));
            Assert.AreEqual(20, _meta.GetBalance(Currency.EmberShards));
            Assert.IsTrue(_meta.TrySpend(Currency.EmberShards, 20));
            Assert.AreEqual(0, _meta.GetBalance(Currency.EmberShards));
        }

        [Test]
        public void GoldIsNotAMetaCurrency()
        {
            _meta.AddCurrency(Currency.Gold, 100);
            Assert.AreEqual(0, _meta.GetBalance(Currency.Gold));
            Assert.AreEqual(0, _events.Count);
        }

        [Test]
        public void Upgrade_CostsFollowTiers_AndLevelRises()
        {
            _meta.AddCurrency(Currency.EmberShards, 100);
            Assert.IsTrue(_meta.TryUpgradeAltar(_health));
            Assert.AreEqual(70, _meta.GetBalance(Currency.EmberShards));
            Assert.AreEqual(1, _meta.GetAltarLevel("maxHealth"));
            Assert.IsTrue(_meta.TryUpgradeAltar(_health));
            Assert.AreEqual(10, _meta.GetBalance(Currency.EmberShards));
            Assert.AreEqual(2, _meta.GetAltarLevel("maxHealth"));
            Assert.IsFalse(_meta.CanUpgradeAltar(_health), "tier 3 costs 100");
            Assert.AreEqual(2, _save.Saves);
        }

        [Test]
        public void Upgrade_StopsAtMaxLevel()
        {
            _meta.AddCurrency(Currency.EmberShards, 10000);
            for (int i = 0; i < 5; i++) _meta.TryUpgradeAltar(_health);
            Assert.AreEqual(3, _meta.GetAltarLevel("maxHealth"));
            Assert.IsFalse(_meta.CanUpgradeAltar(_health));
            Assert.AreEqual(10000 - 190, _meta.GetBalance(Currency.EmberShards));
        }

        [Test]
        public void Upgrade_NeedsBossHeartsWhereDefined()
        {
            _meta.AddCurrency(Currency.EmberShards, 1000);
            Assert.IsTrue(_meta.TryUpgradeAltar(_dash));
            Assert.IsFalse(_meta.TryUpgradeAltar(_dash), "second dash tier needs a boss heart");
            Assert.AreEqual(850, _meta.GetBalance(Currency.EmberShards));
            _meta.AddCurrency(Currency.BossHearts, 1);
            Assert.IsTrue(_meta.TryUpgradeAltar(_dash));
            Assert.AreEqual(450, _meta.GetBalance(Currency.EmberShards));
            Assert.AreEqual(0, _meta.GetBalance(Currency.BossHearts));
        }

        [Test]
        public void RunStartModifiers_SumTiers()
        {
            _meta.AddCurrency(Currency.EmberShards, 1000);
            _meta.TryUpgradeAltar(_health);
            _meta.TryUpgradeAltar(_health);
            _meta.TryUpgradeAltar(_damage);
            IReadOnlyList<StatModifier> mods = _meta.GetRunStartModifiers();
            Assert.AreEqual(2, mods.Count);
            var block = new StatBlock();
            block.SetBase(StatType.MaxHealth, 100f);
            block.SetBase(StatType.Damage, 1f);
            for (int i = 0; i < mods.Count; i++) block.AddModifier(mods[i]);
            Assert.AreEqual(120f, block.Get(StatType.MaxHealth), 1e-4f);
            Assert.AreEqual(1.04f, block.Get(StatType.Damage), 1e-4f);
            Assert.AreEqual(MetaProgressionService.ModifierSourceId, mods[0].SourceId);
        }

        [Test]
        public void ExtraLife_TierValueIsAbsolute_NotCumulative()
        {
            _meta.AddCurrency(Currency.EmberShards, 5000);
            _meta.AddCurrency(Currency.BossHearts, 4);
            Assert.IsFalse(_meta.GetRunStartBonuses().HasExtraLife);
            _meta.TryUpgradeAltar(_life);
            Assert.AreEqual(0.30f, _meta.GetRunStartBonuses().ExtraLifeHealthFraction, 1e-5f);
            _meta.TryUpgradeAltar(_life);
            RunStartBonuses b = _meta.GetRunStartBonuses();
            Assert.IsTrue(b.HasExtraLife);
            Assert.AreEqual(0.50f, b.ExtraLifeHealthFraction, 1e-5f);
        }

        [Test]
        public void NoActiveSlot_IsNeutral()
        {
            _provider.ActiveData = null;
            _meta.AddCurrency(Currency.EmberShards, 10);
            Assert.AreEqual(0, _meta.GetBalance(Currency.EmberShards));
            Assert.IsFalse(_meta.TryUpgradeAltar(_health));
            Assert.AreEqual(0, _meta.GetRunStartModifiers().Count);
        }

        [Test]
        public void UnlockWeapon_IsPermanentAndOnlyNewOnce()
        {
            Assert.IsTrue(_meta.IsWeaponUnlocked("sword"));
            Assert.IsTrue(_meta.UnlockWeapon("bow"));
            Assert.IsFalse(_meta.UnlockWeapon("bow"));
            Assert.IsTrue(_meta.IsWeaponUnlocked("bow"));
            Assert.IsTrue(_meta.IsDiscovered("weapon", "bow"));
        }

        [Test]
        public void BuyWeapon_SpendsHearts()
        {
            Assert.IsFalse(_meta.TryBuyWeapon("axe", 1));
            _meta.AddCurrency(Currency.BossHearts, 1);
            Assert.IsTrue(_meta.TryBuyWeapon("axe", 1));
            Assert.AreEqual(0, _meta.GetBalance(Currency.BossHearts));
            Assert.IsTrue(_meta.IsWeaponUnlocked("axe"));
        }

        [Test]
        public void Codex_DiscoverIsUnique()
        {
            Assert.IsTrue(_meta.Discover("enemy", "slime"));
            Assert.IsFalse(_meta.Discover("enemy", "slime"));
            Assert.IsTrue(_meta.IsDiscovered("enemy", "slime"));
            Assert.IsFalse(_meta.IsDiscovered("boss", "slime"));
        }

        [Test]
        public void EmberShardReward_IsBankedImmediately()
        {
            _meta.Subscribe();
            try
            {
                EventBus<RewardCollectedEvent>.Raise(new RewardCollectedEvent { Type = RewardType.EmberShards, Amount = 3 });
                Assert.AreEqual(3, _meta.GetBalance(Currency.EmberShards));
            }
            finally { _meta.Dispose(); }
        }
    }
}
