using DG.Tweening;
using EmberWick.Roguelite.Core;
using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>
    /// Pooled ground indicator (ring or line). Sprite is scaled from its own bounds, so the prefab can use any
    /// white ring sprite (ring prefab) or 1x1 white square (line prefab). Grows while blinking, then returns to the pool.
    /// </summary>
    public sealed class TelegraphView : MonoBehaviour, IPoolable
    {
        private const float StartScaleRatio = 0.25f;
        private const float BlinkPeriod = 0.12f;
        private const float MinAlphaRatio = 0.35f;
        private const float RadiusToDiameter = 2f;
        private const float MinSpriteSize = 0.0001f;

        [SerializeField] private SpriteRenderer _renderer;

        private float _timeLeft;
        private bool _active;
        private Tween _scaleTween;
        private Tween _blinkTween;

        /// <summary>Incremented on every Show; lets owners detect that their view was recycled.</summary>
        public int Generation { get; private set; }
        public bool IsActive => _active;

        private void Awake()
        {
            if (_renderer == null) _renderer = GetComponentInChildren<SpriteRenderer>(true);
            if (_renderer != null) _renderer.sortingLayerName = SortingLayers.GroundDetail;
        }

        public void ShowRing(Vector2 center, float radius, float duration, Color color)
        {
            float diameter = radius * RadiusToDiameter;
            transform.SetPositionAndRotation(center, Quaternion.identity);
            Begin(new Vector2(diameter, diameter), duration, color);
        }

        /// <summary>Line from <paramref name="from"/> along <paramref name="direction"/>; the line grows along its length.</summary>
        public void ShowLine(Vector2 from, Vector2 direction, float length, float width, float duration, Color color)
        {
            Vector2 dir = direction.sqrMagnitude > MinSpriteSize ? direction.normalized : Vector2.right;
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            transform.SetPositionAndRotation(from + dir * (length * 0.5f), Quaternion.Euler(0f, 0f, angle));
            Begin(new Vector2(length, width), duration, color);
        }

        public void Hide()
        {
            if (!_active) return;
            Stop();
            if (Services.TryGet(out IPoolService pool)) pool.Despawn(this);
            else gameObject.SetActive(false);
        }

        public void OnSpawned() { }

        public void OnDespawned() => Stop();

        private void Begin(Vector2 targetSize, float duration, Color color)
        {
            Stop();
            Generation++;
            _active = true;
            _timeLeft = duration;
            if (_renderer == null) return;

            Vector2 sprite = _renderer.sprite != null ? (Vector2)_renderer.sprite.bounds.size : Vector2.one;
            Vector3 full = new Vector3(targetSize.x / Mathf.Max(MinSpriteSize, sprite.x), targetSize.y / Mathf.Max(MinSpriteSize, sprite.y), 1f);
            transform.localScale = full * StartScaleRatio;
            _renderer.color = color;
            _scaleTween = transform.DOScale(full, duration).SetEase(Ease.OutQuad).SetLink(gameObject);
            _blinkTween = _renderer.DOFade(color.a * MinAlphaRatio, BlinkPeriod).SetLoops(-1, LoopType.Yoyo).SetLink(gameObject);
        }

        private void Update()
        {
            if (!_active) return;
            _timeLeft -= Time.deltaTime;
            if (_timeLeft <= 0f) Hide();
        }

        private void Stop()
        {
            _active = false;
            if (_scaleTween != null) { _scaleTween.Kill(); _scaleTween = null; }
            if (_blinkTween != null) { _blinkTween.Kill(); _blinkTween = null; }
        }

        private void OnDisable() => Stop();
    }
}
