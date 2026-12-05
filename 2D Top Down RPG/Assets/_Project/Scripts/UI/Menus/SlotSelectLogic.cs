using System;
using System.Globalization;

namespace EmberWick.Roguelite.UI
{
    /// <summary>Pure formatting / validation helpers for the save slot screen (unit tested).</summary>
    public static class SlotSelectLogic
    {
        public const int NameMaxLength = 16;
        /// <summary>Word the player must type to confirm deleting a slot.</summary>
        public const string DeleteWord = "SİL";
        public const string Placeholder = "-";

        /// <summary>Total play time as "H:MM" (hours are not capped: 123:07).</summary>
        public static string FormatPlayTime(double seconds)
        {
            if (double.IsNaN(seconds) || double.IsInfinity(seconds) || seconds < 0d) seconds = 0d;
            long totalMinutes = (long)(seconds / 60d);
            long hours = totalMinutes / 60L;
            long minutes = totalMinutes % 60L;
            return hours.ToString(CultureInfo.InvariantCulture) + ":" + minutes.ToString("00", CultureInfo.InvariantCulture);
        }

        /// <summary>ISO-8601 timestamp to local "dd.MM.yyyy HH:mm"; "-" when empty or unparsable.</summary>
        public static string FormatLastPlayed(string iso)
        {
            if (string.IsNullOrWhiteSpace(iso)) return Placeholder;
            if (!DateTime.TryParse(iso, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTime dt)) return Placeholder;
            if (dt.Kind == DateTimeKind.Utc) dt = dt.ToLocalTime();
            return dt.ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture);
        }

        /// <summary>Completion (0..100) as "%42"; out-of-range values are clamped.</summary>
        public static string FormatCompletion(float percent)
        {
            if (float.IsNaN(percent)) percent = 0f;
            int value = (int)Math.Round(Math.Min(100f, Math.Max(0f, percent)), MidpointRounding.AwayFromZero);
            return "%" + value.ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>Furthest biome reached as a 1-based number; 0 or less means none ("-").</summary>
        public static string FormatFurthestBiome(int biome, string format)
        {
            if (biome <= 0) return Placeholder;
            return string.Format(CultureInfo.InvariantCulture, format, biome);
        }

        /// <summary>"SLOT 03" style label from a zero-based slot index.</summary>
        public static string FormatSlotNumber(int index) => (index + 1).ToString("00", CultureInfo.InvariantCulture);

        /// <summary>Default profile name for gamepad quick-create ("Gezgin 01" / "Wanderer 01").</summary>
        public static string DefaultProfileName(int slotIndex, string format)
        {
            string number = FormatSlotNumber(slotIndex);
            string raw = string.IsNullOrEmpty(format) ? "Slot " + number : string.Format(CultureInfo.InvariantCulture, format, number);
            return raw.Length > NameMaxLength ? raw.Substring(0, NameMaxLength) : raw;
        }

        /// <summary>True when the typed text confirms deletion: trimmed, case-insensitive, dotted/dotless I tolerant ("SİL", "sil", "SIL").</summary>
        public static bool IsDeleteConfirmed(string input)
        {
            if (string.IsNullOrEmpty(input)) return false;
            return NormalizeConfirm(input) == NormalizeConfirm(DeleteWord);
        }

        private static string NormalizeConfirm(string s)
        {
            return s.Trim().ToUpperInvariant().Replace('İ', 'I').Replace('\u0307', ' ').Replace(" ", string.Empty);
        }

        /// <summary>Validates a profile name: trimmed, 1..<see cref="NameMaxLength"/> chars, no control characters.</summary>
        public static bool TryNormalizeName(string raw, out string name)
        {
            name = string.Empty;
            if (raw == null) return false;
            string trimmed = raw.Trim();
            if (trimmed.Length == 0 || trimmed.Length > NameMaxLength) return false;
            for (int i = 0; i < trimmed.Length; i++)
                if (char.IsControl(trimmed[i])) return false;
            name = trimmed;
            return true;
        }
    }
}
