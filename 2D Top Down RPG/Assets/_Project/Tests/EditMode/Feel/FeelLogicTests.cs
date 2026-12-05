using EmberWick.Roguelite.Core;
using EmberWick.Roguelite.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace EmberWick.Roguelite.Tests.Feel
{
    public class FeelLogicTests
    {
        private FeelSettings _settings;

        [SetUp] public void SetUp() { _settings = ScriptableObject.CreateInstance<FeelSettings>(); }
        [TearDown] public void TearDown() { Object.DestroyImmediate(_settings); }

        [Test]
        public void Style_PlayerDamageIsRedEvenIfCrit()
        {
            var s = DamageNumberStyleResolver.Resolve(_settings, true, true, DamageElement.Fire);
            Assert.AreEqual(_settings.DamagePlayerColor, s.Color);
        }

        [Test]
        public void Style_CritUsesCritColorAndScale()
        {
            var s = DamageNumberStyleResolver.Resolve(_settings, false, true, DamageElement.Ice);
            Assert.AreEqual(_settings.DamageCritColor, s.Color);
            Assert.AreEqual(_settings.DamageCritScale, s.Scale);
        }

        [Test]
        public void Style_ElementAndNormalColors()
        {
            Assert.AreEqual(_settings.DamagePoisonColor, DamageNumberStyleResolver.Resolve(_settings, false, false, DamageElement.Poison).Color);
            Assert.AreEqual(_settings.DamageNormalColor, DamageNumberStyleResolver.Resolve(_settings, false, false, DamageElement.None).Color);
        }

        [Test]
        public void Stacker_MergesWithinWindowOnly()
        {
            var st = new DamageNumberStacker(4);
            int a = st.Add(1, 0f, 0.15f, 10, out int t1, out bool s1);
            int b = st.Add(1, 0.1f, 0.15f, 5, out int t2, out bool s2);
            Assert.IsFalse(s1); Assert.IsTrue(s2);
            Assert.AreEqual(a, b); Assert.AreEqual(15, t2);
            st.Add(1, 0.5f, 0.15f, 7, out int t3, out bool s3);
            Assert.IsFalse(s3); Assert.AreEqual(7, t3);
        }

        [Test]
        public void Stacker_DifferentTargetsDoNotMerge()
        {
            var st = new DamageNumberStacker(4);
            st.Add(1, 0f, 0.15f, 10, out _, out _);
            st.Add(2, 0.05f, 0.15f, 4, out int total, out bool stacked);
            Assert.IsFalse(stacked); Assert.AreEqual(4, total);
        }

        [Test]
        public void Formatter_WritesDigits()
        {
            var buf = new char[DamageNumberFormatter.BufferSize];
            int len = DamageNumberFormatter.Write(1205, buf);
            Assert.AreEqual("1205", new string(buf, 0, len));
            len = DamageNumberFormatter.Write(0, buf);
            Assert.AreEqual("0", new string(buf, 0, len));
        }

        [Test]
        public void Accessibility_MultipliersScaleAndClamp()
        {
            _settings.ScreenShakeMultiplier = 0.5f;
            Assert.AreEqual(0.1f, _settings.ScaleShake(0.2f), 1e-5f);
            _settings.FlashMultiplier = 0f;
            Assert.AreEqual(0f, _settings.ScaleFlash(1f));
            _settings.VignetteMultiplier = 2f;
            Assert.AreEqual(1f, _settings.VignetteMultiplier);
        }

        [Test]
        public void FeelMath_HitstopAndFadeAndBlink()
        {
            Assert.AreEqual(0.06f, FeelMath.HitstopSeconds(60f, 0f), 1e-5f);
            Assert.AreEqual(0.12f, FeelMath.HitstopSeconds(60f, 2f), 1e-5f);
            Assert.AreEqual(1f, FeelMath.FadeAlpha(0.3f, 0.7f, 0.25f));
            Assert.AreEqual(0f, FeelMath.FadeAlpha(0.7f, 0.7f, 0.25f), 1e-5f);
            Assert.IsFalse(FeelMath.IsBlinkDim(0.01f, 8f));
            Assert.IsTrue(FeelMath.IsBlinkDim(0.07f, 8f));
        }
    }
}
