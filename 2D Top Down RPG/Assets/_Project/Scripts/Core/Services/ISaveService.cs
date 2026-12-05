using System;

namespace EmberWick.Roguelite.Core
{
    /// <summary>Summary of one save slot for the slot select screen.</summary>
    [Serializable]
    public struct SlotSummary
    {
        public int Index;
        public bool IsEmpty;
        public string ProfileName;
        public double PlaySeconds;
        public string LastPlayedIso;
        public int FurthestBiome;
        public float CompletionPercent;
        public bool HasSuspendedRun;
        public string[] UnlockedWeaponIds;
    }

    /// <summary>
    /// Slot-based persistence (JSON, atomic write, .bak, migration). Implemented in Gameplay (Meta/Save).
    /// UI talks to it only through this interface.
    /// </summary>
    public interface ISaveService
    {
        int SlotCount { get; }
        int ActiveSlot { get; }
        SlotSummary GetSummary(int slot);
        bool CreateSlot(int slot, string profileName);
        bool LoadSlot(int slot);
        bool DeleteSlot(int slot);
        bool RenameSlot(int slot, string profileName);
        void SaveActive();
        event Action<int> SlotChanged;
    }

    /// <summary>Global settings (not per slot): audio volumes, display, gameplay accessibility, language.</summary>
    public interface ISettingsService
    {
        float GetFloat(string key, float fallback);
        void SetFloat(string key, float value);
        int GetInt(string key, int fallback);
        void SetInt(string key, int value);
        void Save();
        event Action<string> Changed;
    }
}
