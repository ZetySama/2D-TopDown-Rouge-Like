using System;
using System.IO;
using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    public enum SaveLoadStatus { None, Ok, RecoveredFromBackup, Missing, Corrupt, TooNew }

    /// <summary>
    /// Plain C# slot file store (path injected, tests use a temp folder). Writes slot_{n}.json atomically with a .bak;
    /// reads fall back to the .bak when the main file is corrupt and report it via <see cref="LastLoadRecoveredFromBackup"/>.
    /// </summary>
    public sealed class SaveFileStore
    {
        private const string SlotPrefix = "slot_";
        private const string SlotExtension = ".json";

        private readonly SaveMigrations _migrations;

        public SaveFileStore(string directory, int slotCount, SaveMigrations migrations = null)
        {
            if (string.IsNullOrEmpty(directory)) throw new ArgumentException("Directory required.", nameof(directory));
            Directory = directory;
            SlotCount = slotCount;
            _migrations = migrations ?? SaveMigrations.CreateDefault();
        }

        public string Directory { get; }
        public int SlotCount { get; }
        public SaveLoadStatus LastLoadStatus { get; private set; }
        public bool LastLoadRecoveredFromBackup => LastLoadStatus == SaveLoadStatus.RecoveredFromBackup;
        /// <summary>True when the last parsed file needed migration (caller should save to persist it).</summary>
        public bool LastLoadMigrated { get; private set; }

        public string GetPath(int slot) => Path.Combine(Directory, SlotPrefix + slot + SlotExtension);

        public bool IsValidSlot(int slot) => slot >= 0 && slot < SlotCount;

        public bool SlotExists(int slot)
            => IsValidSlot(slot) && (File.Exists(GetPath(slot)) || File.Exists(GetPath(slot) + AtomicFileIO.BackupSuffix));

        public bool Write(int slot, SaveData data)
        {
            if (!IsValidSlot(slot) || data == null) return false;
            try
            {
                data.saveVersion = _migrations.CurrentVersion;
                AtomicFileIO.Write(GetPath(slot), JsonUtility.ToJson(data), IsParsable);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError($"[Save] Write failed for slot {slot}: {e.Message}");
                return false;
            }
        }

        /// <summary>Reads a slot. With <paramref name="repair"/> a recovered backup is copied back over the corrupt main file.</summary>
        public bool TryRead(int slot, out SaveData data, bool repair = true)
        {
            data = null;
            LastLoadMigrated = false;
            LastLoadStatus = SaveLoadStatus.None;
            if (!IsValidSlot(slot)) { LastLoadStatus = SaveLoadStatus.Missing; return false; }

            string path = GetPath(slot);
            string bak = path + AtomicFileIO.BackupSuffix;
            bool hadMain = File.Exists(path);
            SaveLoadStatus mainFailure = SaveLoadStatus.Corrupt;

            if (hadMain && AtomicFileIO.TryReadText(path, out string mainText))
            {
                SaveLoadStatus status = Parse(mainText, out data);
                if (status == SaveLoadStatus.Ok) { LastLoadStatus = SaveLoadStatus.Ok; return true; }
                mainFailure = status;
            }

            if (File.Exists(bak) && AtomicFileIO.TryReadText(bak, out string bakText) && Parse(bakText, out data) == SaveLoadStatus.Ok)
            {
                LastLoadStatus = SaveLoadStatus.RecoveredFromBackup;
                if (repair) TryRestoreMain(path, bak);
                return true;
            }

            data = null;
            LastLoadStatus = hadMain || File.Exists(bak) ? mainFailure : SaveLoadStatus.Missing;
            return false;
        }

        public bool Delete(int slot)
        {
            if (!IsValidSlot(slot)) return false;
            string path = GetPath(slot);
            try
            {
                if (File.Exists(path)) File.Delete(path);
                if (File.Exists(path + AtomicFileIO.BackupSuffix)) File.Delete(path + AtomicFileIO.BackupSuffix);
                if (File.Exists(path + AtomicFileIO.TempSuffix)) File.Delete(path + AtomicFileIO.TempSuffix);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError($"[Save] Delete failed for slot {slot}: {e.Message}");
                return false;
            }
        }

        private SaveLoadStatus Parse(string json, out SaveData data)
        {
            data = null;
            if (string.IsNullOrWhiteSpace(json) || json.TrimStart()[0] != '{' || json.TrimEnd()[json.TrimEnd().Length - 1] != '}') return SaveLoadStatus.Corrupt;
            SaveData parsed;
            // JsonUtility fills missing fields from initializers (saveVersion = CurrentVersion), so "{}" would look valid.
            if (json.IndexOf("\"saveVersion\"", StringComparison.Ordinal) < 0) return SaveLoadStatus.Corrupt;
            try { parsed = JsonUtility.FromJson<SaveData>(json); }
            catch (Exception) { return SaveLoadStatus.Corrupt; }
            if (parsed == null || parsed.saveVersion <= 0) return SaveLoadStatus.Corrupt;
            MigrationResult result = _migrations.Migrate(parsed);
            if (result == MigrationResult.TooNew) return SaveLoadStatus.TooNew;
            if (result == MigrationResult.Invalid || result == MigrationResult.MissingStep) return SaveLoadStatus.Corrupt;
            LastLoadMigrated = result == MigrationResult.Migrated;
            data = parsed;
            return SaveLoadStatus.Ok;
        }

        private bool IsParsable(string json) => Parse(json, out _) == SaveLoadStatus.Ok;

        private static void TryRestoreMain(string path, string bak)
        {
            try { File.Copy(bak, path, true); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning("[Save] Could not restore main file from backup: " + e.Message);
            }
        }
    }
}
