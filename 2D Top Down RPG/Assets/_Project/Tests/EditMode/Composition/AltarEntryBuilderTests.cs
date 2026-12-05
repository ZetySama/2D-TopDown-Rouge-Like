using System.Collections.Generic;
using EmberWick.Roguelite.Composition;
using EmberWick.Roguelite.Core;
using EmberWick.Roguelite.Gameplay;
using EmberWick.Roguelite.UI;
using NUnit.Framework;
using UnityEngine;

namespace EmberWick.Roguelite.Tests.Composition
{
    public class AltarEntryBuilderTests
    {
        private sealed class FakeMeta : IMetaProgressionService
        {
            public readonly Dictionary<string, int> Levels = new Dictionary<string, int>();
            public int Shards;
            public int Hearts;
            public IReadOnlyList<AltarUpgradeDefinition> AltarDefinitions { get; set; } = new AltarUpgradeDefinition[0];

            public int GetBalance(Currency currency) => currency == Currency.EmberShards ? Shards : currency == Currency.BossHearts ? Hearts : 0;
            public void AddCurrency(Currency currency, int amount) { }
            public bool TrySpend(Currency currency, int amount) => false;
            public int GetAltarLevel(string id) => Levels.TryGetValue(id, out int l) ? l : 0;

            public bool CanUpgradeAltar(AltarUpgradeDefinition d)
            {
                return d.TryGetNextTier(GetAltarLevel(d.Id), out AltarTier t) && Shards >= t.ShardCost && Hearts >= t.HeartCost;
            }

            public bool TryUpgradeAltar(AltarUpgradeDefinition d)
            {
                if (!CanUpgradeAltar(d)) return false;
                d.TryGetNextTier(GetAltarLevel(d.Id), out AltarTier t);
                Shards -= t.ShardCost;
                Hearts -= t.HeartCost;
                Levels[d.Id] = GetAltarLevel(d.Id) + 1;
                return true;
            }

            public IReadOnlyList<StatModifier> GetRunStartModifiers() => new List<StatModifier>();
            public RunStartBonuses GetRunStartBonuses() => default;
            public bool IsWeaponUnlocked(string weaponId) => false;
            public bool UnlockWeapon(string weaponId) => false;
            public bool TryBuyWeapon(string weaponId, int heartCost) => false;
            public bool Discover(string category, string id) => false;
            public bool IsDiscovered(string category, string id) => false;
        }

        private readonly List<Object> _created = new List<Object>();

        private AltarUpgradeDefinition Make(string id, params AltarTier[] tiers)
        {
            var def = ScriptableObject.CreateInstance<AltarUpgradeDefinition>();
            def.Configure(id, "Ad " + id, "Acik " + id, AltarEffectKind.MaxHealth, tiers);
            _created.Add(def);
            return def;
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = 0; i < _created.Count; i++) Object.DestroyImmediate(_created[i]);
            _created.Clear();
        }

        [Test]
        public void Build_FreshDefinition_ShowsNextTierCost()
        {
            var meta = new FakeMeta { Shards = 100 };
            AltarUpgradeDefinition def = Make("hp", new AltarTier(30, 0, 10f), new AltarTier(60, 1, 10f));
            AltarEntryData e = AltarEntryBuilder.Build(def, meta);
            Assert.AreEqual("hp", e.Id);
            Assert.AreEqual("Ad hp", e.DisplayName);
            Assert.AreEqual("Acik hp", e.Description);
            Assert.AreEqual(0, e.Level);
            Assert.AreEqual(2, e.MaxLevel);
            Assert.AreEqual(30, e.Cost);
            Assert.AreEqual(0, e.BossHeartCost);
            Assert.IsTrue(e.CanAfford);
            Assert.IsTrue(e.CanPurchase);
        }

        [Test]
        public void Build_NotEnoughShards_CannotAfford()
        {
            var meta = new FakeMeta { Shards = 10 };
            AltarEntryData e = AltarEntryBuilder.Build(Make("hp", new AltarTier(30, 0, 1f)), meta);
            Assert.IsFalse(e.CanAfford);
            Assert.IsFalse(e.CanPurchase);
        }

        [Test]
        public void Build_NeedsBossHeart_CannotAffordWithoutIt()
        {
            var meta = new FakeMeta { Shards = 500, Hearts = 0 };
            AltarUpgradeDefinition def = Make("life", new AltarTier(100, 2, 0.5f));
            AltarEntryData e = AltarEntryBuilder.Build(def, meta);
            Assert.AreEqual(2, e.BossHeartCost);
            Assert.IsFalse(e.CanAfford);
            meta.Hearts = 2;
            Assert.IsTrue(AltarEntryBuilder.Build(def, meta).CanAfford);
        }

        [Test]
        public void Build_MaxedDefinition_HasNoCostAndIsMaxed()
        {
            var meta = new FakeMeta { Shards = 999 };
            meta.Levels["hp"] = 2;
            AltarEntryData e = AltarEntryBuilder.Build(Make("hp", new AltarTier(30, 0, 1f), new AltarTier(60, 0, 1f)), meta);
            Assert.AreEqual(2, e.Level);
            Assert.AreEqual(0, e.Cost);
            Assert.IsFalse(e.CanAfford);
            Assert.IsTrue(e.IsMaxed);
            Assert.IsFalse(e.CanPurchase);
        }

        [Test]
        public void BuildAll_SkipsNullsAndKeepsOrder()
        {
            var meta = new FakeMeta { Shards = 5 };
            var list = new List<AltarUpgradeDefinition> { Make("a", new AltarTier(1, 0, 1f)), null, Make("b", new AltarTier(1, 0, 1f)) };
            var buffer = new List<AltarEntryData> { default };
            AltarEntryBuilder.BuildAll(list, meta, buffer);
            Assert.AreEqual(2, buffer.Count);
            Assert.AreEqual("a", buffer[0].Id);
            Assert.AreEqual("b", buffer[1].Id);
        }

        [Test]
        public void Find_ReturnsDefinitionById_OrNull()
        {
            AltarUpgradeDefinition a = Make("a");
            var list = new List<AltarUpgradeDefinition> { a };
            Assert.AreSame(a, AltarEntryBuilder.Find(list, "a"));
            Assert.IsNull(AltarEntryBuilder.Find(list, "zzz"));
            Assert.IsNull(AltarEntryBuilder.Find(null, "a"));
        }

        [Test]
        public void Purchase_ThroughFake_RaisesLevelAndRefreshesRow()
        {
            var meta = new FakeMeta { Shards = 40 };
            AltarUpgradeDefinition def = Make("hp", new AltarTier(30, 0, 1f), new AltarTier(30, 0, 1f));
            Assert.IsTrue(meta.TryUpgradeAltar(def));
            AltarEntryData e = AltarEntryBuilder.Build(def, meta);
            Assert.AreEqual(1, e.Level);
            Assert.IsFalse(e.CanAfford); // 10 shards left, next tier 30
        }
    }
}
