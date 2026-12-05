using System.Collections.Generic;

namespace EmberWick.Roguelite.Core
{
    public enum Language { Turkish = 0, English = 1 }

    /// <summary>
    /// Minimal key → text lookup. Turkish is primary, English secondary. Tables can be replaced at boot
    /// (e.g. from a JSON TextAsset); missing keys fall back to English, then to the key itself.
    /// </summary>
    public static class Loc
    {
        private static readonly Dictionary<string, string> Tr = new Dictionary<string, string>
        {
            { "banner.room_cleared", "TEMİZLENDİ" },
            { "banner.you_died", "ÖLDÜN" },
            { "banner.victory", "ZAFER" },
            { "reward.boon", "Güç" },
            { "reward.weapon", "Silah" },
            { "reward.gold", "Altın" },
            { "reward.heal", "Şifa" },
            { "reward.ember", "Kor Parçası" },
            { "reward.boss_heart", "Boss Kalbi" },
            { "hud.interact", "[E] Al" },
        };

        private static readonly Dictionary<string, string> En = new Dictionary<string, string>
        {
            { "banner.room_cleared", "CLEARED" },
            { "banner.you_died", "YOU DIED" },
            { "banner.victory", "VICTORY" },
            { "reward.boon", "Boon" },
            { "reward.weapon", "Weapon" },
            { "reward.gold", "Gold" },
            { "reward.heal", "Heal" },
            { "reward.ember", "Ember Shards" },
            { "reward.boss_heart", "Boss Heart" },
            { "hud.interact", "[E] Take" },
        };

        public static Language Current { get; set; } = Language.Turkish;

        public static string Get(string key)
        {
            if (string.IsNullOrEmpty(key)) return string.Empty;
            var table = Current == Language.Turkish ? Tr : En;
            if (table.TryGetValue(key, out var text)) return text;
            if (En.TryGetValue(key, out text)) return text;
            return key;
        }

        /// <summary>Adds or overrides entries for a language (loaded tables, tests).</summary>
        public static void Set(Language language, string key, string text)
        {
            (language == Language.Turkish ? Tr : En)[key] = text;
        }

        public static bool Has(Language language, string key) => (language == Language.Turkish ? Tr : En).ContainsKey(key);
    }
}
