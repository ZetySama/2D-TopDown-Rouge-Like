using EmberWick.Roguelite.Core;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>A slot write begins (UI shows the spinning autosave icon).</summary>
    public struct SaveStartedEvent : IEvent { public int Slot; }

    /// <summary>A slot write finished (UI hides the icon after its minimum display time).</summary>
    public struct SaveFinishedEvent : IEvent { public int Slot; public bool Success; }

    /// <summary>A slot was loaded from its .bak because the main file was corrupt (UI tells the player).</summary>
    public struct SaveRecoveredEvent : IEvent { public int Slot; }

    /// <summary>An altar upgrade was bought.</summary>
    public struct AltarUpgradedEvent : IEvent { public string Id; public int Level; }
}
