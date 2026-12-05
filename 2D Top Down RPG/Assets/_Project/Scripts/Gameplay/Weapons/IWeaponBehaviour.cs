using System;

namespace EmberWick.Roguelite.Gameplay
{
    public enum WeaponPhase { Idle, Windup, Active, Recovery }

    /// <summary>Payload of a phase change. ComboIndex is -1 for the special attack.</summary>
    public readonly struct WeaponPhaseEvent
    {
        public readonly WeaponPhase Phase;
        public readonly AttackDefinition Attack;
        public readonly int ComboIndex;
        public readonly bool IsSpecial;

        public WeaponPhaseEvent(WeaponPhase phase, AttackDefinition attack, int comboIndex, bool isSpecial)
        {
            Phase = phase; Attack = attack; ComboIndex = comboIndex; IsSpecial = isSpecial;
        }
    }

    /// <summary>Pure timing/state logic of a weapon. The WeaponController turns phase events into hitboxes, VFX and swings.</summary>
    public interface IWeaponBehaviour
    {
        WeaponPhase Phase { get; }
        bool IsBusy { get; }
        float PhaseStartTime { get; }
        float PhaseEndTime { get; }
        /// <summary>Attack-speed multiplier (&gt;1 shortens every phase).</summary>
        float AttackSpeed { get; set; }
        event Action<WeaponPhaseEvent> PhaseEntered;
        bool TryPrimary(float now);
        bool TrySecondary(float now);
        void Tick(float now);
        /// <summary>True when a dash may cancel the current attack (not during the active window, last 60% of recovery).</summary>
        bool CanCancelIntoDash(float now);
        void Cancel();
    }
}
