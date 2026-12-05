using System.IO;
using EmberWick.Roguelite.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace EmberWick.Roguelite.Tests
{
    public class SaveMigrationTests
    {
        private string _dir;

        [SetUp] public void SetUp() => _dir = SaveTestUtil.NewTempDir();
        [TearDown] public void TearDown() => SaveTestUtil.DeleteDir(_dir);

        [Test]
        public void CurrentVersion_NeedsNoMigration()
        {
            var data = new SaveData();
            Assert.AreEqual(MigrationResult.UpToDate, SaveMigrations.CreateDefault().Migrate(data));
        }

        [Test]
        public void Chain_RunsEveryStepInOrder()
        {
            var migrations = new SaveMigrations(3)
                .Add(1, d => d.profileName += "|1to2")
                .Add(2, d => d.profileName += "|2to3");
            var data = new SaveData { saveVersion = 1, profileName = "P" };
            Assert.AreEqual(MigrationResult.Migrated, migrations.Migrate(data));
            Assert.AreEqual("P|1to2|2to3", data.profileName);
            Assert.AreEqual(3, data.saveVersion);
        }

        [Test]
        public void NewerThanKnown_IsRejected()
        {
            var data = new SaveData { saveVersion = 9 };
            Assert.AreEqual(MigrationResult.TooNew, new SaveMigrations(2).Migrate(data));
        }

        [Test]
        public void MissingStep_IsReported()
        {
            var migrations = new SaveMigrations(3).Add(2, d => { });
            Assert.AreEqual(MigrationResult.MissingStep, migrations.Migrate(new SaveData { saveVersion = 1 }));
        }

        [Test]
        public void Store_MigratesOldFileOnLoad()
        {
            var v1Store = new SaveFileStore(_dir, 10, new SaveMigrations(1));
            SaveData old = SaveTestUtil.MakeRich("Old", 1);
            old.hasSuspendedRun = true;
            v1Store.Write(0, old);
            Assert.AreEqual(1, JsonUtility.FromJson<SaveData>(File.ReadAllText(v1Store.GetPath(0))).saveVersion);

            var v2 = new SaveMigrations(2).Add(1, d => { d.hasSuspendedRun = false; d.profileName += "_v2"; });
            var v2Store = new SaveFileStore(_dir, 10, v2);
            Assert.IsTrue(v2Store.TryRead(0, out SaveData loaded));
            Assert.AreEqual(2, loaded.saveVersion);
            Assert.AreEqual("Old_v2", loaded.profileName);
            Assert.IsFalse(loaded.hasSuspendedRun);
            Assert.IsTrue(v2Store.LastLoadMigrated);
            Assert.AreEqual(150 + 1, loaded.emberShards, "unrelated data survives the migration");
        }

        [Test]
        public void Store_WritesCurrentVersion()
        {
            var store = new SaveFileStore(_dir, 10, new SaveMigrations(2));
            store.Write(1, new SaveData { saveVersion = 1, profileName = "X" });
            Assert.AreEqual(2, JsonUtility.FromJson<SaveData>(File.ReadAllText(store.GetPath(1))).saveVersion);
        }

        [Test]
        public void Store_NewerFile_FailsWithTooNew()
        {
            var newer = new SaveFileStore(_dir, 10, new SaveMigrations(5));
            newer.Write(0, SaveTestUtil.MakeRich("Future", 1));
            var older = new SaveFileStore(_dir, 10, new SaveMigrations(1));
            Assert.IsFalse(older.TryRead(0, out _));
            Assert.AreEqual(SaveLoadStatus.TooNew, older.LastLoadStatus);
        }
    }
}
