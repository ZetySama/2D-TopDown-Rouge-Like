using DG.Tweening;
using EmberWick.Roguelite.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EmberWick.Roguelite.UI
{
    /// <summary>Hub HUD: permanent currencies (Ember Shards, Boss Hearts) top right. Count-up on change plus a punch.</summary>
    public sealed class HubHudView : MonoBehaviour
    {
        private const int CounterCount = 2;
        private const int EmberIndex = 0;
        private const int HeartIndex = 1;

        [SerializeField] private MainMenuTheme _theme = new MainMenuTheme();
        [SerializeField] private int _sortingOrder = 5;
        [SerializeField] private RectTransform[] _counterRoots = new RectTransform[0];
        [SerializeField] private TMP_Text[] _counterTexts = new TMP_Text[0];
        [SerializeField] private Image[] _counterIcons = new Image[0];
        [SerializeField] private float _countSeconds = 0.6f;
        [SerializeField] private float _punchStrength = 0.25f;
        [SerializeField, HideInInspector] private bool _built;

        private readonly float[] _shown = new float[CounterCount];
        private readonly int[] _target = new int[CounterCount];
        private readonly int[] _printed = new int[CounterCount];
        private readonly float[] _rate = new float[CounterCount];
        private readonly Tween[] _punch = new Tween[CounterCount];

        public void SetTheme(MainMenuTheme theme, int sortingOrder)
        {
            _theme = theme;
            _sortingOrder = sortingOrder;
        }

        /// <summary>Builds the child widgets once (editor builder bakes them into the prefab).</summary>
        public void Build()
        {
            if (_built) return;
            CanvasGroup group = MainMenuUiKit.SetupCanvasRoot(gameObject, _sortingOrder);
            group.interactable = false;
            group.blocksRaycasts = false;

            _counterRoots = new RectTransform[CounterCount];
            _counterTexts = new TMP_Text[CounterCount];
            _counterIcons = new Image[CounterCount];
            string[] names = { "Ember", "BossHeart" };
            for (int i = 0; i < CounterCount; i++)
            {
                Image bg = MainMenuUiKit.NewPanel(transform, names[i], _theme, Color.white);
                bg.raycastTarget = false;
                RectTransform rt = bg.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f);
                rt.pivot = new Vector2(1f, 1f);
                rt.sizeDelta = new Vector2(64f, 16f);
                rt.anchoredPosition = new Vector2(-8f, -8f - i * 19f);
                Image icon = MainMenuUiKit.NewImage(rt, "Icon", null, Color.white, false, false);
                icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                icon.rectTransform.pivot = new Vector2(0f, 0.5f);
                icon.rectTransform.sizeDelta = new Vector2(10f, 10f);
                icon.rectTransform.anchoredPosition = new Vector2(4f, 0f);
                icon.preserveAspect = true;
                TextMeshProUGUI text = MainMenuUiKit.NewText(rt, "Value", _theme, null, 9f, MainMenuUiKit.TextCol, TextAlignmentOptions.Right);
                MainMenuUiKit.Stretch(text.rectTransform, 0f);
                text.rectTransform.offsetMin = new Vector2(16f, 0f);
                text.rectTransform.offsetMax = new Vector2(-5f, 0f);
                _counterRoots[i] = rt;
                _counterTexts[i] = text;
                _counterIcons[i] = icon;
            }
            _built = true;
        }

        private static readonly string[] EmberRows =
        {
            "...o...", "..o#o..", ".o###o.", "o#####o", "o#####o", ".o###o.", "..o#o..", "...o..."
        };

        private static readonly string[] HeartRows =
        {
            ".oo.oo.", "o##o##o", "o#####o", "o#####o", ".o###o.", "..o#o..", "...o..."
        };

        private void Awake()
        {
            Build();
            _counterIcons[EmberIndex].sprite = MainMenuUiKit.PixelIcon(EmberRows, MainMenuUiKit.Ember, MainMenuUiKit.Outline);
            _counterIcons[HeartIndex].sprite = MainMenuUiKit.PixelIcon(HeartRows, MainMenuUiKit.Hex("#B3202A"), MainMenuUiKit.Outline);
            for (int i = 0; i < CounterCount; i++) Print(i, 0);
        }

        private void OnEnable() => EventBus<CurrencyChangedEvent>.Subscribe(OnCurrencyChanged);

        private void OnDisable()
        {
            EventBus<CurrencyChangedEvent>.Unsubscribe(OnCurrencyChanged);
            for (int i = 0; i < CounterCount; i++) { _punch[i]?.Kill(); _punch[i] = null; }
        }

        private void OnDestroy()
        {
            for (int i = 0; i < CounterCount; i++)
                if (_counterIcons != null && i < _counterIcons.Length && _counterIcons[i] != null && _counterIcons[i].sprite != null)
                {
                    Destroy(_counterIcons[i].sprite.texture);
                    Destroy(_counterIcons[i].sprite);
                }
        }

        /// <summary>Sets a balance without animation (initial value when the hub loads).</summary>
        public void SetValue(Currency currency, int amount)
        {
            int i = IndexOf(currency);
            if (i < 0) return;
            _target[i] = amount;
            _shown[i] = amount;
            Print(i, amount);
        }

        private static int IndexOf(Currency c) => c == Currency.EmberShards ? EmberIndex : c == Currency.BossHearts ? HeartIndex : -1;

        private void OnCurrencyChanged(CurrencyChangedEvent e)
        {
            int i = IndexOf(e.Currency);
            if (i < 0) return;
            _target[i] = e.Amount;
            float distance = Mathf.Abs(e.Amount - _shown[i]);
            _rate[i] = Mathf.Max(1f, distance / Mathf.Max(0.05f, _countSeconds));
            if (e.Delta == 0) return;
            _punch[i]?.Kill();
            _counterRoots[i].localScale = Vector3.one;
            _punch[i] = _counterRoots[i].DOPunchScale(Vector3.one * _punchStrength, 0.3f, 6, 0.6f).SetUpdate(true);
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            for (int i = 0; i < CounterCount; i++)
            {
                if (Mathf.Approximately(_shown[i], _target[i])) continue;
                _shown[i] = Mathf.MoveTowards(_shown[i], _target[i], _rate[i] * dt);
                int value = Mathf.RoundToInt(_shown[i]);
                if (value != _printed[i]) Print(i, value);
            }
        }

        private void Print(int i, int value)
        {
            _printed[i] = value;
            _counterTexts[i].text = value.ToString();
        }
    }
}
