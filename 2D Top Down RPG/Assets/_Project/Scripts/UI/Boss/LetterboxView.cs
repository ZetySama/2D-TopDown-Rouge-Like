using DG.Tweening.Core;
using DG.Tweening;
using EmberWick.Roguelite.Core;
using UnityEngine;

namespace EmberWick.Roguelite.UI
{
    /// <summary>
    /// Cinematic letterbox: top and bottom black bars, each covering <c>_barRatio</c> of the screen height,
    /// tweened in/out by <see cref="LetterboxEvent"/>. Bars are anchored to the screen edges so sizing is resolution independent.
    /// </summary>
    public sealed class LetterboxView : MonoBehaviour
    {
        [SerializeField] private RectTransform _topBar;
        [SerializeField] private RectTransform _bottomBar;
        [SerializeField, Range(0f, 0.5f)] private float _barRatio = 0.12f;
        [SerializeField] private float _defaultDuration = 0.6f;

        private Tween _tween;
        private DOGetter<float> _get;
        private DOSetter<float> _set;
        private float _progress;

        public float Progress => _progress;

        private void Awake()
        {
            _get = GetProgress;
            _set = SetProgress;
            SetProgress(0f);
        }

        private void OnEnable() => EventBus<LetterboxEvent>.Subscribe(OnLetterbox);

        private void OnDisable()
        {
            EventBus<LetterboxEvent>.Unsubscribe(OnLetterbox);
            _tween?.Kill();
            _tween = null;
        }

        private float GetProgress() => _progress;

        private void SetProgress(float t)
        {
            _progress = t;
            float f = LetterboxMath.BarFraction(_barRatio, t);
            _topBar.anchorMin = new Vector2(0f, 1f - f);
            _topBar.anchorMax = Vector2.one;
            _bottomBar.anchorMin = Vector2.zero;
            _bottomBar.anchorMax = new Vector2(1f, f);
            _topBar.gameObject.SetActive(f > 0f);
            _bottomBar.gameObject.SetActive(f > 0f);
        }

        private void OnLetterbox(LetterboxEvent evt) => Set(evt.Visible, evt.Duration > 0f ? evt.Duration : _defaultDuration);

        public void Set(bool visible, float duration)
        {
            _tween?.Kill();
            _tween = DOTween.To(_get, _set, visible ? 1f : 0f, duration).SetEase(Ease.InOutCubic).SetUpdate(true);
        }
    }
}
