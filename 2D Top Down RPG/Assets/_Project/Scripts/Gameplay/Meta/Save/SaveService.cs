using System;
using System.IO;
using EmberWick.Roguelite.Core;
using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>
    /// Slot persistence in <c>persistentDataPath/saves/slot_{n}.json</c> (slot index is 0-based). Holds the active slot's
    /// <see cref="SaveData"/>, counts play time (unscaled) and raises save started/finished events for the autosave icon.
    /// CreateSlot also activates the new slot. Registers itself in Services (Awake) and unregisters on destroy.
    /// </summary>
    [DefaultExecutionOrder(-900)]
    public sealed class SaveService : MonoBehaviour, ISaveService, ISaveDataProvider
    {
        private const string SaveFolder = "saves";

        [SerializeField] private MetaConfig _config;

        private SaveFileStore _store;
        private SaveData _active;
        private int _activeSlot = -1;
        private int _slotCount;
        private bool _registered;

        public int SlotCount => _slotCount;
        public int ActiveSlot => _activeSlot;
        public SaveData ActiveData => _active;
        public SaveFileStore Store => _store;
        /// <summary>True when the last LoadSlot had to use the .bak file.</summary>
        public bool LastLoadRecoveredFromBackup { get; private set; }
        public event Action<int> SlotChanged;

        private void Awake()
        {
            if (_store == null)
            {
                int slots = _config != null ? _config.SlotCount : 10;
                Initialize(new SaveFileStore(Path.Combine(Application.persistentDataPath, SaveFolder), slots), slots);
            }
            Register();
        }

        private void OnDestroy()
        {
            if (!_registered) return;
            _registered = false;
            Services.Unregister<ISaveService>(this);
            Services.Unregister<ISaveDataProvider>(this);
        }

        /// <summary>Supplies the store (tests / custom paths). Called automatically in Awake when not done earlier.</summary>
        public void Initialize(SaveFileStore store, int slotCount, MetaConfig config = null)
        {
            _store = store ?? throw new ArgumentNullException(nameof(store));
            _slotCount = slotCount;
            if (config != null) _config = config;
        }

        /// <summary>Re-registers in <see cref="Services"/> (the flow controller calls this after a Services reset).</summary>
        public void Register()
        {
            Services.Register<ISaveService>(this);
            Services.Register<ISaveDataProvider>(this);
            _registered = true;
        }

        private void Update()
        {
            if (_active != null) _active.playSeconds += Time.unscaledDeltaTime;
        }

        private void OnApplicationPause(bool paused) { if (paused) SaveActive(); }
        private void OnApplicationQuit() => SaveActive();

        public SlotSummary GetSummary(int slot)
        {
            var summary = new SlotSummary { Index = slot, IsEmpty = true, UnlockedWeaponIds = Array.Empty<string>() };
            if (!_store.IsValidSlot(slot)) return summary;
            SaveData data = slot == _activeSlot ? _active : null;
            if (data == null && !_store.TryRead(slot, out data, false)) return summary;
            summary.IsEmpty = false;
            summary.ProfileName = data.profileName;
            summary.PlaySeconds = data.playSeconds;
            summary.LastPlayedIso = data.lastPlayedIso;
            summary.FurthestBiome = data.stats.furthestBiome;
            summary.HasSuspendedRun = data.hasSuspendedRun;
            summary.UnlockedWeaponIds = data.unlockedWeapons.ToArray();
            summary.CompletionPercent = data.ComputeCompletion(
                _config != null ? _config.AltarTierTotal : 0, _config != null ? _config.WeaponTotal : 0, _config != null ? _config.CodexTotal : 0);
            return summary;
        }

        public bool CreateSlot(int slot, string profileName)
        {
            if (!_store.IsValidSlot(slot) || _store.SlotExists(slot)) return false;
            string name = SanitizeName(profileName);
            if (name.Length == 0) return false;
            SaveData data = SaveData.CreateNew(name, DateTime.UtcNow.ToString("o"), _config != null ? _config.StartingWeaponIds : null);
            if (!_store.Write(slot, data)) return false;
            return LoadSlot(slot);
        }

        public bool LoadSlot(int slot)
        {
            if (!_store.IsValidSlot(slot)) return false;
            if (!_store.TryRead(slot, out SaveData data)) return false;
            LastLoadRecoveredFromBackup = _store.LastLoadRecoveredFromBackup;
            _active = data;
            _activeSlot = slot;
            if (LastLoadRecoveredFromBackup) EventBus<SaveRecoveredEvent>.Raise(new SaveRecoveredEvent { Slot = slot });
            SlotChanged?.Invoke(slot);
            return true;
        }

        public bool DeleteSlot(int slot)
        {
            if (!_store.IsValidSlot(slot)) return false;
            bool deleted = _store.Delete(slot);
            if (deleted && slot == _activeSlot)
            {
                _active = null;
                _activeSlot = -1;
                SlotChanged?.Invoke(-1);
            }
            return deleted;
        }

        public bool RenameSlot(int slot, string profileName)
        {
            string name = SanitizeName(profileName);
            if (name.Length == 0 || !_store.IsValidSlot(slot)) return false;
            if (slot == _activeSlot) { _active.profileName = name; SaveActive(); return true; }
            if (!_store.TryRead(slot, out SaveData data)) return false;
            data.profileName = name;
            return _store.Write(slot, data);
        }

        public void SaveActive()
        {
            if (_active == null || _store == null) return;
            _active.lastPlayedIso = DateTime.UtcNow.ToString("o");
            EventBus<SaveStartedEvent>.Raise(new SaveStartedEvent { Slot = _activeSlot });
            bool ok = _store.Write(_activeSlot, _active);
            EventBus<SaveFinishedEvent>.Raise(new SaveFinishedEvent { Slot = _activeSlot, Success = ok });
        }

        private string SanitizeName(string name)
        {
            string trimmed = (name ?? string.Empty).Trim();
            int max = _config != null ? _config.MaxProfileNameLength : 16;
            return trimmed.Length > max ? trimmed.Substring(0, max) : trimmed;
        }
    }
}
