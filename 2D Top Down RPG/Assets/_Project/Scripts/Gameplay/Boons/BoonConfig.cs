using System;
using EmberWick.Roguelite.Core;
using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>Rarity odds and offer rules (GDD 7.1, 7.5). Plain serializable data so tests can use the defaults.</summary>
    [Serializable]
    public sealed class BoonOfferSettings
    {
        public const int RarityCount = 4;

        [SerializeField] private int _cardCount = 3;
        [Tooltip("Rows per biome (Common, Rare, Epic, Legendary), flattened.")]
        [SerializeField] private float[] _biomeOdds =
        {
            0.70f, 0.25f, 0.05f, 0.00f,
            0.55f, 0.32f, 0.11f, 0.02f,
            0.40f, 0.36f, 0.18f, 0.06f,
            0.30f, 0.38f, 0.22f, 0.10f
        };
        [SerializeField] private float[] _eliteOdds = { 0f, 0.60f, 0.30f, 0.10f };
        [Tooltip("Probability mass moved from Common to Rare+ per Luck point (shrine tier).")]
        [SerializeField] private float _luckShiftPerPoint = 0.04f;
        [SerializeField] private float _upgradeWeight = 1f;
        [SerializeField] private float[] _rarityMultipliers = { 1f, 1.5f, 2f, 2.75f };

        public int CardCount => Mathf.Max(1, _cardCount);
        public float UpgradeWeight => _upgradeWeight;
        public float LuckShiftPerPoint => _luckShiftPerPoint;

        public float GetMultiplier(Rarity rarity)
        {
            int i = (int)rarity;
            return i >= 0 && i < _rarityMultipliers.Length ? _rarityMultipliers[i] : 1f;
        }

        /// <summary>Fills dest[4] with the rarity probabilities (sums to 1).</summary>
        public void GetOdds(int biomeIndex, bool elite, float luck, float[] dest)
        {
            int rows = _biomeOdds.Length / RarityCount;
            if (elite)
            {
                for (int i = 0; i < RarityCount; i++) dest[i] = _eliteOdds[i];
                if (biomeIndex < 1) { dest[(int)Rarity.Epic] += dest[(int)Rarity.Legendary]; dest[(int)Rarity.Legendary] = 0f; }
            }
            else
            {
                int row = Mathf.Clamp(biomeIndex, 0, rows - 1) * RarityCount;
                for (int i = 0; i < RarityCount; i++) dest[i] = _biomeOdds[row + i];
                float upper = dest[1] + dest[2] + dest[3];
                float shift = Mathf.Min(dest[0], Mathf.Max(0f, luck) * _luckShiftPerPoint);
                if (shift > 0f && upper > 0f)
                {
                    dest[0] -= shift;
                    for (int i = 1; i < RarityCount; i++) dest[i] += shift * (dest[i] / upper);
                }
            }
        }
    }

    /// <summary>Boon system configuration asset: catalog, offer rules, element numbers, optional VFX.</summary>
    [CreateAssetMenu(menuName = "EmberWick/Boon/Boon Config", fileName = "BoonConfig_Default")]
    public sealed class BoonConfig : ScriptableObject
    {
        [SerializeField] private BoonDefinition[] _catalog = Array.Empty<BoonDefinition>();
        [SerializeField] private BoonOfferSettings _offer = new BoonOfferSettings();
        [Header("Run")]
        [SerializeField] private int _rerollsPerRun = 1;
        [SerializeField] private float _slowMotionScale = 0.1f;
        [SerializeField] private float _slowMotionSeconds = 0.25f;
        [SerializeField, Range(0f, 1f)] private float _maxCooldownReduction = 0.4f;
        [Header("Elements (GDD 7.2)")]
        [SerializeField] private float _burnDps = 5f;
        [SerializeField] private float _burnDuration = 3f;
        [SerializeField] private float _chainRange = 4f;
        [SerializeField] private float[] _chainProfile = { 0.6f, 0.4f, 0.25f };
        [SerializeField] private float[] _plasmaChainProfile = { 0.8f, 0.55f, 0.35f, 0.35f };
        [SerializeField] private int _chainTargets = 3;
        [SerializeField] private float _chainWetBonus = 0.25f;
        [SerializeField] private float _steamRadius = 1.8f;
        [SerializeField] private float _steamDamage = 40f;
        [SerializeField] private float _spreadRadius = 3f;
        [SerializeField] private int _frostRotSpreadStacks = 5;
        [SerializeField] private float _frostRotFreezeExtra = 0.6f;
        [SerializeField] private float _plagueFlameMultiplier = 2f;
        [SerializeField] private int _staticDecayStacks = 2;
        [Header("Boon effects")]
        [SerializeField] private float _lonerCheckInterval = 0.25f;
        [SerializeField] private float _trailTickInterval = 0.5f;
        [SerializeField] private float _trailRadius = 0.8f;
        [SerializeField] private int _trailPoints = 4;
        [SerializeField] private float _meteorSearchRadius = 10f;
        [SerializeField] private float _meteorRadius = 1.2f;
        [SerializeField] private float _lethalGuardInvulnerability = 2f;
        [Header("Optional VFX")]
        [SerializeField] private PooledVfx _steamVfx;
        [SerializeField] private PooledVfx _chainVfx;
        [SerializeField] private PooledVfx _meteorVfx;
        [SerializeField] private PooledVfx _trailVfx;

        public BoonDefinition[] Catalog => _catalog;
        public BoonOfferSettings Offer => _offer;
        public int RerollsPerRun => _rerollsPerRun;
        public float SlowMotionScale => _slowMotionScale;
        public float SlowMotionSeconds => _slowMotionSeconds;
        public float MaxCooldownReduction => _maxCooldownReduction;
        public float BurnDps => _burnDps;
        public float BurnDuration => _burnDuration;
        public float ChainRange => _chainRange;
        public float[] ChainProfile => _chainProfile;
        public float[] PlasmaChainProfile => _plasmaChainProfile;
        public int ChainTargets => _chainTargets;
        public float ChainWetBonus => _chainWetBonus;
        public float SteamRadius => _steamRadius;
        public float SteamDamage => _steamDamage;
        public float SpreadRadius => _spreadRadius;
        public int FrostRotSpreadStacks => _frostRotSpreadStacks;
        public float FrostRotFreezeExtra => _frostRotFreezeExtra;
        public float PlagueFlameMultiplier => _plagueFlameMultiplier;
        public int StaticDecayStacks => _staticDecayStacks;
        public float LonerCheckInterval => _lonerCheckInterval;
        public float TrailTickInterval => _trailTickInterval;
        public float TrailRadius => _trailRadius;
        public int TrailPoints => _trailPoints;
        public float MeteorSearchRadius => _meteorSearchRadius;
        public float MeteorRadius => _meteorRadius;
        public float LethalGuardInvulnerability => _lethalGuardInvulnerability;
        public PooledVfx SteamVfx => _steamVfx;
        public PooledVfx ChainVfx => _chainVfx;
        public PooledVfx MeteorVfx => _meteorVfx;
        public PooledVfx TrailVfx => _trailVfx;
    }
}
