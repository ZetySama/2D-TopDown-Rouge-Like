using EmberWick.Roguelite.Core;
using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>Cooldown progress for the HUD radial. Remaining/Total in seconds; Ready when Remaining is 0.</summary>
    public struct AbilityCooldownChangedEvent : IEvent
    {
        public float Remaining;
        public float Total;
        public bool Ready;
    }

    /// <summary>A different ability was equipped (HUD icon).</summary>
    public struct AbilityEquippedEvent : IEvent
    {
        public string Id;
        public Sprite Icon;
        public bool HasAbility;
    }

    /// <summary>An ability was used.</summary>
    public struct AbilityActivatedEvent : IEvent
    {
        public AbilityKind Kind;
        public Vector3 Position;
    }

    /// <summary>Stealth state. AI must treat the player as not visible while <see cref="PlayerStealth.Active"/>.</summary>
    public static class PlayerStealth
    {
        public static bool Active { get; private set; }
        public static void Set(bool active) => Active = active;
    }
}
