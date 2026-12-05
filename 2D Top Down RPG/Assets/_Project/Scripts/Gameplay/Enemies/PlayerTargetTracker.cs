using EmberWick.Roguelite.Core;
using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>
    /// Persistent holder of the player transform (from PlayerSpawnedEvent) registered as IPlayerTarget, so enemies
    /// spawned after the player still find it. Place once in the bootstrap / room-persistent scene.
    /// </summary>
    public sealed class PlayerTargetTracker : MonoBehaviour, IPlayerTarget
    {
        private Transform _player;

        public Transform Player => _player;

        private void OnEnable()
        {
            EventBus<PlayerSpawnedEvent>.Subscribe(OnPlayerSpawned);
            EventBus<PlayerDiedEvent>.Subscribe(OnPlayerDied);
            Services.Register<IPlayerTarget>(this);
        }

        private void OnDisable()
        {
            EventBus<PlayerSpawnedEvent>.Unsubscribe(OnPlayerSpawned);
            EventBus<PlayerDiedEvent>.Unsubscribe(OnPlayerDied);
            Services.Unregister<IPlayerTarget>(this);
        }

        private void OnPlayerSpawned(PlayerSpawnedEvent evt) => _player = evt.Player != null ? evt.Player.transform : null;

        private void OnPlayerDied(PlayerDiedEvent evt) => _player = null;
    }
}
