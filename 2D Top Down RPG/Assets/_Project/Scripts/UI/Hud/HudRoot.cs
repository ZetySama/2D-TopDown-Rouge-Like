using DG.Tweening;
using EmberWick.Roguelite.Core;
using UnityEngine;

namespace EmberWick.Roguelite.UI
{
    /// <summary>Holds the run HUD parts; fades out on player death and toggles visibility by game state.</summary>
    public sealed class HudRoot : MonoBehaviour
    {
        [SerializeField] private CanvasGroup _group;
        [SerializeField] private HealthBarView _health;
        [SerializeField] private DashChargesView _dash;
        [SerializeField] private BannerView _banner;
        [SerializeField] private float _fadeDuration = 0.4f;

        private Tween _fade;

        public HealthBarView Health => _health;
        public DashChargesView Dash => _dash;
        public BannerView Banner => _banner;

        private void OnEnable()
        {
            EventBus<PlayerDiedEvent>.Subscribe(OnPlayerDied);
            EventBus<GameStateChangedEvent>.Subscribe(OnStateChanged);
        }

        private void OnDisable()
        {
            EventBus<PlayerDiedEvent>.Unsubscribe(OnPlayerDied);
            EventBus<GameStateChangedEvent>.Unsubscribe(OnStateChanged);
            _fade?.Kill();
            _fade = null;
        }

        private void OnPlayerDied(PlayerDiedEvent e) => FadeTo(0f);

        private void OnStateChanged(GameStateChangedEvent e) => FadeTo(IsHudState(e.To) ? 1f : 0f);

        private static bool IsHudState(GameStateId s)
        {
            switch (s)
            {
                case GameStateId.Hub:
                case GameStateId.RoomLoading:
                case GameStateId.Combat:
                case GameStateId.RoomCleared:
                case GameStateId.Reward:
                case GameStateId.BossIntro:
                case GameStateId.BossFight:
                case GameStateId.Paused:
                    return true;
                default:
                    return false;
            }
        }

        private void FadeTo(float alpha)
        {
            _fade?.Kill();
            _fade = _group.DOFade(alpha, _fadeDuration).SetUpdate(true);
        }
    }
}
