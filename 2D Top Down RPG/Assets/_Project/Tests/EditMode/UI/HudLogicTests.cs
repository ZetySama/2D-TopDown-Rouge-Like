using EmberWick.Roguelite.UI;
using NUnit.Framework;

namespace EmberWick.Roguelite.Tests.UI
{
    public class HudLogicTests
    {
        [Test]
        public void Chip_HoldsDuringDelay()
        {
            var m = new ChipBarModel(0.35f, 0.4f);
            m.SetValue(1f, true);
            m.SetValue(0.5f);
            m.Tick(0.3f);
            Assert.AreEqual(1f, m.Chip, 1e-5f);
            Assert.AreEqual(0.5f, m.Fill, 1e-5f);
            Assert.IsTrue(m.IsAnimating);
        }

        [Test]
        public void Chip_ReachesTargetAfterDelayPlusDuration()
        {
            var m = new ChipBarModel(0.35f, 0.4f);
            m.SetValue(1f, true);
            m.SetValue(0.5f);
            m.Tick(0.35f);
            m.Tick(0.2f);
            Assert.Less(m.Chip, 1f);
            Assert.Greater(m.Chip, 0.5f);
            m.Tick(0.5f);
            Assert.AreEqual(0.5f, m.Chip, 1e-5f);
            Assert.IsFalse(m.IsAnimating);
        }

        [Test]
        public void Chip_SnapsOnHeal()
        {
            var m = new ChipBarModel(0.35f, 0.4f);
            m.SetValue(0.4f, true);
            m.SetValue(0.9f);
            Assert.AreEqual(0.9f, m.Chip, 1e-5f);
            Assert.IsFalse(m.IsAnimating);
        }

        [Test]
        public void Chip_NewDamageRestartsDelay()
        {
            var m = new ChipBarModel(0.35f, 0.4f);
            m.SetValue(1f, true);
            m.SetValue(0.8f);
            m.Tick(0.5f);
            float mid = m.Chip;
            m.SetValue(0.4f);
            m.Tick(0.2f);
            Assert.AreEqual(mid, m.Chip, 1e-5f);
        }

        [Test]
        public void Chip_ClampsInput()
        {
            var m = new ChipBarModel(0.1f, 0.1f);
            m.SetValue(2f, true);
            Assert.AreEqual(1f, m.Fill);
            m.SetValue(-1f);
            Assert.AreEqual(0f, m.Fill);
        }

        [Test]
        public void TextCache_ReturnsSameInstanceAndFormat()
        {
            var c = new ValueTextCache();
            string a = c.Get(85, 100);
            string b = c.Get(85, 100);
            Assert.AreEqual("85/100", a);
            Assert.AreSame(a, b);
            Assert.AreEqual(1, c.Count);
            c.Get(84, 100);
            Assert.AreEqual(2, c.Count);
        }
    }
}
