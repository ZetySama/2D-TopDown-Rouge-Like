using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>
    /// Hit flash (shader _FlashAmount/_FlashColor via MaterialPropertyBlock, no material instances) and i-frame alpha blink.
    /// Runs on unscaled time so it keeps animating during hitstop. Requires sprites using an EmberWick Sprite-*-Flash material.
    /// </summary>
    public sealed class SpriteFlash : MonoBehaviour
    {
        private static readonly int FlashAmountId = Shader.PropertyToID("_FlashAmount");
        private static readonly int FlashColorId = Shader.PropertyToID("_FlashColor");

        [SerializeField] private SpriteRenderer[] _renderers;

        private MaterialPropertyBlock _block;
        private Color[] _baseColors;
        private bool _cached;

        private Color _flashColor;
        private float _flashIntensity;
        private float _flashDuration;
        private float _flashElapsed;
        private bool _flashing;

        private float _blinkDuration;
        private float _blinkElapsed;
        private float _blinkFrequency;
        private float _blinkDimAlpha;
        private bool _blinking;
        private bool _blinkDimApplied;

        public bool IsFlashing => _flashing;
        public bool IsBlinking => _blinking;

        private void Awake() { Cache(); }

        private void OnDisable() { ResetVisuals(); }

        /// <summary>Starts a flash that fades from intensity to 0 over duration (unscaled seconds).</summary>
        public void Flash(Color color, float duration, float intensity = 1f)
        {
            if (duration <= 0f || intensity <= 0f) return;
            Cache();
            _flashColor = color;
            _flashIntensity = Mathf.Clamp01(intensity);
            _flashDuration = duration;
            _flashElapsed = 0f;
            _flashing = true;
            ApplyFlash(_flashIntensity);
            enabled = true;
        }

        /// <summary>Alpha blink (i-frames). dimAlpha is the low phase alpha multiplier; frequency in Hz.</summary>
        public void Blink(float duration, float frequency, float dimAlpha = 0.4f)
        {
            if (duration <= 0f || frequency <= 0f) return;
            Cache();
            if (!_blinking) CaptureBaseColors();
            _blinkDuration = duration;
            _blinkFrequency = frequency;
            _blinkDimAlpha = Mathf.Clamp01(dimAlpha);
            _blinkElapsed = 0f;
            _blinking = true;
            enabled = true;
        }

        public void StopBlink()
        {
            if (!_blinking) return;
            _blinking = false;
            RestoreColors();
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (_flashing)
            {
                _flashElapsed += dt;
                float t = _flashElapsed / _flashDuration;
                if (t >= 1f) { _flashing = false; ApplyFlash(0f); }
                else ApplyFlash(_flashIntensity * (1f - t));
            }

            if (_blinking)
            {
                _blinkElapsed += dt;
                if (_blinkElapsed >= _blinkDuration) { _blinking = false; RestoreColors(); }
                else
                {
                    bool dim = FeelMath.IsBlinkDim(_blinkElapsed, _blinkFrequency);
                    if (dim != _blinkDimApplied) ApplyBlink(dim);
                }
            }

            if (!_flashing && !_blinking) enabled = false;
        }

        private void Cache()
        {
            if (_cached) return;
            if (_renderers == null || _renderers.Length == 0) _renderers = GetComponentsInChildren<SpriteRenderer>(true);
            _block = new MaterialPropertyBlock();
            _baseColors = new Color[_renderers.Length];
            _cached = true;
            enabled = false;
        }

        private void CaptureBaseColors()
        {
            for (int i = 0; i < _renderers.Length; i++)
                if (_renderers[i] != null) _baseColors[i] = _renderers[i].color;
            _blinkDimApplied = false;
        }

        private void ApplyFlash(float amount)
        {
            for (int i = 0; i < _renderers.Length; i++)
            {
                SpriteRenderer r = _renderers[i];
                if (r == null) continue;
                r.GetPropertyBlock(_block);
                _block.SetFloat(FlashAmountId, amount);
                _block.SetColor(FlashColorId, _flashColor);
                r.SetPropertyBlock(_block);
            }
        }

        private void ApplyBlink(bool dim)
        {
            _blinkDimApplied = dim;
            for (int i = 0; i < _renderers.Length; i++)
            {
                SpriteRenderer r = _renderers[i];
                if (r == null) continue;
                Color c = _baseColors[i];
                if (dim) c.a *= _blinkDimAlpha;
                r.color = c;
            }
        }

        private void RestoreColors()
        {
            for (int i = 0; i < _renderers.Length; i++)
                if (_renderers[i] != null) _renderers[i].color = _baseColors[i];
            _blinkDimApplied = false;
        }

        private void ResetVisuals()
        {
            if (!_cached) return;
            if (_flashing) { _flashing = false; ApplyFlash(0f); }
            if (_blinking) { _blinking = false; RestoreColors(); }
        }
    }
}
