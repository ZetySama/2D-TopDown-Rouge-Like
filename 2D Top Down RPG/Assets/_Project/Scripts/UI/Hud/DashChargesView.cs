using DG.Tweening;
using EmberWick.Roguelite.Core;
using UnityEngine;
using UnityEngine.UI;

namespace EmberWick.Roguelite.UI
{
    /// <summary>
    /// Dash charge pips (feather icon sprites) driven by <see cref="PlayerDashChargesChangedEvent"/>. Pips are pre-created in the prefab.
    /// Full = bright white, empty = dark and shrunk.
    /// </summary>
    public sealed class DashChargesView : MonoBehaviour
    {
        [SerializeField] private Image[] _pips;
        [SerializeField] private Color _fullColor = Color.white;
        [SerializeField] private Color _emptyColor = new Color(0.22f, 0.2f, 0.28f, 0.75f);
        [SerializeField] private Color _flashColor = new Color(1f, 0.82f, 0.5f, 1f);
        [SerializeField] private float _emptyScale = 0.6f;
        [SerializeField] private float _spendDuration = 0.15f;
        [SerializeField] private float _refillPunch = 0.4f;
        [SerializeField] private float _refillDuration = 0.25f;

        private int _current = -1;
        private Tween[] _tweens;

        private void Awake() => _tweens = new Tween[_pips.Length];

        private void OnEnable() => EventBus<PlayerDashChargesChangedEvent>.Subscribe(OnChanged);

        private void OnDisable()
        {
            EventBus<PlayerDashChargesChangedEvent>.Unsubscribe(OnChanged);
            for (int i = 0; i < _tweens.Length; i++) { _tweens[i]?.Kill(); _tweens[i] = null; }
        }

        private void OnChanged(PlayerDashChargesChangedEvent e)
        {
            int previous = _current;
            _current = e.Current;
            for (int i = 0; i < _pips.Length; i++)
            {
                Image pip = _pips[i];
                bool visible = i < e.Max;
                pip.gameObject.SetActive(visible);
                if (!visible) continue;

                bool full = i < e.Current;
                bool wasFull = previous >= 0 && i < previous;
                _tweens[i]?.Kill();
                RectTransform rt = pip.rectTransform;

                if (previous < 0 || full == wasFull)
                {
                    pip.color = full ? _fullColor : _emptyColor;
                    rt.localScale = full ? Vector3.one : Vector3.one * _emptyScale;
                }
                else if (full)
                {
                    pip.color = _flashColor;
                    rt.localScale = Vector3.one;
                    _tweens[i] = DOTween.Sequence().SetUpdate(true)
                        .Append(rt.DOPunchScale(Vector3.one * _refillPunch, _refillDuration))
                        .Join(pip.DOColor(_fullColor, _refillDuration));
                }
                else
                {
                    _tweens[i] = DOTween.Sequence().SetUpdate(true)
                        .Append(pip.DOColor(_emptyColor, _spendDuration))
                        .Join(rt.DOScale(_emptyScale, _spendDuration).SetEase(Ease.OutQuad));
                }
            }
        }
    }
}
