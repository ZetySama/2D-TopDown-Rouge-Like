using System.Collections.Generic;
using EmberWick.Roguelite.Gameplay;
using UnityEditor;
using UnityEngine;

namespace EmberWick.Roguelite.EditorTools
{
    /// <summary>Builds the permanent altar upgrades (GDD 10.2) and the MetaConfig asset. Idempotent: existing assets are updated.</summary>
    public static class MetaContentBuilder
    {
        private const string LogTag = "[MetaContent] ";
        private const string DataDir = "Assets/_Project/Data/Meta";
        private const string ConfigPath = DataDir + "/MetaConfig_Default.asset";
        private const int SlotCount = 10;

        [MenuItem("Tools/Setup/Build Meta Content")]
        public static void Build()
        {
            ContentUtil.EnsureFolder(DataDir);
            var defs = new List<AltarUpgradeDefinition>
            {
                Make("maxHealth", "Maks Can", "Her seviye +10 maksimum can.", AltarEffectKind.MaxHealth,
                    Tiers(10f, new[] { 30, 60, 100, 160, 250 })),
                Make("startDamage", "Başlangıç Hasarı", "Her seviye +%4 hasar.", AltarEffectKind.Damage,
                    Tiers(0.04f, new[] { 40, 80, 130, 200, 300 })),
                Make("dashCharge", "Dash Şarjı", "Her seviye +1 dash şarjı.", AltarEffectKind.DashCharges, new[]
                {
                    new AltarTier(150, 0, 1f), new AltarTier(400, 1, 1f)
                }),
                Make("extraLife", "Ölümden Dirilme", "Run başına bir kez, %30 / %50 canla dirilirsin.", AltarEffectKind.ExtraLife, new[]
                {
                    new AltarTier(300, 1, 0.30f), new AltarTier(700, 3, 0.50f)
                }),
                Make("reroll", "Reroll Hakkı", "Her seviye run başına +1 reroll.", AltarEffectKind.Reroll,
                    Tiers(1f, new[] { 80, 200, 400 })),
                Make("luck", "Şans", "Her seviye nadir boon olasılığını artırır.", AltarEffectKind.Luck,
                    Tiers(1f, new[] { 50, 100, 170, 260, 400 })),
                Make("startGold", "Başlangıç Altını", "Her seviye +20 başlangıç altını.", AltarEffectKind.StartingGold,
                    Tiers(20f, new[] { 20, 40, 70, 110, 170 })),
                Make("fountainHeal", "Fountain İyileşmesi", "Her seviye +%10 fountain iyileşmesi.", AltarEffectKind.FountainHeal,
                    Tiers(0.10f, new[] { 30, 70, 130, 220 }))
            };

            var config = LoadOrCreate<MetaConfig>(ConfigPath);
            config.Configure(SlotCount, new EconomySettings(), defs.ToArray());
            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssets();
            Debug.Log(LogTag + $"Built {defs.Count} altar upgrades and MetaConfig ({config.AltarTierTotal} tiers).");
        }

        private static AltarTier[] Tiers(float value, int[] shardCosts)
        {
            var tiers = new AltarTier[shardCosts.Length];
            for (int i = 0; i < shardCosts.Length; i++) tiers[i] = new AltarTier(shardCosts[i], 0, value);
            return tiers;
        }

        private static AltarUpgradeDefinition Make(string id, string nameTr, string descriptionTr, AltarEffectKind kind, AltarTier[] tiers)
        {
            var def = LoadOrCreate<AltarUpgradeDefinition>(DataDir + "/Altar_" + id + ".asset");
            def.Configure(id, nameTr, descriptionTr, kind, tiers);
            EditorUtility.SetDirty(def);
            return def;
        }

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }
    }
}
