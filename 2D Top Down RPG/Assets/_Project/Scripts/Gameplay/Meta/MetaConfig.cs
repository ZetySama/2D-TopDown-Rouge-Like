using System;
using EmberWick.Roguelite.Core;
using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>Ember Shard income constants (GDD 11.4). Plain serializable so tests can use the defaults.</summary>
    [Serializable]
    public sealed class EconomySettings
    {
        [SerializeField] private int _shardsPerRoom = 3;
        [SerializeField] private int _shardsPerElite = 10;
        [SerializeField] private int _shardsPerBoss = 30;
        [SerializeField] private int _shardsFirstBossKill = 60;
        [SerializeField] private int _shardsVictory = 80;
        [Tooltip("Extra shard multiplier per active curse level (0.10 = +10%).")]
        [SerializeField] private float _curseBonusPerLevel = 0.10f;

        public int ShardsPerRoom => _shardsPerRoom;
        public int ShardsPerElite => _shardsPerElite;
        public int ShardsPerBoss => _shardsPerBoss;
        public int ShardsFirstBossKill => _shardsFirstBossKill;
        public int ShardsVictory => _shardsVictory;
        public float CurseBonusPerLevel => _curseBonusPerLevel;
    }

    /// <summary>Meta progression and save settings (slot count, economy, altar catalogue, flow timings).</summary>
    [CreateAssetMenu(menuName = "EmberWick/Meta/Meta Config", fileName = "MetaConfig_Default")]
    public sealed class MetaConfig : ConfigBase
    {
        [SerializeField, Min(1)] private int _slotCount = 10;
        [SerializeField, Min(1)] private int _maxProfileNameLength = 16;
        [SerializeField] private EconomySettings _economy = new EconomySettings();
        [SerializeField] private AltarUpgradeDefinition[] _altar = Array.Empty<AltarUpgradeDefinition>();
        [SerializeField] private string[] _startingWeaponIds = { "sword" };
        [Tooltip("Totals used for the slot completion percentage.")]
        [SerializeField, Min(0)] private int _weaponTotal = 6;
        [SerializeField, Min(0)] private int _codexTotal;
        [Header("Flow")]
        [Tooltip("Seconds between the player's death and the death screen.")]
        [SerializeField, Min(0f)] private float _deathScreenDelay = 1.6f;
        [Tooltip("Invulnerability after the Extra Life revive.")]
        [SerializeField, Min(0f)] private float _reviveInvulnerability = 2f;

        public int SlotCount => Mathf.Max(1, _slotCount);
        public int MaxProfileNameLength => Mathf.Max(1, _maxProfileNameLength);
        public EconomySettings Economy => _economy ?? (_economy = new EconomySettings());
        public AltarUpgradeDefinition[] Altar => _altar;
        public string[] StartingWeaponIds => _startingWeaponIds;
        public int WeaponTotal => _weaponTotal;
        public int CodexTotal => _codexTotal;
        public float DeathScreenDelay => _deathScreenDelay;
        public float ReviveInvulnerability => _reviveInvulnerability;

        public int AltarTierTotal
        {
            get
            {
                int total = 0;
                if (_altar != null) for (int i = 0; i < _altar.Length; i++) if (_altar[i] != null) total += _altar[i].MaxLevel;
                return total;
            }
        }

        public void Configure(int slotCount, EconomySettings economy, AltarUpgradeDefinition[] altar)
        {
            _slotCount = slotCount; _economy = economy ?? new EconomySettings(); _altar = altar ?? Array.Empty<AltarUpgradeDefinition>();
        }
    }
}
