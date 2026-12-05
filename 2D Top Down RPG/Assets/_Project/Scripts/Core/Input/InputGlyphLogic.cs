using System;

namespace EmberWick.Roguelite.Core
{
    /// <summary>Detected controller button-label family used for on-screen prompts.</summary>
    public enum GamepadGlyphStyle
    {
        Xbox = 0,
        PlayStation = 1,
        Nintendo = 2,
        Generic = 3
    }

    /// <summary>
    /// Plain C# helpers for controller family detection, concise button labels and replacing hardcoded keyboard
    /// brackets (e.g. "[E]", "[Esc]") with the active device's binding label.
    /// </summary>
    public static class InputGlyphLogic
    {
        /// <summary>Classifies a gamepad from its device name / displayName / layout string.</summary>
        public static GamepadGlyphStyle DetectStyle(string deviceName, string displayName = null, string layout = null)
        {
            if (ContainsAny(deviceName, displayName, layout, "dualsense", "dualshock", "playstation", "ps4", "ps5", "sony"))
                return GamepadGlyphStyle.PlayStation;
            if (ContainsAny(deviceName, displayName, layout, "switch", "nintendo", "joy-con", "joycon", "pro controller"))
                return GamepadGlyphStyle.Nintendo;
            if (ContainsAny(deviceName, displayName, layout, "xbox", "xinput", "microsoft"))
                return GamepadGlyphStyle.Xbox;
            return GamepadGlyphStyle.Xbox; // Standard PC gamepads default to Xbox ABXY glyphs.
        }

        /// <summary>
        /// Formats a Unity Input System binding path (e.g. "&lt;Gamepad&gt;/buttonNorth" or "&lt;Keyboard&gt;/e") into a
        /// compact HUD label matching <paramref name="style"/>. Returns null if the path is empty.
        /// </summary>
        public static string FormatControlPath(string path, GamepadGlyphStyle style, Language language = Language.Turkish)
        {
            if (string.IsNullOrEmpty(path)) return null;
            int slash = path.LastIndexOf('/');
            string control = slash >= 0 ? path.Substring(slash + 1) : path;
            bool isGamepad = path.IndexOf("Gamepad", StringComparison.OrdinalIgnoreCase) >= 0;
            bool isMouse = path.IndexOf("Mouse", StringComparison.OrdinalIgnoreCase) >= 0;

            if (isGamepad) return FormatGamepadControl(control, style, language);
            if (isMouse) return FormatMouseControl(control);
            return FormatKeyboardControl(control);
        }

        /// <summary>
        /// Replaces leading "[E]" (or any leading "[...]" key tag) in an interact prompt with "[<paramref name="glyph"/>]".
        /// If no bracket tag is present, prepends "[<paramref name="glyph"/>] ".
        /// </summary>
        public static string FormatInteractPrompt(string rawPrompt, string glyph)
        {
            if (string.IsNullOrEmpty(rawPrompt)) return string.Empty;
            if (string.IsNullOrEmpty(glyph)) return rawPrompt;
            string trimmed = rawPrompt.TrimStart();
            if (trimmed.Length > 2 && trimmed[0] == '[')
            {
                int close = trimmed.IndexOf(']');
                if (close > 1 && close <= 16)
                {
                    string rest = trimmed.Substring(close + 1);
                    return "[" + glyph + "]" + rest;
                }
            }
            return "[" + glyph + "] " + trimmed;
        }

        /// <summary>Formats a localized skip label ("Atla [Esc]") with the active cancel/skip glyph.</summary>
        public static string FormatSkipHint(string rawHint, string glyph)
        {
            if (string.IsNullOrEmpty(rawHint) || string.IsNullOrEmpty(glyph)) return rawHint ?? string.Empty;
            int open = rawHint.LastIndexOf('[');
            int close = open >= 0 ? rawHint.IndexOf(']', open + 1) : -1;
            if (open >= 0 && close > open)
                return rawHint.Substring(0, open) + "[" + glyph + "]" + rawHint.Substring(close + 1);
            return rawHint + " [" + glyph + "]";
        }

        private static string FormatGamepadControl(string control, GamepadGlyphStyle style, Language language)
        {
            bool tr = language == Language.Turkish;
            switch (control)
            {
                case "buttonSouth":
                    return style == GamepadGlyphStyle.PlayStation ? "X" : style == GamepadGlyphStyle.Nintendo ? "B" : "A";
                case "buttonEast":
                    return style == GamepadGlyphStyle.PlayStation ? "O" : style == GamepadGlyphStyle.Nintendo ? "A" : "B";
                case "buttonWest":
                    return style == GamepadGlyphStyle.PlayStation ? (tr ? "Kare" : "Sq") : style == GamepadGlyphStyle.Nintendo ? "Y" : "X";
                case "buttonNorth":
                    return style == GamepadGlyphStyle.PlayStation ? (tr ? "Üçgen" : "Tri") : style == GamepadGlyphStyle.Nintendo ? "X" : "Y";
                case "leftShoulder":
                    return style == GamepadGlyphStyle.PlayStation ? "L1" : style == GamepadGlyphStyle.Nintendo ? "L" : "LB";
                case "rightShoulder":
                    return style == GamepadGlyphStyle.PlayStation ? "R1" : style == GamepadGlyphStyle.Nintendo ? "R" : "RB";
                case "leftTrigger":
                    return style == GamepadGlyphStyle.PlayStation ? "L2" : style == GamepadGlyphStyle.Nintendo ? "ZL" : "LT";
                case "rightTrigger":
                    return style == GamepadGlyphStyle.PlayStation ? "R2" : style == GamepadGlyphStyle.Nintendo ? "ZR" : "RT";
                case "start":
                    return style == GamepadGlyphStyle.PlayStation ? "Options" : style == GamepadGlyphStyle.Nintendo ? "+" : "Menu";
                case "select":
                    return style == GamepadGlyphStyle.PlayStation ? "Share" : style == GamepadGlyphStyle.Nintendo ? "-" : "View";
                case "leftStick": return "L-Stick";
                case "rightStick": return "R-Stick";
                case "leftStickPress": return style == GamepadGlyphStyle.PlayStation ? "L3" : "LS";
                case "rightStickPress": return style == GamepadGlyphStyle.PlayStation ? "R3" : "RS";
                case "dpad": return "D-Pad";
                case "dpad/up": return "D-Up";
                case "dpad/down": return "D-Down";
                case "dpad/left": return "D-Left";
                case "dpad/right": return "D-Right";
                default: return control;
            }
        }

        private static string FormatMouseControl(string control)
        {
            switch (control)
            {
                case "leftButton": return "LMB";
                case "rightButton": return "RMB";
                case "middleButton": return "MMB";
                default: return control;
            }
        }

        private static string FormatKeyboardControl(string control)
        {
            switch (control)
            {
                case "escape": return "Esc";
                case "space": return "Space";
                case "enter": return "Enter";
                case "leftShift": return "LShift";
                case "rightShift": return "RShift";
                case "leftCtrl": return "LCtrl";
                case "rightCtrl": return "RCtrl";
                case "tab": return "Tab";
                default:
                    return control.Length == 1 ? control.ToUpperInvariant() : control;
            }
        }

        private static bool ContainsAny(string a, string b, string c, params string[] needles)
        {
            for (int i = 0; i < needles.Length; i++)
            {
                string n = needles[i];
                if (Contains(a, n) || Contains(b, n) || Contains(c, n)) return true;
            }
            return false;
        }

        private static bool Contains(string haystack, string needle)
            => !string.IsNullOrEmpty(haystack) && haystack.IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0;
    }
}
