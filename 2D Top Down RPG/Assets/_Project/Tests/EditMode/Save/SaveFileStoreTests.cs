using System.IO;
using EmberWick.Roguelite.Core;
using EmberWick.Roguelite.Gameplay;
using NUnit.Framework;

namespace EmberWick.Roguelite.Tests
{
    public class SaveFileStoreTests
    {
        private string _dir;
        private SaveFileStore _store;

        [SetUp] public void SetUp() { _dir = SaveTestUtil.NewTempDir(); _store = new SaveFileStore(_dir, 10); }
        [TearDown] public void TearDown() => SaveTestUtil.DeleteDir(_dir);

        [Test]
        public void SerializeDeserialize_IsEqual()
        {
            SaveData original = SaveTestUtil.MakeRich("Ayşe", 42);
            Assert.IsTrue(_store.Write(0, original));
            Assert.IsTrue(_store.TryRead(0, out SaveData loaded));
            Assert.AreEqual(SaveTestUtil.Json(original), SaveTestUtil.Json(loaded));
            Assert.AreEqual("Ayşe", loaded.profileName);
            Assert.AreEqual(1234.5, loaded.playSeconds, 1e-6);
            Assert.AreEqual(3, loaded.GetAltarLevel("maxHealth"));
            Assert.AreEqual(original.suspendedRun.run.Rng.Combat.S0, loaded.suspendedRun.run.Rng.Combat.S0);
            Assert.AreEqual(original.suspendedRun.run.Rng.Loot.S1, loaded.suspendedRun.run.Rng.Loot.S1);
            CollectionAssert.AreEqual(original.suspendedRun.run.VisitedPath, loaded.suspendedRun.run.VisitedPath);
            Assert.AreEqual("B_AS_01", loaded.suspendedRun.boons[0].id);
            Assert.IsTrue(loaded.suspendedRun.extraLifeUsed);
        }

        [Test]
        public void Write_UsesSlotFileName_AndLeavesNoTempFile()
        {
            _store.Write(3, SaveTestUtil.MakeRich("A", 1));
            Assert.IsTrue(File.Exists(Path.Combine(_dir, "slot_3.json")));
            Assert.IsFalse(File.Exists(Path.Combine(_dir, "slot_3.json.tmp")));
        }

        [Test]
        public void SecondWrite_CreatesBackupOfPreviousVersion()
        {
            _store.Write(0, SaveTestUtil.MakeRich("First", 1));
            _store.Write(0, SaveTestUtil.MakeRich("Second", 2));
            Assert.IsTrue(File.Exists(_store.GetPath(0) + ".bak"));
            string bak = File.ReadAllText(_store.GetPath(0) + ".bak");
            StringAssert.Contains("First", bak);
        }

        [Test]
        public void CorruptMain_RecoversFromBackup_AndRepairsMain()
        {
            _store.Write(0, SaveTestUtil.MakeRich("Old", 1));
            _store.Write(0, SaveTestUtil.MakeRich("New", 2));
            File.WriteAllText(_store.GetPath(0), "{ this is not json");

            Assert.IsTrue(_store.TryRead(0, out SaveData data));
            Assert.AreEqual("Old", data.profileName);
            Assert.IsTrue(_store.LastLoadRecoveredFromBackup);
            Assert.AreEqual(SaveLoadStatus.RecoveredFromBackup, _store.LastLoadStatus);

            Assert.IsTrue(_store.TryRead(0, out SaveData again));
            Assert.AreEqual("Old", again.profileName);
            Assert.IsFalse(_store.LastLoadRecoveredFromBackup, "main file was repaired from the backup");
        }

        [Test]
        public void TruncatedMain_RecoversFromBackup()
        {
            _store.Write(0, SaveTestUtil.MakeRich("Old", 1));
            _store.Write(0, SaveTestUtil.MakeRich("New", 2));
            string full = File.ReadAllText(_store.GetPath(0));
            File.WriteAllText(_store.GetPath(0), full.Substring(0, full.Length / 2));
            Assert.IsTrue(_store.TryRead(0, out SaveData data));
            Assert.AreEqual("Old", data.profileName);
            Assert.IsTrue(_store.LastLoadRecoveredFromBackup);
        }

        [Test]
        public void MainMissing_BackupPresent_Recovers()
        {
            _store.Write(0, SaveTestUtil.MakeRich("Old", 1));
            _store.Write(0, SaveTestUtil.MakeRich("New", 2));
            File.Delete(_store.GetPath(0));
            Assert.IsTrue(_store.TryRead(0, out SaveData data));
            Assert.AreEqual("Old", data.profileName);
            Assert.IsTrue(_store.LastLoadRecoveredFromBackup);
        }

        [Test]
        public void BothCorrupt_Fails_WithCorruptStatus()
        {
            _store.Write(0, SaveTestUtil.MakeRich("Old", 1));
            _store.Write(0, SaveTestUtil.MakeRich("New", 2));
            File.WriteAllText(_store.GetPath(0), "garbage");
            File.WriteAllText(_store.GetPath(0) + ".bak", "{}");
            Assert.IsFalse(_store.TryRead(0, out SaveData data));
            Assert.IsNull(data);
            Assert.AreEqual(SaveLoadStatus.Corrupt, _store.LastLoadStatus);
        }

        [Test]
        public void CorruptMain_DoesNotOverwriteGoodBackupOnNextWrite()
        {
            _store.Write(0, SaveTestUtil.MakeRich("Good", 1));
            _store.Write(0, SaveTestUtil.MakeRich("Newer", 2));
            File.WriteAllText(_store.GetPath(0), "corrupt");
            _store.Write(0, SaveTestUtil.MakeRich("Newest", 3));
            StringAssert.Contains("Good", File.ReadAllText(_store.GetPath(0) + ".bak"));
            Assert.IsTrue(_store.TryRead(0, out SaveData data));
            Assert.AreEqual("Newest", data.profileName);
        }

        [Test]
        public void EmptySlot_ReportsMissing()
        {
            Assert.IsFalse(_store.SlotExists(4));
            Assert.IsFalse(_store.TryRead(4, out _));
            Assert.AreEqual(SaveLoadStatus.Missing, _store.LastLoadStatus);
        }

        [Test]
        public void InvalidSlotIndex_IsRejected()
        {
            Assert.IsFalse(_store.Write(-1, new SaveData()));
            Assert.IsFalse(_store.Write(10, new SaveData()));
            Assert.IsFalse(_store.TryRead(10, out _));
        }

        [Test]
        public void TenSlots_AreIndependent()
        {
            for (int i = 0; i < 10; i++) Assert.IsTrue(_store.Write(i, SaveTestUtil.MakeRich("Profile" + i, i + 1)));
            _store.Delete(4);
            for (int i = 0; i < 10; i++)
            {
                if (i == 4) { Assert.IsFalse(_store.SlotExists(i)); continue; }
                Assert.IsTrue(_store.TryRead(i, out SaveData d));
                Assert.AreEqual("Profile" + i, d.profileName);
                Assert.AreEqual(150 + i + 1, d.emberShards);
                Assert.AreEqual(i + 1, d.suspendedRun.run.Seed);
            }
        }

        [Test]
        public void ModifyingOneSlot_DoesNotChangeOthers()
        {
            _store.Write(0, SaveTestUtil.MakeRich("A", 1));
            _store.Write(1, SaveTestUtil.MakeRich("B", 2));
            _store.TryRead(0, out SaveData a);
            a.emberShards = 9999;
            _store.Write(0, a);
            _store.TryRead(1, out SaveData b);
            Assert.AreEqual(152, b.emberShards);
        }

        [Test]
        public void Delete_RemovesMainBackupAndTemp()
        {
            _store.Write(2, SaveTestUtil.MakeRich("A", 1));
            _store.Write(2, SaveTestUtil.MakeRich("B", 2));
            Assert.IsTrue(_store.Delete(2));
            Assert.IsFalse(File.Exists(_store.GetPath(2)));
            Assert.IsFalse(File.Exists(_store.GetPath(2) + ".bak"));
        }
    }
}
