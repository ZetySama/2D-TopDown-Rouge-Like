using DG.Tweening;
using EmberWick.Roguelite.Core;
using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>
    /// Fades a prop's SpriteRenderer (tree canopy) while the player stands inside the trigger behind it.
    /// Put on a child with a trigger collider on a layer the Player collides with (Interactable), never on Walls
    /// (enemy projectiles break on any Walls-layer collider).
    /// </summary>
    public sealed class OverheadFade : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer _renderer;
        [SerializeField, Range(0f, 1f)] private float _fadedAlpha = 0.45f;
        [SerializeField, Min(0f)] private float _duration = 0.2f;

        private Tween _tween;
        private int _inside;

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
            if (_renderer == null) return;
            _tween?.Kill();
            _tween = _renderer.DOFade(alpha, _duration).SetLink(gameObject);
        }

        private void SetAlpha(float alpha)
        {
            if (_renderer == null) return;
            Color c = _renderer.color;
            c.a = alpha;
            _renderer.color = c;
        }
    }
}
