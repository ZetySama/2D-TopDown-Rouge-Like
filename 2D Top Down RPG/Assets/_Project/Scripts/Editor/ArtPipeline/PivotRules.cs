using UnityEngine;

namespace EmberWick.Roguelite.EditorTools
{
    /// <summary>Pivot kinds chosen by asset path.</summary>
    public enum PivotKind { Center, BottomCenter, WeaponGrip }

    /// <summary>Pure path-to-pivot rules for pixel art imports.</summary>
    public static class PivotRules
    {
        public static readonly Vector2 WeaponGripPivot = new Vector2(0.15f, 0.5f);

        /// <summary>Selects the pivot kind from an asset path (case-insensitive, either slash style).</summary>
        public static PivotKind Select(string assetPath)
        {
            if (string.IsNullOrEmpty(assetPath)) return PivotKind.Center;
            string p = assetPath.Replace('\\', '/').ToLowerInvariant();
            if (p.Contains("/characters/") || p.Contains("/enemies/") || p.Contains("/bosses/")) return PivotKind.BottomCenter;
            if (p.Contains("/weapons/")) return PivotKind.WeaponGrip;
            return PivotKind.Center;
        }

        /// <summary>Normalized pivot for a kind.</summary>
        public static Vector2 PivotFor(PivotKind kind)
        {
            switch (kind)
            {
                case PivotKind.BottomCenter: return new Vector2(0.5f, 0f);
                case PivotKind.WeaponGrip: return WeaponGripPivot;
                default: return new Vector2(0.5f, 0.5f);
            }
        }

        /// <summary>True for paths handled by the pixel art postprocessor (_Project/Art or ThirdParty/MysticWoods).</summary>
        public static bool IsPixelArtPath(string assetPath)
        {
            return IsProjectArt(assetPath) || IsThirdPartyArt(assetPath);
        }

        /// <summary>Sprite sheets (sliced into many sprites) carry "_sheet" in their file name.</summary>
        public static bool IsSheet(string assetPath)
        {
            return assetPath != null && System.IO.Path.GetFileNameWithoutExtension(assetPath).ToLowerInvariant().Contains("_sheet");
        }

        public static bool IsProjectArt(string assetPath)
        {
            return assetPath != null && assetPath.StartsWith("Assets/_Project/Art/", System.StringComparison.OrdinalIgnoreCase);
        }

        public static bool IsThirdPartyArt(string assetPath)
        {
            return assetPath != null && assetPath.StartsWith("Assets/ThirdParty/MysticWoods/", System.StringComparison.OrdinalIgnoreCase);
        }
    }
}
