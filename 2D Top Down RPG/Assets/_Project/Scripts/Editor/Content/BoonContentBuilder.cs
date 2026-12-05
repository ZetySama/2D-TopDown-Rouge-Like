using System;
using System.Collections.Generic;
using EmberWick.Roguelite.Core;
using EmberWick.Roguelite.Gameplay;
using UnityEditor;
using UnityEngine;

namespace EmberWick.Roguelite.EditorTools
{
    /// <summary>16x16 glyph icons generated from 8x8 bitmaps (boon and ability icons).</summary>
    internal static class IconFactory
    {
        public const int Size = 16;
        private const int GlyphSize = 8;
        private const int GlyphOffset = 4;

        public static readonly Dictionary<string, string[]> Glyphs = new Dictionary<string, string[]>
        {
            { "sword", new[] { "......##", ".....###", "....###.", "...###..", "#.###...", ".###....", ".##.....", "#.#....." } },
            { "bolt", new[] { "....###.", "...###..", "..###...", ".######.", "...###..", "..###...", "..##....", ".#......" } },
            { "flame", new[] { "...##...", "..###...", "..####..", ".#####..", ".######.", "########", "########", ".######." } },
            { "drop", new[] { "...##...", "...##...", "..####..", "..####..", ".######.", ".######.", ".######.", "..####.." } },
            { "snow", new[] { "...##...", "#..##..#", ".#.##.#.", "..####..", "########", "..####..", ".#.##.#.", "#..##..#" } },
            { "heart", new[] { ".##..##.", "########", "########", "########", ".######.", "..####..", "...##...", "........" } },
            { "star", new[] { "...##...", "...##...", "########", ".######.", "..####..", ".##..##.", ".#....#.", "........" } },
            { "boot", new[] { "..###...", "..###...", "..###...", "..###...", ".####...", "#######.", "#######.", "........" } },
            { "coin", new[] { "..####..", ".######.", "###..###", "###..###", "###..###", "###..###", ".######.", "..####.." } },
            { "arrows", new[] { "#...#...", "##..##..", "###.###.", "########", "###.###.", "##..##..", "#...#...", "........" } },
            { "duo", new[] { "##....##", "###..###", ".######.", "..####..", "..####..", ".######.", "###..###", "##....##" } },
            { "eye", new[] { "........", "..####..", ".######.", "###..###", "###..###", ".######.", "..####..", "........" } },
            { "cry", new[] { "#..##..#", ".#.##.#.", "..####..", "########", "########", "..####..", ".#.##.#.", "#..##..#" } },
            { "hourglass", new[] { "########", ".######.", "..####..", "...##...", "...##...", "..####..", ".######.", "########" } },
            { "shield", new[] { "########", "########", "########", "########", ".######.", "..####..", "...##...", "........" } },
            { "spirit", new[] { "..####..", ".######.", ".#.##.#.", ".######.", ".######.", "..####..", ".#.##.#.", "#......#" } }
        };

        /// <summary>Writes the icon PNG when missing and returns the imported sprite.</summary>
        public static Sprite Ensure(string folder, string key, string glyphKey, Color32 color)
        {
            string path = folder + "/icon_" + key + ".png";
            var canvas = new PixelCanvas(Size, Size);
            Color32 bg = new Color32(24, 20, 30, 255);
            canvas.FillRect(1, 1, Size - 2, Size - 2, bg);
            for (int i = 1; i < Size - 1; i++)
            {
                canvas.Set(i, 0, color); canvas.Set(i, Size - 1, color);
                canvas.Set(0, i, color); canvas.Set(Size - 1, i, color);
            }
            string[] rows = Glyphs.ContainsKey(glyphKey) ? Glyphs[glyphKey] : Glyphs["star"];
            for (int r = 0; r < GlyphSize; r++)
                for (int c = 0; c < GlyphSize; c++)
                    if (rows[r][c] == '#') canvas.Set(GlyphOffset + c, GlyphOffset + (GlyphSize - 1 - r), color);
            ContentUtil.WriteIfChanged(path, ContentUtil.EncodePng(canvas.Pixels, Size, Size));
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }

    /// <summary>Builds all 24 boons + 6 duo boons (GDD 7.3/7.4), their icons and BoonConfig_Default. Idempotent.</summary>
    public static class BoonContentBuilder
    {
        private const string LogTag = "[BoonContent] ";
        private const string DataDir = "Assets/_Project/Data/Boons";
        private const string IconDir = "Assets/_Project/Art/UI/Icons/Boons";
        private const string ConfigPath = DataDir + "/BoonConfig_Default.asset";

        private static int s_source;

        private static readonly Color32 Gold = new Color32(255, 194, 51, 255);
        private static readonly Color32 Fire = new Color32(255, 122, 31, 255);
        private static readonly Color32 Poison = new Color32(139, 217, 54, 255);
        private static readonly Color32 Ice = new Color32(127, 216, 245, 255);
        private static readonly Color32 Lightning = new Color32(246, 240, 99, 255);
        private static readonly Color32 Red = new Color32(226, 60, 60, 255);
        private static readonly Color32 Violet = new Color32(180, 120, 255, 255);
        private static readonly Color32 Grey = new Color32(200, 200, 210, 255);

        [MenuItem("Tools/Setup/Build Boon Content")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogError(LogTag + "Exit Play Mode first."); return; }
            ContentUtil.ResetErrors();
            ContentUtil.EnsureFolder(DataDir);
            ContentUtil.EnsureFolder(IconDir);
            s_source = 0;
            var all = new List<BoonDefinition>();

            Stat(all, "B_DMG_01", "Keskin Kenar", BoonCategory.Damage, DamageElement.None, Rarity.Common, "sword", Red, "+%{0} hasar",
                new[] { 10f, 18f, 26f }, v => new[] { new BoonStatMod(StatType.Damage, ModifierKind.PercentAdd, v / 100f) });
            Eff(all, "B_DMG_02", "Kor Pazısı", BoonCategory.Damage, DamageElement.None, Rarity.Rare, "sword", Red, "+{0} sabit hasar",
                new[] { 8f, 14f, 20f }, v => new[] { new BoonEffect(BoonEffectKind.FlatDamage, 0f, v) });
            Eff(all, "B_DMG_03", "Yalnız Kurt", BoonCategory.Damage, DamageElement.None, Rarity.Epic, "eye", Red, "5 birimde düşman yoksa +%{0} hasar",
                new[] { 30f, 45f, 60f }, v => new[] { new BoonEffect(BoonEffectKind.LoneWolf, 0f, v / 100f, 0, 5f) });
            Stat(all, "B_AS_01", "Çevik Bilek", BoonCategory.AttackSpeed, DamageElement.None, Rarity.Common, "arrows", Gold, "+%{0} saldırı hızı",
                new[] { 8f, 14f, 20f }, v => new[] { new BoonStatMod(StatType.AttackSpeed, ModifierKind.PercentAdd, v / 100f) });
            Eff(all, "B_AS_02", "Öfke Dansı", BoonCategory.AttackSpeed, DamageElement.None, Rarity.Rare, "arrows", Gold, "2 sn içinde 3 vuruş: 5 sn +%{0} saldırı hızı",
                new[] { 10f, 18f, 26f }, v => new[] { new BoonEffect(BoonEffectKind.AttackSpeedStreak, 2f, v / 100f, 3, 5f) });
            Stat(all, "B_MS_01", "Hafif Adım", BoonCategory.Movement, DamageElement.None, Rarity.Common, "boot", Grey, "+%{0} hareket hızı",
                new[] { 6f, 11f, 16f }, v => new[] { new BoonStatMod(StatType.MoveSpeed, ModifierKind.PercentAdd, v / 100f) });
            Eff(all, "B_MS_02", "Rüzgâr Yoldaşı", BoonCategory.Movement, DamageElement.None, Rarity.Rare, "boot", Grey, "Dash sonrası 2 sn +%{0} hız",
                new[] { 15f, 25f, 35f }, v => new[] { new BoonEffect(BoonEffectKind.DashSpeedBuff, 0f, v / 100f, 0, 2f) });
            Stat(all, "B_HP_01", "Kalın Deri", BoonCategory.Health, DamageElement.None, Rarity.Common, "heart", Red, "+{0} maks can (ve şifa)",
                new[] { 10f, 20f, 30f }, v => new[] { new BoonStatMod(StatType.MaxHealth, ModifierKind.Flat, v) });
            Eff(all, "B_HP_02", "Kor Nefesi", BoonCategory.Health, DamageElement.None, Rarity.Rare, "heart", Red, "Oda temizlenince maks canın %{0} kadarı yenilenir",
                new[] { 5f, 8f, 12f }, v => new[] { new BoonEffect(BoonEffectKind.RoomClearHeal, 0f, v / 100f) });
            Eff(all, "B_HP_03", "Son Kıvılcım", BoonCategory.Health, DamageElement.None, Rarity.Epic, "heart", Violet, "Ölümcül vuruşta 1 canla kal, 2 sn dokunulmaz (run başına 1)",
                new[] { 0f }, v => new[] { new BoonEffect(BoonEffectKind.SurviveLethal, 0f, 0f, 0, 2f, false) }, false);
            Stat(all, "B_CR_01", "Keskin Göz", BoonCategory.Crit, DamageElement.None, Rarity.Common, "eye", Gold, "+%{0} kritik şansı",
                new[] { 8f, 14f, 20f }, v => new[] { new BoonStatMod(StatType.CritChance, ModifierKind.Flat, v / 100f) });
            Stat(all, "B_CR_02", "Kan Kokusu", BoonCategory.Crit, DamageElement.None, Rarity.Rare, "star", Gold, "Kritik çarpanı +{0}",
                new[] { 0.25f, 0.45f, 0.7f }, v => new[] { new BoonStatMod(StatType.CritMultiplier, ModifierKind.Flat, v) });
            Eff(all, "B_CR_03", "Kader Zarı", BoonCategory.Crit, DamageElement.None, Rarity.Epic, "star", Violet, "Her {0}. vuruş garantili kritik",
                new[] { 5f, 4f, 3f }, v => new[] { new BoonEffect(BoonEffectKind.GuaranteedCritEvery, 0f, 0f, (int)v, 0f, false) }, false);
            DashCharges(all);
            Eff(all, "B_DA_02", "Kor İzi", BoonCategory.Dash, DamageElement.Fire, Rarity.Common, "flame", Fire, "Dash yolu yanar: saniyede {0} hasar, 2 sn",
                new[] { 5f, 8f, 12f }, v => new[] { new BoonEffect(BoonEffectKind.DashTrailFire, 0f, v, 0, 2f) });
            Eff(all, "B_DA_03", "Hayalet Adım", BoonCategory.Dash, DamageElement.None, Rarity.Epic, "boot", Violet, "Dash dokunulmazlığı +{0} sn",
                new[] { 0.05f, 0.10f, 0.15f }, v => new[] { new BoonEffect(BoonEffectKind.DashInvulnerability, 0f, v) });
            Eff(all, "B_EL_FIR", "Kor Vuruşu", BoonCategory.Element, DamageElement.Fire, Rarity.Common, "flame", Fire, "Vuruşlar %{0} ihtimalle Ateş uygular",
                new[] { 25f, 35f, 50f }, v => new[] { new BoonEffect(BoonEffectKind.OnHitFire, v / 100f) });
            Eff(all, "B_EL_POI", "Çürük Diş", BoonCategory.Element, DamageElement.Poison, Rarity.Common, "drop", Poison, "Vuruş başına {0} Zehir stack",
                new[] { 1f, 1f, 2f }, v => new[] { new BoonEffect(BoonEffectKind.OnHitPoison, 1f, 0f, (int)v, 0f, false) }, false);
            Eff(all, "B_EL_ICE", "Kırağı Dokunuşu", BoonCategory.Element, DamageElement.Ice, Rarity.Common, "snow", Ice, "Vuruş %{0} ihtimalle 1 Buz stack",
                new[] { 30f, 45f, 60f }, v => new[] { new BoonEffect(BoonEffectKind.OnHitIce, v / 100f) });
            Eff(all, "B_EL_LIG", "Kıvılcım Zinciri", BoonCategory.Element, DamageElement.Lightning, Rarity.Common, "bolt", Lightning, "Vuruş %{0} ihtimalle Şimşek zincirler",
                new[] { 20f, 30f, 40f }, v => new[] { new BoonEffect(BoonEffectKind.OnHitLightning, v / 100f) });
            Stat(all, "B_UT_01", "Altın Diş", BoonCategory.Utility, DamageElement.None, Rarity.Common, "coin", Gold, "Düşmanlar %{0} fazla altın bırakır",
                new[] { 10f, 18f, 26f }, v => new[] { new BoonStatMod(StatType.GoldGain, ModifierKind.PercentAdd, v / 100f) });
            Eff(all, "B_UT_02", "Fırsatçı", BoonCategory.Utility, DamageElement.None, Rarity.Rare, "coin", Gold, "Elitlere ve boss'a +%{0} hasar",
                new[] { 8f, 14f, 20f }, v => new[] { new BoonEffect(BoonEffectKind.BonusVsElite, 0f, v / 100f) });
            Stat(all, "B_UT_03", "Soğuk Kan", BoonCategory.Utility, DamageElement.Ice, Rarity.Epic, "snow", Violet, "Dash ve yetenek bekleme süreleri -%{0}",
                new[] { 10f, 18f, 25f }, v => new[]
                {
                    new BoonStatMod(StatType.AbilityCooldown, ModifierKind.PercentAdd, -v / 100f, false),
                    new BoonStatMod(StatType.DashCooldown, ModifierKind.PercentAdd, -v / 100f, false)
                });
            Eff(all, "B_UT_04", "Kor Yağmuru", BoonCategory.Utility, DamageElement.Fire, Rarity.Legendary, "flame", Gold, "Her {0} saniyede 3 ateş meteoru (30 hasar)",
                new[] { 8f, 6f, 4f }, v => new[] { new BoonEffect(BoonEffectKind.MeteorRain, 0f, 30f, 3, v, false) }, false);

            Duo(all, "D_FIR_LIG", "Plazma", BoonEffectKind.DuoPlasma, "B_EL_FIR", "B_EL_LIG", DamageElement.Fire, "Zincir +1 hedef, zincirlenenler yanar");
            Duo(all, "D_FIR_ICE", "Buharlaşma", BoonEffectKind.DuoVaporize, "B_EL_FIR", "B_EL_ICE", DamageElement.Fire, "Buzlu hedefe Ateş: buhar patlaması (r 1.8, 40 hasar), Don kırılır");
            Duo(all, "D_FIR_POI", "Veba Alevi", BoonEffectKind.DuoPlagueFlame, "B_EL_FIR", "B_EL_POI", DamageElement.Fire, "Yanan düşmanda Zehir 2 kat hasar verir; ölünce stack'ler komşulara geçer");
            Duo(all, "D_ICE_POI", "Kırağı Çürüğü", BoonEffectKind.DuoFrostRot, "B_EL_ICE", "B_EL_POI", DamageElement.Ice, "Donma +0.6 sn; Don kırılınca 5 Zehir stack dağıtılır");
            Duo(all, "D_LIG_POI", "Statik Çürüme", BoonEffectKind.DuoStaticDecay, "B_EL_LIG", "B_EL_POI", DamageElement.Lightning, "Zincir her hedefe 2 Zehir stack bırakır");
            Duo(all, "D_ICE_LIG", "Kış Fırtınası", BoonEffectKind.DuoWinterStorm, "B_EL_ICE", "B_EL_LIG", DamageElement.Ice, "Zincir hedefleri yavaşlatır; donmuş hedefe zincir x2 hasar");

            var config = LoadOrCreate<BoonConfig>(ConfigPath);
            ContentUtil.Set(config, "_catalog", all);
            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            if (ContentUtil.Errors == 0) Debug.Log(LogTag + "Built " + all.Count + " boon definitions + BoonConfig_Default.");
            else Debug.LogWarning(LogTag + "Finished with " + ContentUtil.Errors + " problem(s).");
        }

        // ------------------------------------------------------------------ definitions

        private static void Stat(List<BoonDefinition> all, string id, string title, BoonCategory cat, DamageElement el, Rarity min,
            string glyph, Color32 color, string desc, float[] values, Func<float, BoonStatMod[]> mods)
        {
            var levels = new BoonLevel[values.Length];
            for (int i = 0; i < values.Length; i++) levels[i] = new BoonLevel(desc, values[i], mods(values[i]), null);
            Make(all, id, title, cat, el, min, glyph, color, false, null, levels);
        }

        private static void Eff(List<BoonDefinition> all, string id, string title, BoonCategory cat, DamageElement el, Rarity min,
            string glyph, Color32 color, string desc, float[] values, Func<float, BoonEffect[]> effects, bool scaleDisplay = true)
        {
            var levels = new BoonLevel[values.Length];
            for (int i = 0; i < values.Length; i++) levels[i] = new BoonLevel(desc, values[i], null, effects(values[i]), scaleDisplay);
            Make(all, id, title, cat, el, min, glyph, color, false, null, levels);
        }

        private static void DashCharges(List<BoonDefinition> all)
        {
            var levels = new[]
            {
                new BoonLevel("+1 dash şarjı", 1f, new[] { new BoonStatMod(StatType.DashCharges, ModifierKind.Flat, 1f, false) }, null, false),
                new BoonLevel("+1 dash şarjı, şarj bekleme -%{0}", 15f, new[]
                {
                    new BoonStatMod(StatType.DashCharges, ModifierKind.Flat, 1f, false),
                    new BoonStatMod(StatType.DashCooldown, ModifierKind.PercentAdd, -0.15f, false)
                }, null, false),
                new BoonLevel("+1 dash şarjı, şarj bekleme -%{0}", 25f, new[]
                {
                    new BoonStatMod(StatType.DashCharges, ModifierKind.Flat, 1f, false),
                    new BoonStatMod(StatType.DashCooldown, ModifierKind.PercentAdd, -0.25f, false)
                }, null, false)
            };
            Make(all, "B_DA_01", "İkinci Soluk", BoonCategory.Dash, DamageElement.None, Rarity.Rare, "boot", Grey, false, null, levels);
        }

        private static void Duo(List<BoonDefinition> all, string id, string title, BoonEffectKind kind, string a, string b, DamageElement el, string desc)
        {
            var levels = new[] { new BoonLevel(desc, 0f, null, new[] { new BoonEffect(kind, 0f, 0f, 0, 0f, false) }, false) };
            Make(all, id, title, BoonCategory.Duo, el, Rarity.Epic, "duo", Violet, true, new[] { a, b }, levels);
        }

        private static void Make(List<BoonDefinition> all, string id, string title, BoonCategory cat, DamageElement el, Rarity min,
            string glyph, Color32 color, bool duo, string[] prereq, BoonLevel[] levels)
        {
            Sprite icon = IconFactory.Ensure(IconDir, id.ToLowerInvariant(), glyph, color);
            string path = DataDir + "/Boon_" + id + ".asset";
            var def = LoadOrCreate<BoonDefinition>(path);
            def.Configure(id, ++s_source, cat, el, min, 1f, duo, prereq, "boon." + id + ".title", "boon." + id + ".desc", title, levels, icon);
            EditorUtility.SetDirty(def);
            all.Add(def);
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
