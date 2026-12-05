using System;
using TMPro;
using UnityEngine;

namespace EmberWick.Roguelite.UI
{
    /// <summary>Shared look of the menu screens: pixel font and 9-slice / flat sprites. Assigned by MainMenuBuilder.</summary>
    [Serializable]
    public sealed class MainMenuTheme
    {
        [SerializeField] private TMP_FontAsset _font;
        [SerializeField] private Sprite _panel;
        [SerializeField] private Sprite _pixel;

        public TMP_FontAsset Font => _font;
        /// <summary>9-slice dark panel (ui_panel_dark). May be null; flat colours are used then.</summary>
        public Sprite Panel => _panel;
        /// <summary>1x1 white sprite for flat rectangles. May be null (an Image without sprite is also a flat rect).</summary>
        public Sprite Pixel => _pixel;

        public MainMenuTheme() { }

        public MainMenuTheme(TMP_FontAsset font, Sprite panel, Sprite pixel)
        {
            _font = font;
            _panel = panel;
            _pixel = pixel;
        }
    }
}
