using DG.Tweening;
using EmberWick.Roguelite.Core;
using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>
    /// Fades a prop (tree, tall bush, pillar, big rock, gate) to a see-through alpha while the player stands inside the trigger
    /// behind it. Put on a child with a trigger collider on a layer the Player collides with (Interactable), never on Walls
    /// (enemy projectiles break on any Walls-layer collider). Fades the main renderer plus any extra renderers of multi-part props.
    /// </summary>
    public sealed class OverheadFade : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer _renderer;
        [Tooltip("Additional renderers that fade together with the main one (multi-part props).")]
        [SerializeField] private SpriteRenderer[] _extraRenderers;
        [SerializeField, Range(0f, 1f)] private float _fadedAlpha = 0.45f;
        [SerializeField, Min(0f)] private float _duration = 0.2f;

        private Tween _tween;
        private int _inside;
        private float _alpha = 1f;
        private DG.Tweening.Core.DOGetter<float> _getAlpha;
        private DG.Tweening.Core.DOSetter<float> _setAlpha;

        private void Awake()
        {
            _getAlpha = GetAlpha;
            _setAlpha = SetAlpha;
        }

        private void OnDisable()
        {
            _tween?.Kill();
            _tween = null;
            _inside = 0;
            SetAlpha(1f);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.gameObject.layer != GameLayers.Player) return;
            _inside++;
            if (_inside == 1) FadeTo(_fadedAlpha);
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.gameObject.layer != GameLayers.Player || _inside == 0) return;
            _inside--;
            if (_inside == 0) FadeTo(1f);
        }

        private void FadeTo(float alpha)
        {
            _tween?.Kill();
            _tween = DOTween.To(_getAlpha, _setAlpha, alpha, _duration).SetLink(gameObject);
        }

        private float GetAlpha() => _alpha;

        private void SetAlpha(float alpha)
        {
            _alpha = alpha;
            Apply(_renderer, alpha);
            if (_extraRenderers == null) return;
            for (int i = 0; i < _extraRenderers.Length; i++) Apply(_extraRenderers[i], alpha);
        }

        private static void Apply(SpriteRenderer sr, float alpha)
        {
            if (sr == null) return;
            Color c = sr.color;
            c.a = alpha;
            sr.color = c;
        }
    }
}
