namespace EmberWick.Roguelite.UI
{
    /// <summary>
    /// Typewriter math. Rich text tags (&lt;...&gt;) are not visible characters, matching TMP's
    /// <c>maxVisibleCharacters</c>, which counts only rendered glyphs.
    /// </summary>
    public static class TypewriterMath
    {
        /// <summary>Number of visible (non-tag) characters in <paramref name="text"/>.</summary>
        public static int CountVisible(string text)
        {
            if (string.IsNullOrEmpty(text)) return 0;
            int count = 0;
            bool inTag = false;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (inTag)
                {
                    if (c == '>') inTag = false;
                    continue;
                }
                if (c == '<' && HasClosingBracket(text, i)) { inTag = true; continue; }
                count++;
            }
            return count;
        }

        /// <summary>Visible characters revealed after <paramref name="elapsed"/> seconds, clamped to the total.</summary>
        public static int VisibleAt(float elapsed, float secondsPerChar, int totalVisible)
        {
            if (totalVisible <= 0) return 0;
            if (elapsed <= 0f) return 0;
            if (secondsPerChar <= 0f) return totalVisible;
            int n = (int)(elapsed / secondsPerChar) + 1; // first glyph appears immediately
            return n > totalVisible ? totalVisible : n;
        }

        /// <summary>True when a blip should play after revealing glyph number <paramref name="visible"/> (1-based).</summary>
        public static bool ShouldBlip(int previousVisible, int visible, int everyNChars)
        {
            if (everyNChars <= 0 || visible <= previousVisible) return false;
            for (int v = previousVisible + 1; v <= visible; v++)
                if (v % everyNChars == 0) return true;
            return false;
        }

        private static bool HasClosingBracket(string text, int from)
        {
            for (int i = from + 1; i < text.Length; i++)
                if (text[i] == '>') return true;
            return false;
        }
    }

    /// <summary>What the dialogue box does for the input of one frame.</summary>
    public enum DialogueInputAction { None, CompleteLine, Advance, Skip }

    /// <summary>Pure input decision for the dialogue box (testable without Input System).</summary>
    public static class DialogueInputLogic
    {
        /// <summary>
        /// Esc / gamepad East always skips the whole conversation. Any other press completes a running typewriter, or asks for
        /// the next line when the line is complete. Presses on the frame a line appeared are ignored (the opening key press).
        /// </summary>
        public static DialogueInputAction Resolve(bool anyPressed, bool skipPressed, bool typing, bool lineStartedThisFrame)
        {
            if (skipPressed) return DialogueInputAction.Skip;
            if (!anyPressed || lineStartedThisFrame) return DialogueInputAction.None;
            return typing ? DialogueInputAction.CompleteLine : DialogueInputAction.Advance;
        }
    }
}
