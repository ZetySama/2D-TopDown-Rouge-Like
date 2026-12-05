using UnityEngine;

namespace EmberWick.Roguelite.Core
{
    /// <summary>Asks the HUD to slam a big centred banner ("TEMİZLENDİ", "ÖLDÜN"). Text is already localized.</summary>
    public struct ShowBannerEvent : IEvent
    {
        public string Text;
        public Color Color;
        /// <summary>Seconds visible after the slam; negative keeps it until hidden.</summary>
        public float Hold;
    }
}
