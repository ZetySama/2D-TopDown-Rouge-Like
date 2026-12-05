using UnityEngine;

namespace EmberWick.Roguelite.Core
{
    public enum Rarity { Common = 0, Rare = 1, Epic = 2, Legendary = 3 }

    /// <summary>Display data for one boon card. Built by gameplay, rendered by UI (UI never sees BoonDefinition).</summary>
    public struct BoonCardData
    {
        public string Id;
        /// <summary>Already localized.</summary>
        public string Title;
        /// <summary>Already localized, may contain TMP rich text for numbers.</summary>
        public string Description;
        public Rarity Rarity;
        public DamageElement Element;
        public Sprite Icon;
        /// <summary>Level the boon will have after picking (1..3).</summary>
        public int Level;
        public bool IsUpgrade;
        public bool IsDuo;
    }

    /// <summary>Gameplay → UI: show these cards (time slows, cards stagger in).</summary>
    public struct BoonOfferEvent : IEvent
    {
        public BoonCardData[] Cards;
        public int RerollsLeft;
    }

    /// <summary>UI → gameplay: player picked card at Index.</summary>
    public struct BoonChosenEvent : IEvent { public int Index; }

    /// <summary>UI → gameplay: player asked for a reroll.</summary>
    public struct BoonRerollRequestedEvent : IEvent { }

    /// <summary>Gameplay → everyone: a boon was added or upgraded (HUD icons, aura burst, SFX).</summary>
    public struct BoonAcquiredEvent : IEvent { public BoonCardData Card; }

    /// <summary>Gameplay → UI: show or hide a small interaction prompt over a world object.</summary>
    public struct InteractPromptEvent : IEvent
    {
        public bool Visible;
        public string Text;
        public Vector3 WorldPosition;
    }
}
