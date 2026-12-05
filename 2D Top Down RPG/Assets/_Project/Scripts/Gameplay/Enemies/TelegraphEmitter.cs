using EmberWick.Roguelite.Core;
using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>
    /// Enemy-side telegraph helper: spawns pooled ground indicators (TelegraphView) and flashes the enemy sprite
    /// through SpriteFlash (falls back to a plain tint when no SpriteFlash exists).
    /// </summary>
    public sealed class TelegraphEmitter : MonoBehaviour
    {
        [SerializeField] private TelegraphView _ringPrefab;
        [SerializeField] private TelegraphView _linePrefab;
        [SerializeField] private SpriteFlash _flash;
        [SerializeField] private SpriteRenderer _sprite;

        private TelegraphView _ring;
        private int _ringGeneration;
        private TelegraphView _line;
        private int _lineGeneration;
        private Color _spriteBaseColor = Color.white;
        private bool _tinted;

        private void Awake()
        {
            if (_flash == null) _flash = GetComponentInChildren<SpriteFlash>(true);
            if (_sprite == null) _sprite = GetComponentInChildren<SpriteRenderer>(true);
        }

        private void OnDisable() => CancelAll();

        public void ShowRing(Vector2 center, float radius, float duration, Color color)
        {
            if (_ringPrefab == null || !Services.TryGet(out IPoolService pool)) return;
            HideRing();
            _ring = pool.Spawn(_ringPrefab, center, Quaternion.identity);
            _ring.ShowRing(center, radius, duration, color);
            _ringGeneration = _ring.Generation;
        }

        public void ShowLine(Vector2 from, Vector2 direction, float length, float width, float duration, Color color)
        {
            if (_linePrefab == null || !Services.TryGet(out IPoolService pool)) return;
            HideLine();
            _line = pool.Spawn(_linePrefab, from, Quaternion.identity);
            _line.ShowLine(from, direction, length, width, duration, color);
            _lineGeneration = _line.Generation;
        }

        /// <summary>Colour flash on the enemy sprite (intensity 0..1).</summary>
        public void FlashSprite(Color color, float duration, float intensity = 1f)
        {
            if (_flash != null) { _flash.Flash(color, duration, intensity); return; }
            if (_sprite == null) return;
            if (!_tinted) _spriteBaseColor = _sprite.color;
            _tinted = true;
            _sprite.color = Color.Lerp(_spriteBaseColor, color, intensity);
        }

        public void CancelAll()
        {
            HideRing();
            HideLine();
            if (_tinted && _sprite != null) _sprite.color = _spriteBaseColor;
            _tinted = false;
        }

        private void HideRing()
        {
            if (_ring != null && _ring.IsActive && _ring.Generation == _ringGeneration) _ring.Hide();
            _ring = null;
        }

        private void HideLine()
        {
            if (_line != null && _line.IsActive && _line.Generation == _lineGeneration) _line.Hide();
            _line = null;
        }
    }
}
