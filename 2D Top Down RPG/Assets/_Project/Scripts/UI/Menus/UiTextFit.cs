using TMPro;

namespace EmberWick.Roguelite.UI
{
    /// <summary>
    /// Central text-overflow policy for every uGUI label: auto-size down to a minimum, then ellipsis. Single-line labels never wrap;
    /// multi-line labels wrap and shrink before they clip. Used by MainMenuUiKit and all UI builders.
    /// </summary>
    public static class UiTextFit
    {
        /// <summary>Smallest font size (canvas units) a label may shrink to.</summary>
        public const float MinFontSize = 4f;

        /// <summary>Applies auto-size + ellipsis. <paramref name="text"/>'s current fontSize becomes the maximum.</summary>
        public static void Apply(TMP_Text text, bool singleLine)
        {
            if (text == null) return;
            float max = text.fontSize;
            text.enableAutoSizing = true;
            text.fontSizeMax = max;
            text.fontSizeMin = max < MinFontSize ? max : MinFontSize;
            text.overflowMode = TextOverflowModes.Ellipsis;
            text.textWrappingMode = singleLine ? TextWrappingModes.NoWrap : TextWrappingModes.Normal;
            text.margin = new UnityEngine.Vector4(1f, 0f, 1f, 0f);
        }
    }
}
