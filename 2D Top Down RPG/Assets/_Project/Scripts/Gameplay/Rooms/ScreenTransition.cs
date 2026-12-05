using System;
using DG.Tweening;
using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>
    /// Diagonal wipe between rooms: a rotated black panel slides in (Close), the room swaps, it slides out (Open).
    /// Uses unscaled time so it plays during hitstop/pause. Build as Canvas (overlay) > Image "Wipe".
    /// </summary>
    public sealed class ScreenTransition : MonoBehaviour
    {
        private const float OffscreenFactor = 1.5f;

        [SerializeField] private RectTransform _canvasRect;
        [SerializeField] private RectTransform _wipe;
        [SerializeField, Min(0f)] private float _closeDuration = 0.35f;
        [SerializeField, Min(0f)] private float _openDuration = 0.35f;
        [SerializeField] private float _angleDegrees = 30f;
        [SerializeField] private Ease _ease = Ease.InOutQuad;

        private Tween _tween;
        private Action _pending;
        private Vector2 _direction = Vector2.right;
        private float _offscreen;
        private float _offset;
        private TweenCallback _onTweenDone;
        private DG.Tweening.Core.DOGetter<float> _getOffset;
        private DG.Tweening.Core.DOSetter<float> _setOffset;

        public bool IsBusy => _tween != null && _tween.IsActive();

        private void Awake()
        {
            _onTweenDone = OnTweenDone;
            _getOffset = GetOffset;
            _setOffset = SetOffset;
            Hide();
        }

        private void OnDisable()
        {
            _tween?.Kill();
            _tween = null;
            _pending = null;
        }

        /// <summary>Slides the panel over the screen; <paramref name="onClosed"/> fires when fully covered.</summary>
        public void Close(Action onClosed)
        {
            Layout();
            _wipe.gameObject.SetActive(true);
            Run(-_offscreen, 0f, _closeDuration, onClosed);
        }

        /// <summary>Slides the panel away; <paramref name="onOpened"/> fires when the screen is clear.</summary>
        public void Open(Action onOpened)
        {
            Layout();
            _wipe.gameObject.SetActive(true);
            Run(0f, _offscreen, _openDuration, onOpened);
        }

        private void Run(float from, float to, float duration, Action done)
        {
            _tween?.Kill();
            _pending = done;
            _offset = from;
            SetOffset(from);
            _tween = DOTween.To(_getOffset, _setOffset, to, duration)
                .SetEase(_ease).SetUpdate(true).SetLink(gameObject).OnComplete(_onTweenDone);
        }

        private void OnTweenDone()
        {
            _tween = null;
            Action callback = _pending;
            _pending = null;
            if (_offset >= _offscreen) Hide();
            callback?.Invoke();
        }

        private void Layout()
        {
            Rect rect = _canvasRect.rect;
            float diagonal = Mathf.Sqrt(rect.width * rect.width + rect.height * rect.height);
            _offscreen = diagonal * OffscreenFactor;
            _wipe.sizeDelta = new Vector2(diagonal * 2f, diagonal * 2f);
            _wipe.localRotation = Quaternion.Euler(0f, 0f, _angleDegrees);
            float radians = _angleDegrees * Mathf.Deg2Rad;
            _direction = new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));
        }

        private float GetOffset() => _offset;

        private void SetOffset(float value)
        {
            _offset = value;
            _wipe.anchoredPosition = _direction * value;
        }

        private void Hide() => _wipe.gameObject.SetActive(false);
    }
}
