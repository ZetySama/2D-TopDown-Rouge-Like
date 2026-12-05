using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EmberWick.Roguelite.UI
{
    /// <summary>Simple credits panel: text scrolls upward inside a mask; Back button / Cancel closes.</summary>
    public sealed class CreditsView : MainMenuScreenBase
    {
        [SerializeField] private RectTransform _viewport;
        [SerializeField] private RectTransform _scrollText;
        [SerializeField] private Button _back;
        [SerializeField] private float _scrollSeconds = 28f;
        [SerializeField] private float _viewportHeight = 150f;
        [SerializeField] private float _textHeight = 330f;

        private Tween _scroll;

        protected override void BuildContent()
        {
            Image dim = MainMenuUiKit.NewImage(transform, "Dim", Theme.Pixel, new Color(0.04f, 0.03f, 0.06f, 0.88f), false, true);
            MainMenuUiKit.Stretch(dim.rectTransform, 0f);

            TextMeshProUGUI title = MainMenuUiKit.NewText(transform, "Title", Theme, "credits.title", 16f, MainMenuUiKit.Ember, TextAlignmentOptions.Center);
            title.rectTransform.anchorMin = title.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            title.rectTransform.pivot = new Vector2(0.5f, 1f);
            title.rectTransform.sizeDelta = new Vector2(300f, 22f);
            title.rectTransform.anchoredPosition = new Vector2(0f, -14f);

            Image panel = MainMenuUiKit.NewPanel(transform, "Panel", Theme, Color.white);
            _viewport = panel.rectTransform;
            _viewport.anchorMin = _viewport.anchorMax = new Vector2(0.5f, 0.5f);
            _viewport.sizeDelta = new Vector2(300f, _viewportHeight);
            _viewport.anchoredPosition = new Vector2(0f, -4f);
            RectTransform mask = MainMenuUiKit.Stretch("Mask", _viewport, 4f);
            mask.gameObject.AddComponent<RectMask2D>();

            TextMeshProUGUI body = MainMenuUiKit.NewText(mask, "Body", Theme, "credits.body", 9f, MainMenuUiKit.TextCol, TextAlignmentOptions.Top);
            body.textWrappingMode = TextWrappingModes.Normal;
            body.enableAutoSizing = false; // scrolling block: keeps its size, the viewport clips it
            body.overflowMode = TextOverflowModes.Overflow;
            _scrollText = body.rectTransform;
            _scrollText.anchorMin = new Vector2(0f, 1f);
            _scrollText.anchorMax = new Vector2(1f, 1f);
            _scrollText.pivot = new Vector2(0.5f, 1f);
            _scrollText.sizeDelta = new Vector2(0f, _textHeight);

            _back = MainMenuUiKit.NewButton(transform, "Back", Theme, "menu.back", new Vector2(90f, 18f));
            var rt = (RectTransform)_back.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, 10f);
        }

        protected override void OnWire() => _back.onClick.AddListener(RaiseBack);

        protected override void OnUnwire()
        {
            _scroll?.Kill();
            if (_back != null) _back.onClick.RemoveListener(RaiseBack);
        }

        protected override void OnShown()
        {
            _scroll?.Kill();
            float start = -(_viewportHeight - 8f);
            float end = _textHeight;
            _scrollText.anchoredPosition = new Vector2(0f, start);
            _scroll = _scrollText.DOAnchorPosY(end, _scrollSeconds).SetEase(Ease.Linear).SetUpdate(true);
        }

        protected override void OnHiding() => _scroll?.Kill();

        protected override GameObject FirstSelected() => _back != null ? _back.gameObject : null;
    }
}
