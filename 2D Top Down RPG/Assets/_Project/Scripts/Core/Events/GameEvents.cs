using UnityEngine;

namespace EmberWick.Roguelite.Core
{
    public enum GameStateId { None, Boot, MainMenu, SlotSelect, Hub, RoomLoading, Combat, RoomCleared, Reward, BossIntro, BossFight, Death, Victory, Paused }

    public struct GameStateChangedEvent : IEvent { public GameStateId From; public GameStateId To; }
    public struct PauseChangedEvent : IEvent { public bool Paused; }
}
