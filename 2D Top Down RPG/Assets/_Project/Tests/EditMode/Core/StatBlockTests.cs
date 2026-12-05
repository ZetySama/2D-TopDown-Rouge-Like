using NUnit.Framework;
using EmberWick.Roguelite.Core;

namespace EmberWick.Roguelite.Tests
{
    public class StatBlockTests
    {
        private const float Epsilon = 0.0001f;

        [TearDown] public void TearDown() { Services.Reset(); }

        [Test]
        public void NoModifiers_ReturnsBase()
        {
            var s = new StatBlock();
            s.SetBase(StatType.Damage, 10f);
            Assert.AreEqual(10f, s.Get(StatType.Damage), Epsilon);
        }

        [Test]
        public void Order_FlatThenPercentAddThenPercentMult()
        {
            var s = new StatBlock();
            s.SetBase(StatType.Damage, 10f);
            s.AddModifier(new StatModifier(StatType.Damage, ModifierKind.PercentMult, 0.2f));
            s.AddModifier(new StatModifier(StatType.Damage, ModifierKind.PercentAdd, 0.25f));
            s.AddModifier(new StatModifier(StatType.Damage, ModifierKind.PercentAdd, 0.25f));
            s.AddModifier(new StatModifier(StatType.Damage, ModifierKind.Flat, 5f));
            // (10 + 5) * (1 + 0.5) * 1.2 = 27
            Assert.AreEqual(27f, s.Get(StatType.Damage), Epsilon);
        }

        [Test]
        public void RemoveAllFromSource_RestoresValue()
        {
            var s = new StatBlock();
            s.SetBase(StatType.MoveSpeed, 4f);
            s.AddModifier(new StatModifier(StatType.MoveSpeed, ModifierKind.Flat, 2f, 0, 7));
            s.AddModifier(new StatModifier(StatType.MoveSpeed, ModifierKind.PercentAdd, 0.5f, 0, 7));
            s.AddModifier(new StatModifier(StatType.MoveSpeed, ModifierKind.Flat, 1f, 0, 8));
            Assert.AreEqual((4f + 3f) * 1.5f, s.Get(StatType.MoveSpeed), Epsilon);
            Assert.AreEqual(2, s.RemoveAllFromSource(7));
            Assert.AreEqual(5f, s.Get(StatType.MoveSpeed), Epsilon);
        }

        [Test]
        public void Stats_AreIndependent()
        {
            var s = new StatBlock();
            s.SetBase(StatType.Armor, 3f);
            s.AddModifier(new StatModifier(StatType.Damage, ModifierKind.Flat, 9f));
            Assert.AreEqual(3f, s.Get(StatType.Armor), Epsilon);
        }

        [Test]
        public void OnStatChanged_FiresWithOldAndNew()
        {
            var s = new StatBlock();
            s.SetBase(StatType.Luck, 1f);
            StatType gotType = default; float gotOld = -1f, gotNew = -1f; int calls = 0;
            s.OnStatChanged += (t, o, n) => { gotType = t; gotOld = o; gotNew = n; calls++; };
            s.AddModifier(new StatModifier(StatType.Luck, ModifierKind.Flat, 2f));
            Assert.AreEqual(1, calls);
            Assert.AreEqual(StatType.Luck, gotType);
            Assert.AreEqual(1f, gotOld, Epsilon);
            Assert.AreEqual(3f, gotNew, Epsilon);
        }

        [Test]
        public void RemoveModifier_RemovesExactMatch()
        {
            var s = new StatBlock();
            var m = new StatModifier(StatType.Damage, ModifierKind.Flat, 4f, 1, 2);
            s.AddModifier(m);
            Assert.IsTrue(s.RemoveModifier(m));
            Assert.IsFalse(s.RemoveModifier(m));
            Assert.AreEqual(0f, s.Get(StatType.Damage), Epsilon);
        }
    }
}
