using System.Collections.Generic;
using EmberWick.Roguelite.UI;
using NUnit.Framework;
using UnityEngine;

namespace EmberWick.Roguelite.Tests.UI
{
    public class SettingsLogicTests
    {
        [Test]
        public void SliderToDb_Endpoints()
        {
            Assert.AreEqual(SettingsLogic.MinDb, SettingsLogic.SliderToDb(0f), 1e-4f);
            Assert.AreEqual(0f, SettingsLogic.SliderToDb(1f), 1e-4f);
            Assert.AreEqual(-6.0206f, SettingsLogic.SliderToDb(0.5f), 1e-3f);
        }

        [Test]
        public void SliderDb_RoundTrips()
        {
            foreach (float v in new[] { 0.05f, 0.25f, 0.5f, 0.8f, 1f })
                Assert.AreEqual(v, SettingsLogic.DbToSlider(SettingsLogic.SliderToDb(v)), 1e-3f);
            Assert.AreEqual(0f, SettingsLogic.DbToSlider(SettingsLogic.MinDb), 1e-6f);
        }

        [Test]
        public void SliderToDb_ClampsOutOfRange()
        {
            Assert.AreEqual(0f, SettingsLogic.SliderToDb(5f), 1e-4f);
            Assert.AreEqual(SettingsLogic.MinDb, SettingsLogic.SliderToDb(-1f), 1e-4f);
        }

        [Test]
        public void Percent_RoundsAndClamps()
        {
            Assert.AreEqual("0%", SettingsLogic.PercentText(0f));
            Assert.AreEqual("80%", SettingsLogic.PercentText(0.8f));
            Assert.AreEqual("100%", SettingsLogic.PercentText(3f));
        }

        [TestCase(0, 1, 3, 1)]
        [TestCase(2, 1, 3, 0)]
        [TestCase(0, -1, 3, 2)]
        [TestCase(1, -4, 3, 0)]
        [TestCase(0, 1, 0, 0)]
        public void Wrap_StaysInRange(int index, int delta, int count, int expected)
        {
            Assert.AreEqual(expected, SettingsLogic.Wrap(index, delta, count));
        }

        [Test]
        public void FpsIndex_ExactNearestAndUnlimited()
        {
            Assert.AreEqual(1, SettingsLogic.FpsIndex(60));
            Assert.AreEqual(SettingsLogic.FpsOptions.Length - 1, SettingsLogic.FpsIndex(0));
            Assert.AreEqual(SettingsLogic.FpsOptions.Length - 1, SettingsLogic.FpsIndex(-1));
            Assert.AreEqual(4, SettingsLogic.FpsIndex(143));
        }

        [Test]
        public void Resolutions_AreDistinctAndSorted()
        {
            var source = new[]
            {
                new Resolution { width = 1920, height = 1080, refreshRateRatio = new RefreshRate { numerator = 60, denominator = 1 } },
                new Resolution { width = 1280, height = 720, refreshRateRatio = new RefreshRate { numerator = 60, denominator = 1 } },
                new Resolution { width = 1920, height = 1080, refreshRateRatio = new RefreshRate { numerator = 144, denominator = 1 } },
            };
            List<Vector2Int> list = SettingsLogic.BuildResolutionList(source);
            Assert.AreEqual(2, list.Count);
            Assert.AreEqual(new Vector2Int(1280, 720), list[0]);
            Assert.AreEqual(new Vector2Int(1920, 1080), list[1]);
            Assert.AreEqual("1920 x 1080", SettingsLogic.ResolutionText(list[1]));
        }

        [Test]
        public void FindResolution_ExactClosestAndEmpty()
        {
            var list = new List<Vector2Int> { new Vector2Int(1280, 720), new Vector2Int(1920, 1080), new Vector2Int(2560, 1440) };
            Assert.AreEqual(1, SettingsLogic.FindResolutionIndex(list, 1920, 1080));
            Assert.AreEqual(2, SettingsLogic.FindResolutionIndex(list, 3840, 2160));
            Assert.AreEqual(-1, SettingsLogic.FindResolutionIndex(new List<Vector2Int>(), 1, 1));
        }

        [Test]
        public void LabelKeys_AreComposed()
        {
            Assert.AreEqual("settings.action.Dash", SettingsLogic.ActionLabelKey("Dash"));
            Assert.AreEqual("settings.part.up", SettingsLogic.PartLabelKey("Up"));
        }
    }
}
