using DG.Tweening.Core;
using DG.Tweening;
using EmberWick.Roguelite.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EmberWick.Roguelite.UI
{
    /// <summary>
    /// Death screen: <see cref="PlayerDiedEvent"/> → 1.2 s delay → red-black fade, slammed "ÖLDÜN" title, then the
    /// <see cref="RunSummaryEvent"/> rows (killer, time, rooms, damage, boons) and an Ember Shard count-up, and a
    /// "Return to Hub" button raising <see cref="NavigationRequestEvent"/>. Without a summary only title + button show.
    /// All tweens run on unscaled time (the game may be slowed or paused).
    /// </summary>
    public sealed class DeathScreenView : MonoBehaviour
    {
        private const int RowCount = 5;

        [SerializeField] private CanvasGroup _group;
        [SerializeField] private GameObject _content;
        [SerializeField] private Image _dim;
        [SerializeField] private RectTransform _titleRect;
        [SerializeField] private TMP_Text _title;
        [SerializeField] private TMP_Text[] _rows;
        [SerializeField] private TMP_Text _emberLabel;
        [SerializeField] private TMP_Text _emberValue;
        [SerializeField] private Button _returnButton;
        [SerializeField] private CanvasGroup _returnGroup;
        [SerializeField] private TMP_Text _returnLabel;
        [SerializeField] private float _delay = 1.2f;
        [SerializeField] private Color _dimColor = new Color(0.10f, 0f, 0.02f, 0.9f);
        [SerializeField] private float _dimDuration = 0.7f;
        [SerializeField] private float _titleStartScale = 3f;
        [SerializeField] private float _titleSlamDuration = 0.35f;
        [SerializeField] private float _rowStagger = 0.15f;
        [SerializeField] private float _rowFade = 0.25f;
        [SerializeField] private float _countUpDuration = 1.2f;
        [SerializeField] private float _buttonFade = 0.3f;

        private IInputService _input;
        private Sequence _intro;
        private Sequence _stats;
        private Tween _countTween;
        private TweenCallback _showCallback;
        private TweenCallback _statsCallback;
        private DOGetter<float> _getCount;
        private DOSetter<float> _setCount;
        private RunSummaryEvent _summary;
        private bool _hasSummary;
        private bool _active;
        private bool _statsReady;
        private bool _statsShown;
        private float _countT;
        private int _emberTarget;

        public bool IsActive => _active;

        private void Awake()
        {
            MenuUiText.Ensure();
            _showCallback = ShowOverlay;
            _statsCallback = ShowStats;
            _getCount = () => _countT;
            _setCount = SetCount;
            ResetVisuals();
        }

        private void OnEnable()
        {
            EventBus<PlayerDiedEvent>.Subscribe(OnPlayerDied);
            EventBus<RunSummaryEvent>.Subscribe(OnRunSummary);
            EventBus<GameStateChangedEvent>.Subscribe(OnStateChanged);
            _returnButton.onClick.AddListener(OnReturnClicked);
            Services.TryGet(out _input);
        }

        private void OnDisable()
        {
            EventBus<PlayerDiedEvent>.Unsubscribe(OnPlayerDied);
            EventBus<RunSummaryEvent>.Unsubscribe(OnRunSummary);
            EventBus<GameStateChangedEvent>.Unsubscribe(OnStateChanged);
            _returnButton.onClick.RemoveListener(OnReturnClicked);
            KillTweens();
            _input = null;
        }

        private void OnPlayerDied(PlayerDiedEvent evt)
        {
            if (_active) return;
            _active = true;
            _statsReady = false;
            _statsShown = false;
            KillTweens();
            _intro = DOTween.Sequence().SetUpdate(true);
            _intro.AppendInterval(_delay);
            _intro.AppendCallback(_showCallback);
        }

        private void OnRunSummary(RunSummaryEvent evt)
        {
            if (evt.Victory) return;
            _summary = evt;
            _hasSummary = true;
            if (_active && _statsReady && !_statsShown) ShowStats();
        }

        private void OnStateChanged(GameStateChangedEvent evt)
        {
            if (!_active) return;
            if (evt.To == GameStateId.Hub || evt.To == GameStateId.MainMenu || evt.To == GameStateId.RoomLoading)
                Hide();
        }

        private void ShowOverlay()
        {
            _content.SetActive(true);
            _group.alpha = 1f;
            _group.blocksRaycasts = true;
            _title.SetText(Loc.Get(MenuUiText.DeathTitle));
            _title.color = UiColors.Blood;
            _returnLabel.SetText(Loc.Get(MenuUiText.DeathReturnHub));
            if (_input != null)
            {
                _input.SetGameplayEnabled(false);
                _input.SetUIEnabled(true);
            }

            _dim.color = new Color(_dimColor.r, _dimColor.g, _dimColor.b, 0f);
            _titleRect.localScale = Vector3.one * _titleStartScale;
            _title.alpha = 0f;

            _intro = DOTween.Sequence().SetUpdate(true);
            _intro.Append(_dim.DOFade(_dimColor.a, _dimDuration));
            _intro.Join(_title.DOFade(1f, _titleSlamDuration * 0.5f));
            _intro.Join(_titleRect.DOScale(1f, _titleSlamDuration).SetEase(Ease.OutBack));
            _intro.Insert(_titleSlamDuration, _titleRect.DOShakeAnchorPos(0.25f, 5f, 24));
            _intro.InsertCallback(_dimDuration, _statsCallback);
            _statsReady = true;
        }

        private void ShowStats()
        {
            if (_statsShown) return;
            _statsShown = true;
            _statsReady = true;
            _stats?.Kill();
            _stats = DOTween.Sequence().SetUpdate(true);

            int rowsUsed = 0;
            if (_hasSummary)
            {
                SetRow(0, MenuUiText.DeathKilledBy, string.IsNullOrEmpty(_summary.KilledBy) ? "-" : _summary.KilledBy);
                SetRow(1, MenuUiText.DeathTime, CountUpMath.FormatDuration(_summary.DurationSeconds));
                SetRow(2, MenuUiText.DeathRooms, _summary.RoomsCleared.ToString());
                SetRow(3, MenuUiText.DeathDamage, _summary.DamageDealt.ToString());
                SetRow(4, MenuUiText.DeathBoons, _summary.BoonCount.ToString());
                rowsUsed = Mathf.Min(RowCount, _rows.Length);
                for (int i = 0; i < rowsUsed; i++)
                    _stats.Insert(i * _rowStagger, _rows[i].DOFade(1f, _rowFade));

                _emberTarget = Mathf.Max(0, _summary.EmberShardsEarned);
                _emberLabel.SetText(Loc.Get(MenuUiText.DeathEmber));
                _emberLabel.alpha = 0f;
                _emberValue.alpha = 0f;
                _emberValue.SetText("+{0}", 0f);
                float at = rowsUsed * _rowStagger;
                _stats.Insert(at, _emberLabel.DOFade(1f, _rowFade));
                _stats.Insert(at, _emberValue.DOFade(1f, _rowFade));
                _countT = 0f;
                _countTween = DOTween.To(_getCount, _setCount, 1f, _countUpDuration).SetEase(Ease.Linear).SetUpdate(true).SetDelay(at + _rowFade);
                _stats.Insert(at + _rowFade + _countUpDuration, _returnGroup.DOFade(1f, _buttonFade));
            }
            else
            {
                _stats.Insert(0.3f, _returnGroup.DOFade(1f, _buttonFade));
            }
            _stats.OnComplete(OnStatsComplete);
        }

        private void OnStatsComplete()
        {
            _returnGroup.alpha = 1f;
            _returnGroup.interactable = true;
            _returnGroup.blocksRaycasts = true;
            SelectReturn();
        }

        private void Update()
        {
            if (!_active || _returnGroup == null || !_returnGroup.interactable) return;
            EventSystem es = EventSystem.current;
            if (es != null && es.currentSelectedGameObject != _returnButton.gameObject)
                SelectReturn();
        }

        private void SelectReturn()
        {
            EventSystem es = EventSystem.current;
            if (es != null && _returnButton != null) es.SetSelectedGameObject(_returnButton.gameObject);
        }

        private void SetRow(int index, string labelKey, string value)
        {
            if (index >= _rows.Length) return;
            _rows[index].SetText(Loc.Get(labelKey) + ": " + value);
            _rows[index].alpha = 0f;
        }

        private void SetCount(float t)
        {
            _countT = t;
            _emberValue.SetText("+{0}", CountUpMath.ValueAt(_emberTarget, t));
        }

        private void OnReturnClicked()
        {
            BoonUiAudio.Play(SfxId.UiClick);
            _returnGroup.interactable = false;
            EventBus<NavigationRequestEvent>.Raise(new NavigationRequestEvent { Target = GameStateId.Hub });
        }

        private void Hide()
        {
            KillTweens();
            _active = false;
            _hasSummary = false;
            ResetVisuals();
        }

        private void ResetVisuals()
        {
            _group.alpha = 0f;
            _group.blocksRaycasts = false;
            _returnGroup.alpha = 0f;
            _returnGroup.interactable = false;
            _returnGroup.blocksRaycasts = false;
            for (int i = 0; i < _rows.Length; i++) _rows[i].alpha = 0f;
            _emberLabel.alpha = 0f;
            _emberValue.alpha = 0f;
            _content.SetActive(false);
        }

        private void KillTweens()
        {
            _intro?.Kill(); _stats?.Kill(); _countTween?.Kill();
            _intro = null; _stats = null; _countTween = null;
        }
    }
}
