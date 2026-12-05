using System.IO;
using EmberWick.Roguelite.Gameplay;
using NUnit.Framework;

namespace EmberWick.Roguelite.Tests
{
    public class SettingsAndTallyTests
    {
        private string _dir;

        [SetUp] public void SetUp() => _dir = SaveTestUtil.NewTempDir();
        [TearDown] public void TearDown() => SaveTestUtil.DeleteDir(_dir);

        [Test]
        public void Settings_FallbackWhenMissing()
        {
            var s = new SettingsService(_dir);
            Assert.AreEqual(0.8f, s.GetFloat(SettingsKeys.AudioMaster, 0.8f));
            Assert.AreEqual(3, s.GetInt(SettingsKeys.DisplayFpsLimit, 3));
        }

        [Test]
        public void Settings_RoundTripAcrossInstances()
        {
            var a = new SettingsService(_dir);
            a.SetFloat(SettingsKeys.AudioMusic, 0.25f);
            a.SetInt(SettingsKeys.DisplayFullscreen, 0);
            a.SetInt(SettingsKeys.Language, 1);
            a.Save();
            var b = new SettingsService(_dir);
            Assert.AreEqual(0.25f, b.GetFloat(SettingsKeys.AudioMusic, 1f));
            Assert.AreEqual(0, b.GetInt(SettingsKeys.DisplayFullscreen, 1));
            Assert.AreEqual(1, b.GetInt(SettingsKeys.Language, 0));
        }

        [Test]
        public void Settings_ChangedFiresOnlyOnRealChange()
        {
            var s = new SettingsService(_dir);
            int count = 0;
            s.Changed += _ => count++;
            s.SetFloat(SettingsKeys.AudioSfx, 0.5f);
            s.SetFloat(SettingsKeys.AudioSfx, 0.5f);
            s.SetFloat(SettingsKeys.AudioSfx, 0.6f);
            Assert.AreEqual(2, count);
        }

        [Test]
        public void Settings_CorruptFile_RecoversFromBackup()
        {
            var a = new SettingsService(_dir);
            a.SetInt(SettingsKeys.Language, 1);
            a.Save();
            a.SetInt(SettingsKeys.Language, 0);
            a.Save();
            File.WriteAllText(Path.Combine(_dir, SettingsService.FileName), "oops");
            var b = new SettingsService(_dir);
            Assert.AreEqual(1, b.GetInt(SettingsKeys.Language, 99), "backup holds the previous good file");
        }

        [Test]
        public void Settings_AreIndependentFromSlots()
        {
            var store = new SaveFileStore(Path.Combine(_dir, "saves"), 10);
            store.Write(0, SaveTestUtil.MakeRich("A", 1));
            var s = new SettingsService(_dir);
            s.SetInt(SettingsKeys.Language, 1);
            s.Save();
            Assert.IsTrue(store.TryRead(0, out SaveData d));
            Assert.AreEqual("A", d.profileName);
            Assert.IsTrue(File.Exists(Path.Combine(_dir, SettingsService.FileName)));
        }

        [Test]
        public void Tally_ExportImport_RoundTrips()
        {
            var t = new RunTally { StartTime = 10f };
            t.AddElite(); t.AddElite();
            t.AddDamage(120f);
            t.AddBoss(0, true);
            var saved = new SuspendedRunData();
            t.Export(saved, 70f);
            Assert.AreEqual(60f, saved.elapsedSeconds, 1e-4f);

            var restored = new RunTally();
            restored.Import(saved, 200f);
            Assert.AreEqual(2, restored.ElitesKilled);
            Assert.AreEqual(1, restored.BossesKilled);
            Assert.AreEqual(1, restored.FirstTimeBossKills);
            Assert.IsTrue(restored.HeartPending);
            Assert.AreEqual(120f, restored.DamageDealt, 1e-4f);
            Assert.AreEqual(75f, restored.ElapsedSeconds(215f), 1e-4f);
        }

        [Test]
        public void Tally_BossCountedOncePerBiome_AndHeartOnce()
        {
            var t = new RunTally();
            t.AddBoss(1, true);
            t.AddBoss(1, true);
            Assert.AreEqual(1, t.BossesKilled);
            Assert.IsTrue(t.ConsumeHeart());
            Assert.IsFalse(t.ConsumeHeart());
        }

        [Test]
        public void Completion_AveragesAvailableParts()
        {
            SaveData d = SaveData.CreateNew("A", "n", new[] { "sword" });
            d.SetAltarLevel("maxHealth", 5);
            Assert.AreEqual((0.5f + 1f / 6f) / 2f * 100f, d.ComputeCompletion(10, 6, 0), 1e-3f);
            Assert.AreEqual(0f, d.ComputeCompletion(0, 0, 0));
        }
    }
}
