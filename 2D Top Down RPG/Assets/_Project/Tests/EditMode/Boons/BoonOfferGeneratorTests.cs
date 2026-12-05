using System.Collections.Generic;
using EmberWick.Roguelite.Core;
using EmberWick.Roguelite.Gameplay;
using NUnit.Framework;

namespace EmberWick.Roguelite.Tests
{
    public class BoonOfferGeneratorTests
    {
        private List<BoonDefinition> _pool;
        private BoonOfferSettings _settings;
        private PlayerBoonState _state;

        [SetUp]
        public void SetUp()
        {
            _settings = new BoonOfferSettings();
            _state = new PlayerBoonState(BoonTestUtil.Stats(), _settings);
            _pool = new List<BoonDefinition>();
            for (int i = 0; i < 12; i++) _pool.Add(BoonTestUtil.Make("C" + i));
            for (int i = 0; i < 4; i++) _pool.Add(BoonTestUtil.Make("R" + i, Rarity.Rare));
            for (int i = 0; i < 4; i++) _pool.Add(BoonTestUtil.Make("E" + i, Rarity.Epic));
            for (int i = 0; i < 3; i++) _pool.Add(BoonTestUtil.Make("L" + i, Rarity.Legendary));
            _pool.Add(BoonTestUtil.Make("EL1", Rarity.Common, BoonCategory.Element));
            _pool.Add(BoonTestUtil.Make("EL2", Rarity.Common, BoonCategory.Element));
        }

        private static List<BoonOfferEntry> Gen(BoonOfferGenerator g, RunRandom rng, PlayerBoonState s, OfferContext ctx, ICollection<string> ex = null)
        {
            var list = new List<BoonOfferEntry>();
            g.Generate(rng, s, in ctx, ex, list);
            return list;
        }

        [Test]
        public void SameSeed_GivesSameOffer()
        {
            var g = new BoonOfferGenerator(_pool, _settings);
            var a = Gen(g, new RunRandom(42), _state, default);
            var b = Gen(g, new RunRandom(42), _state, default);
            Assert.AreEqual(3, a.Count);
            for (int i = 0; i < a.Count; i++)
            {
                Assert.AreEqual(a[i].Definition.Id, b[i].Definition.Id);
                Assert.AreEqual(a[i].Rarity, b[i].Rarity);
            }
        }

        [Test]
        public void Offer_HasNoDuplicates()
        {
            var g = new BoonOfferGenerator(_pool, _settings);
            var rng = new RunRandom(7);
            for (int n = 0; n < 500; n++)
            {
                var offer = Gen(g, rng, _state, new OfferContext { BiomeIndex = 3 });
                var seen = new HashSet<string>();
                foreach (var e in offer) Assert.IsTrue(seen.Add(e.Definition.Id));
            }
        }

        [Test]
        public void RarityDistribution_MatchesBiomeOneOdds()
        {
            var g = new BoonOfferGenerator(_pool, _settings);
            var rng = new RunRandom(1234);
            var counts = new int[4];
            const int Offers = 10000;
            int total = 0;
            for (int n = 0; n < Offers; n++)
                foreach (var e in Gen(g, rng, _state, default)) { counts[(int)e.Rarity]++; total++; }
            Assert.AreEqual(0.70f, counts[0] / (float)total, 0.02f);
            Assert.AreEqual(0.25f, counts[1] / (float)total, 0.02f);
            Assert.AreEqual(0.05f, counts[2] / (float)total, 0.015f);
            Assert.AreEqual(0, counts[3]);
        }

        [Test]
        public void Luck_ShiftsMassAwayFromCommon()
        {
            var odds = new float[4];
            _settings.GetOdds(0, false, 0f, odds);
            float common = odds[0];
            _settings.GetOdds(0, false, 2f, odds);
            Assert.AreEqual(common - 0.08f, odds[0], 0.0001f);
            Assert.AreEqual(1f, odds[0] + odds[1] + odds[2] + odds[3], 0.0001f);
        }

        [Test]
        public void EliteRoom_NeverOffersCommon()
        {
            var g = new BoonOfferGenerator(_pool, _settings);
            var rng = new RunRandom(5);
            for (int n = 0; n < 300; n++)
                foreach (var e in Gen(g, rng, _state, new OfferContext { BiomeIndex = 1, EliteRoom = true }))
                    Assert.AreNotEqual(Rarity.Common, e.Rarity);
        }

        [Test]
        public void Duo_OnlyOfferedWhenPrerequisitesOwned()
        {
            var a = BoonTestUtil.Make("FA", Rarity.Common, BoonCategory.Element);
            var b = BoonTestUtil.Make("FB", Rarity.Common, BoonCategory.Element);
            var duo = BoonTestUtil.Make("DUO", Rarity.Epic, BoonCategory.Duo, true, new[] { "FA", "FB" }, 1);
            _pool.Add(a); _pool.Add(b); _pool.Add(duo);
            var g = new BoonOfferGenerator(_pool, _settings);
            var ctx = new OfferContext { BiomeIndex = 3 };
            var rng = new RunRandom(9);
            for (int n = 0; n < 400; n++)
                foreach (var e in Gen(g, rng, _state, ctx)) Assert.AreNotEqual("DUO", e.Definition.Id);

            _state.Acquire(a, Rarity.Common);
            _state.Acquire(b, Rarity.Common);
            bool seen = false;
            for (int n = 0; n < 1000 && !seen; n++)
                foreach (var e in Gen(g, rng, _state, ctx))
                    if (e.Definition.Id == "DUO") { seen = true; Assert.AreEqual(Rarity.Epic, e.Rarity); Assert.IsTrue(e.IsDuo); }
            Assert.IsTrue(seen);
        }

        [Test]
        public void OwnedBoons_AppearAsUpgradesUntilMaxed()
        {
            var only = new List<BoonDefinition> { BoonTestUtil.Make("ONE", levels: 2), BoonTestUtil.Make("TWO", levels: 2) };
            var g = new BoonOfferGenerator(only, _settings);
            _state.Acquire(only[0], Rarity.Rare);
            var offer = Gen(g, new RunRandom(3), _state, default);
            BoonOfferEntry one = offer.Find(e => e.Definition.Id == "ONE");
            Assert.IsTrue(one.IsUpgrade);
            Assert.AreEqual(2, one.Level);
            Assert.AreEqual(Rarity.Rare, one.Rarity);

            _state.Acquire(only[0], Rarity.Common); // now level 2 = max
            offer = Gen(g, new RunRandom(3), _state, default);
            Assert.IsNull(offer.Find(e => e.Definition.Id == "ONE").Definition);
        }

        [Test]
        public void Exclude_IsHonouredWhenPoolAllows()
        {
            var g = new BoonOfferGenerator(_pool, _settings);
            var exclude = new HashSet<string> { "C0", "C1", "C2", "C3", "C4", "C5" };
            var rng = new RunRandom(11);
            for (int n = 0; n < 200; n++)
                foreach (var e in Gen(g, rng, _state, new OfferContext { BiomeIndex = 0 }, exclude))
                    Assert.IsFalse(exclude.Contains(e.Definition.Id));
        }

        [Test]
        public void FirstOffer_GuaranteesAnElementCard()
        {
            var g = new BoonOfferGenerator(_pool, _settings);
            var rng = new RunRandom(21);
            for (int n = 0; n < 300; n++)
            {
                var offer = Gen(g, rng, _state, new OfferContext { GuaranteeElement = true });
                Assert.IsTrue(offer.Exists(e => e.Definition.Category == BoonCategory.Element));
            }
        }
    }
}
