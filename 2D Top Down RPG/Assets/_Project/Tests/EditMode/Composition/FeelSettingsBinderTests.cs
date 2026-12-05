using System;
using System.Collections.Generic;
using EmberWick.Roguelite.Composition;
using EmberWick.Roguelite.Core;
using EmberWick.Roguelite.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace EmberWick.Roguelite.Tests.Composition
{
    public class FeelSettingsBinderTests
    {
        private sealed class FakeSettings : ISettingsService
        {
            public readonly Dictionary<string, float> Floats = new Dictionary<string, float>();
            public readonly Dictionary<string, int> Ints = new Dictionary<string, int>();
            public float GetFloat(string key, float fallback) => Floats.TryGetValue(key, out float v) ? v : fallback;
            public void SetFloat(string key, float value) => Floats[key] = value;
            public int GetInt(string key, int fallback) => Ints.TryGetValue(key, out int v) ? v : fallback;
            public void SetInt(string key, int value) => Ints[key] = value;
            public void Save() { }
            public event Action<string> Changed { add { } remove { } }
        }

        private FeelSettings _feel;

        [SetUp]
        public void SetUp() => _feel = ScriptableObject.CreateInstance<FeelSettings>();

        [TearDown]
        public void TearDown() => UnityEngine.Object.DestroyImmediate(_feel);

        [Test]
        public void ApplyAll_WritesStoredValues()
        {
            var s = new FakeSettings();
            s.Floats[SettingsKeys.GameplayScreenShake] = 0.25f;
            s.Floats[SettingsKeys.GameplayVignette] = 0.5f;
            s.Ints[SettingsKeys.GameplayFlashes] = 0;
            s.Ints[SettingsKeys.GameplayDamageNumbers] = 0;
            FeelSettingsBinder.ApplyAll(s, _feel);
            Assert.AreEqual(0.25f, _feel.ScreenShakeMultiplier, 0.0001f);
            Assert.AreEqual(0.5f, _feel.VignetteMultiplier, 0.0001f);
            Assert.AreEqual(0f, _feel.FlashMultiplier, 0.0001f);
            Assert.IsFalse(_feel.DamageNumbersEnabled);
        }

        [Test]
        public void ApplyAll_MissingKeys_KeepCurrentValues()
        {
            FeelSettingsBinder.ApplyAll(new FakeSettings(), _feel);
            Assert.AreEqual(1f, _feel.ScreenShakeMultiplier, 0.0001f);
            Assert.AreEqual(1f, _feel.FlashMultiplier, 0.0001f);
            Assert.AreEqual(1f, _feel.VignetteMultiplier, 0.0001f);
            Assert.IsTrue(_feel.DamageNumbersEnabled);
        }

        [Test]
        public void Apply_SingleKey_LeavesOthersUntouched()
        {
            var s = new FakeSettings();
            s.Floats[SettingsKeys.GameplayScreenShake] = 0f;
            s.Floats[SettingsKeys.GameplayVignette] = 0f;
            FeelSettingsBinder.Apply(s, _feel, SettingsKeys.GameplayScreenShake);
            Assert.AreEqual(0f, _feel.ScreenShakeMultiplier, 0.0001f);
            Assert.AreEqual(1f, _feel.VignetteMultiplier, 0.0001f);
        }

        [Test]
        public void Apply_UnrelatedKey_IsIgnored()
        {
            FeelSettingsBinder.Apply(new FakeSettings(), _feel, SettingsKeys.AudioMaster);
            Assert.AreEqual(1f, _feel.ScreenShakeMultiplier, 0.0001f);
        }
    }
}
