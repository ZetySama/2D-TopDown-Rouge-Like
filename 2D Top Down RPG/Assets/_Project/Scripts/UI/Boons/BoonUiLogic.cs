using EmberWick.Roguelite.Core;
using UnityEngine;

namespace EmberWick.Roguelite.UI
{
    /// <summary>Horizontal card placement: n cards centered around x = 0.</summary>
    public static class BoonCardLayout
    {
        /// <summary>X position (canvas units) of card <paramref name="index"/> out of <paramref name="count"/>.</summary>
        public static float GetX(int count, int index, float cardWidth, float spacing)
        {
            if (count <= 0) return 0f;
            return (index - (count - 1) * 0.5f) * (cardWidth + spacing);
        }

        /// <summary>Total width occupied by n cards.</summary>
        public static float GetTotalWidth(int count, float cardWidth, float spacing)
        {
            return count <= 0 ? 0f : count * cardWidth + (count - 1) * spacing;
        }
    }

    /// <summary>Stagger timing of the card intro.</summary>
    public static class BoonStagger
    {
        public static float GetDelay(int index, float interval) => index < 0 ? 0f : index * interval;

        /// <summary>Time until the last card finished arriving.</summary>
        public static float GetTotalDuration(int count, float interval, float cardDuration)
        {
            return count <= 0 ? 0f : GetDelay(count - 1, interval) + cardDuration;
        }
    }

    /// <summary>Rarity and element colors (GDD 14.1) plus rarity-dependent reveal strengths.</summary>
    public static class BoonRarityPalette
    {
        public static readonly Color32 Common = new Color32(0xD8, 0xD2, 0xC4, 0xFF);
        public static readonly Color32 Rare = new Color32(0x3F, 0xA7, 0xFF, 0xFF);
        public static readonly Color32 Epic = new Color32(0xB4, 0x52, 0xF0, 0xFF);
        public static readonly Color32 Legendary = new Color32(0xFF, 0xB0, 0x20, 0xFF);

        public static readonly Color32 Fire = new Color32(0xFF, 0x7A, 0x1F, 0xFF);
        public static readonly Color32 Poison = new Color32(0x8B, 0xD9, 0x36, 0xFF);
        public static readonly Color32 Ice = new Color32(0x7F, 0xD8, 0xF5, 0xFF);
        public static readonly Color32 Lightning = new Color32(0xF6, 0xF0, 0x63, 0xFF);

        public static Color32 GetRarityColor(Rarity rarity)
        {
            switch (rarity)
            {
                case Rarity.Rare: return Rare;
                case Rarity.Epic: return Epic;
                case Rarity.Legendary: return Legendary;
                default: return Common;
            }
        }

        /// <summary>Element stripe color; None falls back to the rarity color.</summary>
        public static Color32 GetElementColor(DamageElement element, Rarity rarity)
        {
            switch (element)
            {
                case DamageElement.Fire: return Fire;
                case DamageElement.Poison: return Poison;
                case DamageElement.Ice: return Ice;
                case DamageElement.Lightning: return Lightning;
                default: return GetRarityColor(rarity);
            }
        }

        /// <summary>Peak alpha of the card glow after the reveal. Common stays quiet.</summary>
        public static float GetRevealGlowAlpha(Rarity rarity)
        {
            switch (rarity)
            {
                case Rarity.Rare: return 0.25f;
                case Rarity.Epic: return 0.45f;
                case Rarity.Legendary: return 0.7f;
                default: return 0f;
            }
        }

        /// <summary>Full-screen flash alpha when the card is revealed. Only Epic and Legendary flash.</summary>
        public static float GetRevealFlashAlpha(Rarity rarity)
        {
            switch (rarity)
            {
                case Rarity.Epic: return 0.12f;
                case Rarity.Legendary: return 0.5f;
                default: return 0f;
            }
        }

        public static bool LoopsGlow(Rarity rarity) => rarity == Rarity.Legendary;

        /// <summary>Strongest rarity in the offer; drives the reveal flash.</summary>
        public static Rarity Highest(BoonCardData[] cards, int count)
        {
            Rarity best = Rarity.Common;
            if (cards == null) return best;
            int n = Mathf.Min(count, cards.Length);
            for (int i = 0; i < n; i++) if (cards[i].Rarity > best) best = cards[i].Rarity;
            return best;
        }
    }

    /// <summary>Level pip helpers (I / II / III).</summary>
    public static class BoonLevelPips
    {
        public const int MaxLevel = 3;

        public static string Roman(int pipIndex)
        {
            switch (pipIndex)
            {
                case 0: return "I";
                case 1: return "II";
                default: return "III";
            }
        }

        public static bool IsLit(int pipIndex, int level) => pipIndex < Mathf.Clamp(level, 1, MaxLevel);
    }

    /// <summary>Registers the boon UI strings with <see cref="Loc"/> without overriding existing entries.</summary>
    public static class BoonUiText
    {
        public const string KeyTitle = "boon.screen.title";
        public const string KeyReroll = "boon.reroll";
        public const string KeyUpgrade = "boon.badge.upgrade";
        public const string KeyDuo = "boon.badge.duo";
        public const string KeyRarityCommon = "boon.rarity.common";
        public const string KeyRarityRare = "boon.rarity.rare";
        public const string KeyRarityEpic = "boon.rarity.epic";
        public const string KeyRarityLegendary = "boon.rarity.legendary";

        private static bool _registered;

        public static void Ensure()
        {
            if (_registered) return;
            _registered = true;
            Add(KeyTitle, "Bir Güç Seç", "Choose a Boon");
            Add(KeyReroll, "Yenile", "Reroll");
            Add(KeyUpgrade, "YÜKSELTME", "UPGRADE");
            Add(KeyDuo, "DUO", "DUO");
            Add(KeyRarityCommon, "SIRADAN", "COMMON");
            Add(KeyRarityRare, "NADİR", "RARE");
            Add(KeyRarityEpic, "EPİK", "EPIC");
            Add(KeyRarityLegendary, "EFSANEVİ", "LEGENDARY");
        }

        public static string RarityKey(Rarity rarity)
        {
            switch (rarity)
            {
                case Rarity.Rare: return KeyRarityRare;
                case Rarity.Epic: return KeyRarityEpic;
                case Rarity.Legendary: return KeyRarityLegendary;
                default: return KeyRarityCommon;
            }
        }

        private static void Add(string key, string tr, string en)
        {
            if (!Loc.Has(Language.Turkish, key)) Loc.Set(Language.Turkish, key, tr);
            if (!Loc.Has(Language.English, key)) Loc.Set(Language.English, key, en);
        }
    }

    /// <summary>Null-safe SFX helper (UI never holds the audio service).</summary>
    public static class BoonUiAudio
    {
        public static void Play(SfxId id)
        {
            if (Services.TryGet<IAudioService>(out var audio)) audio.PlaySfx(id);
        }
    }
}
