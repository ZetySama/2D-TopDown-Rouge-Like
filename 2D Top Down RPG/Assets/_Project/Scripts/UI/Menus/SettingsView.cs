using System.Collections.Generic;
using DG.Tweening;
using EmberWick.Roguelite.Core;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace EmberWick.Roguelite.UI
{
    /// <summary>
    /// Settings screen (Audio / Display / Controls / Gameplay). One prefab serves the main menu and the pause menu:
    /// call <see cref="MainMenuScreenBase.Show"/>, listen to <see cref="MainMenuScreenBase.BackRequested"/> and call Hide.
    /// Values go through <see cref="ISettingsService"/>; key bindings are rebound on <see cref="IInputService.Actions"/>
    /// and persisted as JSON in PlayerPrefs (the key InputService reads on start).
    /// </summary>
    public sealed class SettingsView : MainMenuScreenBase
    {
        private const int AudioSliderCount = 5;
        private const int SliderShake = 5;
        private const int SliderVignette = 6;
        private const int SliderCount = 7;
        private const int ToggleFullscreen = 0, ToggleVSync = 1, ToggleDamage = 2, ToggleFlashes = 3, ToggleCount = 4;
        private const int StepResolution = 0, StepFps = 1, StepLanguage = 2, StepDevice = 3, StepCount = 4;
        private const int TabCount = 4;
        private const string GameplayMapName = "Gameplay";
        private const string SchemeKeyboard = "Keyboard&Mouse";
        private const string SchemeGamepad = "Gamepad";
        private const float RebindStartDelay = 0.2f;
        private const float RebindWaitForAnother = 0.1f;

        private static readonly string[] SliderKeys =
        {
            SettingsKeys.AudioMaster, SettingsKeys.AudioMusic, SettingsKeys.AudioSfx, SettingsKeys.AudioVoice, SettingsKeys.AudioUi,
            SettingsKeys.ScreenShake, SettingsKeys.Vignette
        };

        private static readonly float[] SliderDefaults = { 1f, 0.8f, 0.8f, 1f, 0.8f, 1f, 1f };
        private static readonly string[] ToggleKeys = { SettingsKeys.Fullscreen, SettingsKeys.VSync, SettingsKeys.DamageNumbers, SettingsKeys.Flashes };
        private static readonly string[] TabKeys = { "settings.tab.audio", "settings.tab.display", "settings.tab.controls", "settings.tab.gameplay" };

        private sealed class ControlRow
        {
            public RectTransform Root;
            public TMP_Text Label;
            public TMP_Text Value;
            public Button Rebind;
            public TMP_Text RebindLabel;
            public InputAction Action;
            public int BindingIndex;
            public bool Locked;
        }

        [SerializeField] private Button[] _tabButtons = new Button[0];
        [SerializeField] private GameObject[] _tabPanels = new GameObject[0];
        [SerializeField] private Slider[] _sliders = new Slider[0];
        [SerializeField] private TMP_Text[] _sliderValues = new TMP_Text[0];
        [SerializeField] private Toggle[] _toggles = new Toggle[0];
        [SerializeField] private TMP_Text[] _toggleValues = new TMP_Text[0];
        [SerializeField] private Button[] _stepPrev = new Button[0];
        [SerializeField] private Button[] _stepNext = new Button[0];
        [SerializeField] private TMP_Text[] _stepValue = new TMP_Text[0];
        [SerializeField] private RectTransform _controlsContent;
        [SerializeField] private TMP_Text _controlsMessage;
        [SerializeField] private Button _resetBindings;
        [SerializeField] private Button _back;

        private readonly List<ControlRow> _controlRows = new List<ControlRow>();
        private readonly List<Vector2Int> _resolutions = new List<Vector2Int>();
        private ISettingsService _settings;
        private int _activeTab;
        private int _device;
        private bool _dirty;
        private bool _refreshing;
        private ControlRow _rebindRow;
        private InputActionRebindingExtensions.RebindingOperation _rebindOp;
        private bool _rebindWasEnabled;
        private Tween _rebindDelay;
        private int _ignoreBackUntilFrame = -1;

        // ---- Build ----------------------------------------------------------------------

        protected override void BuildContent()
        {
            Transform root = transform;
            Image dim = MainMenuUiKit.NewImage(root, "Dim", Theme.Pixel, new Color(0.04f, 0.03f, 0.06f, 0.9f), false, true);
            MainMenuUiKit.Stretch(dim.rectTransform, 0f);

            Image panel = MainMenuUiKit.NewPanel(root, "Panel", Theme, Color.white);
            RectTransform panelRt = panel.rectTransform;
            panelRt.anchorMin = panelRt.anchorMax = new Vector2(0.5f, 0.5f);
            panelRt.sizeDelta = new Vector2(420f, 232f);

            TextMeshProUGUI title = MainMenuUiKit.NewText(panelRt, "Title", Theme, "settings.title", 14f, MainMenuUiKit.Ember, TextAlignmentOptions.Center);
            PlaceTop(title.rectTransform, 8f, 18f, 300f);

            // Tabs
            RectTransform tabs = MainMenuUiKit.NewRect("Tabs", panelRt);
            PlaceTop(tabs, 30f, 16f, 404f);
            MainMenuUiKit.AddHorizontal(tabs.gameObject, 4f, 0, TextAnchor.MiddleCenter);
            _tabButtons = new Button[TabCount];
            _tabPanels = new GameObject[TabCount];
            for (int i = 0; i < TabCount; i++)
                _tabButtons[i] = MainMenuUiKit.NewButton(tabs, "Tab" + i, Theme, TabKeys[i], new Vector2(98f, 16f), 8f);

            _sliders = new Slider[SliderCount];
            _sliderValues = new TMP_Text[SliderCount];
            _toggles = new Toggle[ToggleCount];
            _toggleValues = new TMP_Text[ToggleCount];
            _stepPrev = new Button[StepCount];
            _stepNext = new Button[StepCount];
            _stepValue = new TMP_Text[StepCount];

            // Audio tab
            RectTransform audio = NewTab(panelRt, "AudioTab", 0);
            string[] audioLabels = { "settings.audio.master", "settings.audio.music", "settings.audio.sfx", "settings.audio.voice", "settings.audio.ui" };
            for (int i = 0; i < AudioSliderCount; i++) AddSliderRow(audio, audioLabels[i], i);

            // Display tab
            RectTransform display = NewTab(panelRt, "DisplayTab", 1);
            AddStepperRow(display, "settings.display.resolution", StepResolution);
            AddToggleRow(display, "settings.display.fullscreen", ToggleFullscreen);
            AddToggleRow(display, "settings.display.vsync", ToggleVSync);
            AddStepperRow(display, "settings.display.fps", StepFps);

            // Controls tab
            RectTransform controls = NewTab(panelRt, "ControlsTab", 2);
            AddStepperRow(controls, "settings.controls.device", StepDevice);
            ScrollRect scroll = MainMenuUiKit.NewScroll(controls, "Scroll", out _controlsContent, 2f, 0);
            MainMenuUiKit.SetLayoutSize(scroll.gameObject, 350f, 100f);
            _controlsMessage = MainMenuUiKit.NewText(controls, "Message", Theme, "settings.controls.no_input", 8f, MainMenuUiKit.Danger, TextAlignmentOptions.Center);
            _controlsMessage.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            _controlsMessage.rectTransform.anchorMin = _controlsMessage.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            _controlsMessage.rectTransform.sizeDelta = new Vector2(300f, 14f);
            _controlsMessage.gameObject.SetActive(false);
            _resetBindings = MainMenuUiKit.NewButton(controls, "Reset", Theme, "settings.controls.reset", new Vector2(140f, 16f), 8f);

            // Gameplay tab
            RectTransform gameplay = NewTab(panelRt, "GameplayTab", 3);
            AddToggleRow(gameplay, "settings.gameplay.damage_numbers", ToggleDamage);
            AddSliderRow(gameplay, "settings.gameplay.shake", SliderShake);
            AddToggleRow(gameplay, "settings.gameplay.flashes", ToggleFlashes);
            AddSliderRow(gameplay, "settings.gameplay.vignette", SliderVignette);
            AddStepperRow(gameplay, "settings.gameplay.language", StepLanguage);

            _back = MainMenuUiKit.NewButton(panelRt, "Back", Theme, "menu.back", new Vector2(90f, 16f), 8f);
            var backRt = (RectTransform)_back.transform;
            backRt.anchorMin = backRt.anchorMax = new Vector2(0.5f, 0f);
            backRt.pivot = new Vector2(0.5f, 0f);
            backRt.anchoredPosition = new Vector2(0f, 8f);

            for (int i = 1; i < TabCount; i++) _tabPanels[i].SetActive(false);
        }

        private static void PlaceTop(RectTransform rt, float y, float height, float width)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.sizeDelta = new Vector2(width, height);
            rt.anchoredPosition = new Vector2(0f, -y);
        }

        private RectTransform NewTab(Transform parent, string name, int index)
        {
            RectTransform tab = MainMenuUiKit.NewRect(name, parent);
            PlaceTop(tab, 52f, 150f, 390f);
            MainMenuUiKit.AddVertical(tab.gameObject, 4f, 0, TextAnchor.UpperCenter);
            _tabPanels[index] = tab.gameObject;
            return tab;
        }

        private RectTransform NewRow(Transform tab, string labelKey)
        {
            RectTransform row = MainMenuUiKit.NewRect("Row", tab);
            MainMenuUiKit.SetLayoutSize(row.gameObject, 390f, 18f);
            TextMeshProUGUI label = MainMenuUiKit.NewText(row, "Label", Theme, labelKey, 8f, MainMenuUiKit.TextCol, TextAlignmentOptions.Left);
            label.rectTransform.anchorMin = new Vector2(0f, 0f);
            label.rectTransform.anchorMax = new Vector2(0.44f, 1f);
            label.rectTransform.offsetMin = new Vector2(4f, 0f);
            label.rectTransform.offsetMax = Vector2.zero;
            return row;
        }

        private void AddSliderRow(Transform tab, string labelKey, int index)
        {
            RectTransform row = NewRow(tab, labelKey);
            Slider slider = MainMenuUiKit.NewSlider(row, "Slider", Theme, new Vector2(100f, 12f));
            var rt = (RectTransform)slider.transform;
            rt.anchorMin = new Vector2(0.46f, 0.1f);
            rt.anchorMax = new Vector2(0.86f, 0.9f);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            TextMeshProUGUI value = MainMenuUiKit.NewText(row, "Value", Theme, null, 8f, MainMenuUiKit.Gold, TextAlignmentOptions.Right);
            value.rectTransform.anchorMin = new Vector2(0.87f, 0f);
            value.rectTransform.anchorMax = new Vector2(1f, 1f);
            value.rectTransform.offsetMin = Vector2.zero;
            value.rectTransform.offsetMax = new Vector2(-4f, 0f);
            _sliders[index] = slider;
            _sliderValues[index] = value;
        }

        private void AddToggleRow(Transform tab, string labelKey, int index)
        {
            RectTransform row = NewRow(tab, labelKey);
            Toggle toggle = MainMenuUiKit.NewToggle(row, "Toggle", Theme, 14f);
            var rt = (RectTransform)toggle.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.46f, 0.5f);
            rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            TextMeshProUGUI value = MainMenuUiKit.NewText(row, "Value", Theme, null, 8f, MainMenuUiKit.Gold, TextAlignmentOptions.Left);
            value.rectTransform.anchorMin = new Vector2(0.46f, 0f);
            value.rectTransform.anchorMax = new Vector2(1f, 1f);
            value.rectTransform.offsetMin = new Vector2(20f, 0f);
            value.rectTransform.offsetMax = Vector2.zero;
            _toggles[index] = toggle;
            _toggleValues[index] = value;
        }

        private void AddStepperRow(Transform tab, string labelKey, int index)
        {
            RectTransform row = NewRow(tab, labelKey);
            Button prev = MainMenuUiKit.NewButton(row, "Prev", Theme, null, new Vector2(14f, 14f), 8f);
            prev.GetComponentInChildren<TMP_Text>().text = "<";
            var prevRt = (RectTransform)prev.transform;
            prevRt.anchorMin = prevRt.anchorMax = new Vector2(0.46f, 0.5f);
            prevRt.pivot = new Vector2(0f, 0.5f);
            prevRt.anchoredPosition = Vector2.zero;
            Button next = MainMenuUiKit.NewButton(row, "Next", Theme, null, new Vector2(14f, 14f), 8f);
            next.GetComponentInChildren<TMP_Text>().text = ">";
            var nextRt = (RectTransform)next.transform;
            nextRt.anchorMin = nextRt.anchorMax = new Vector2(1f, 0.5f);
            nextRt.pivot = new Vector2(1f, 0.5f);
            nextRt.anchoredPosition = new Vector2(-4f, 0f);
            TextMeshProUGUI value = MainMenuUiKit.NewText(row, "Value", Theme, null, 8f, MainMenuUiKit.TextCol, TextAlignmentOptions.Center);
            value.rectTransform.anchorMin = new Vector2(0.46f, 0f);
            value.rectTransform.anchorMax = new Vector2(1f, 1f);
            value.rectTransform.offsetMin = new Vector2(18f, 0f);
            value.rectTransform.offsetMax = new Vector2(-22f, 0f);
            _stepPrev[index] = prev;
            _stepNext[index] = next;
            _stepValue[index] = value;
        }

        // ---- Wiring ---------------------------------------------------------------------

        protected override void OnWire()
        {
            for (int i = 0; i < TabCount; i++)
            {
                int tab = i;
                _tabButtons[i].onClick.AddListener(() => SelectTab(tab));
            }
            for (int i = 0; i < SliderCount; i++)
            {
                int index = i;
                _sliders[i].onValueChanged.AddListener(v => OnSliderChanged(index, v));
                if (_sliders[i].GetComponent<MainMenuSliderHandleFx>() == null)
                    _sliders[i].gameObject.AddComponent<MainMenuSliderHandleFx>();
            }
            for (int i = 0; i < ToggleCount; i++)
            {
                int index = i;
                _toggles[i].onValueChanged.AddListener(v => OnToggleChanged(index, v));
            }
            for (int i = 0; i < StepCount; i++)
            {
                int index = i;
                _stepPrev[i].onClick.AddListener(() => OnStep(index, -1));
                _stepNext[i].onClick.AddListener(() => OnStep(index, 1));
            }
            _resetBindings.onClick.AddListener(ResetBindings);
            _back.onClick.AddListener(RaiseBack);
            MainMenuLoc.Changed += RefreshTexts;
        }

        protected override void OnUnwire()
        {
            MainMenuLoc.Changed -= RefreshTexts;
            CancelRebind();
            for (int i = 0; i < _tabButtons.Length; i++) if (_tabButtons[i] != null) _tabButtons[i].onClick.RemoveAllListeners();
            for (int i = 0; i < _sliders.Length; i++) if (_sliders[i] != null) _sliders[i].onValueChanged.RemoveAllListeners();
            for (int i = 0; i < _toggles.Length; i++) if (_toggles[i] != null) _toggles[i].onValueChanged.RemoveAllListeners();
            for (int i = 0; i < _stepPrev.Length; i++)
            {
                if (_stepPrev[i] != null) _stepPrev[i].onClick.RemoveAllListeners();
                if (_stepNext[i] != null) _stepNext[i].onClick.RemoveAllListeners();
            }
            if (_resetBindings != null) _resetBindings.onClick.RemoveListener(ResetBindings);
            if (_back != null) _back.onClick.RemoveListener(RaiseBack);
        }

        // ---- Show / hide ----------------------------------------------------------------

        protected override void OnShown()
        {
            Services.TryGet(out _settings);
            _dirty = false;
            _device = IsGamepadActive() ? 1 : 0;
            SelectTab(_activeTab);
            RefreshAll();
        }

        protected override void Update()
        {
            base.Update();
            if (!IsOpen || _rebindOp != null || _rebindDelay != null) return;
            Gamepad pad = Gamepad.current;
            if (pad == null) return;
            int delta = pad.rightShoulder.wasPressedThisFrame ? 1 : pad.leftShoulder.wasPressedThisFrame ? -1 : 0;
            if (delta == 0) return;
            SelectTab(SettingsLogic.Wrap(_activeTab, delta, TabCount));
            MainMenuUiKit.PlaySfx(SfxId.UiHover);
            MainMenuUiKit.Select(_tabButtons[_activeTab].gameObject);
        }

        protected override void OnHiding()
        {
            CancelRebind();
            SaveIfDirty();
        }

        protected override GameObject FirstSelected() => _tabButtons.Length > 0 ? _tabButtons[_activeTab].gameObject : null;

        protected override void HandleBack()
        {
            if (_rebindOp != null || _rebindDelay != null || Time.frameCount <= _ignoreBackUntilFrame) return;
            RaiseBack();
        }

        private void SaveIfDirty()
        {
            if (_dirty && _settings != null) _settings.Save();
            _dirty = false;
        }

        private void SelectTab(int index)
        {
            _activeTab = Mathf.Clamp(index, 0, TabCount - 1);
            for (int i = 0; i < TabCount; i++)
            {
                _tabPanels[i].SetActive(i == _activeTab);
                _tabButtons[i].targetGraphic.color = i == _activeTab ? new Color(1f, 0.62f, 0.3f, 1f) : Color.white;
            }
            if (_activeTab == 2) RefreshControls();
        }

        // ---- Value access ---------------------------------------------------------------

        private float GetFloat(string key, float fallback) => _settings != null ? _settings.GetFloat(key, fallback) : fallback;
        private int GetInt(string key, int fallback) => _settings != null ? _settings.GetInt(key, fallback) : fallback;

        private void SetFloat(string key, float value)
        {
            if (_settings == null) return;
            _settings.SetFloat(key, value);
            _dirty = true;
        }

        private void SetInt(string key, int value)
        {
            if (_settings == null) return;
            _settings.SetInt(key, value);
            _dirty = true;
        }

        private int DefaultToggle(int index) => index == ToggleFullscreen ? (Screen.fullScreen ? 1 : 0) : 1;

        // ---- Refresh --------------------------------------------------------------------

        private void RefreshTexts() { if (IsOpen) RefreshAll(); }

        private void RefreshAll()
        {
            _refreshing = true;
            for (int i = 0; i < SliderCount; i++)
            {
                float v = Mathf.Clamp01(GetFloat(SliderKeys[i], SliderDefaults[i]));
                _sliders[i].SetValueWithoutNotify(v);
                _sliderValues[i].text = SettingsLogic.PercentText(v);
            }
            for (int i = 0; i < ToggleCount; i++)
            {
                bool on = GetInt(ToggleKeys[i], DefaultToggle(i)) != 0;
                _toggles[i].SetIsOnWithoutNotify(on);
                _toggleValues[i].text = Loc.Get(on ? "settings.on" : "settings.off");
            }
            _resolutions.Clear();
            _resolutions.AddRange(SettingsLogic.BuildResolutionList(Screen.resolutions));
            RefreshSteppers();
            _refreshing = false;
            if (_activeTab == 2) RefreshControls();
        }

        private int CurrentResolutionIndex()
        {
            int stored = GetInt(SettingsKeys.ResolutionIndex, -1);
            if (stored >= 0 && stored < _resolutions.Count) return stored;
            return SettingsLogic.FindResolutionIndex(_resolutions, Screen.width, Screen.height);
        }

        private void RefreshSteppers()
        {
            int res = CurrentResolutionIndex();
            _stepValue[StepResolution].text = res >= 0 ? SettingsLogic.ResolutionText(_resolutions[res]) : Screen.width + " x " + Screen.height;
            int fps = SettingsLogic.FpsOptions[SettingsLogic.FpsIndex(GetInt(SettingsKeys.FpsLimit, 0))];
            _stepValue[StepFps].text = fps > 0 ? fps.ToString() : Loc.Get("settings.fps_unlimited");
            _stepValue[StepLanguage].text = Loc.Get(Loc.Current == Language.English ? "settings.lang.en" : "settings.lang.tr");
            _stepValue[StepDevice].text = Loc.Get(_device == 0 ? "settings.controls.keyboard" : "settings.controls.gamepad");
        }

        // ---- Handlers -------------------------------------------------------------------

        private void OnSliderChanged(int index, float value)
        {
            if (_refreshing) return;
            SetFloat(SliderKeys[index], value);
            _sliderValues[index].text = SettingsLogic.PercentText(value);
        }

        private void OnToggleChanged(int index, bool on)
        {
            if (_refreshing) return;
            SetInt(ToggleKeys[index], on ? 1 : 0);
            _toggleValues[index].text = Loc.Get(on ? "settings.on" : "settings.off");
            if (index == ToggleFullscreen || index == ToggleVSync) SettingsApplier.ApplyDisplay(_settings);
        }

        private void OnStep(int index, int delta)
        {
            switch (index)
            {
                case StepResolution:
                    if (_resolutions.Count == 0) return;
                    SetInt(SettingsKeys.ResolutionIndex, SettingsLogic.Wrap(CurrentResolutionIndex(), delta, _resolutions.Count));
                    SettingsApplier.ApplyDisplay(_settings);
                    break;
                case StepFps:
                    int fpsIndex = SettingsLogic.Wrap(SettingsLogic.FpsIndex(GetInt(SettingsKeys.FpsLimit, 0)), delta, SettingsLogic.FpsOptions.Length);
                    SetInt(SettingsKeys.FpsLimit, SettingsLogic.FpsOptions[fpsIndex]);
                    SettingsApplier.ApplyDisplay(_settings);
                    break;
                case StepLanguage:
                    int lang = SettingsLogic.Wrap((int)Loc.Current, delta, 2);
                    SetInt(SettingsKeys.Language, lang);
                    MainMenuLoc.SetLanguage((Language)lang); // refreshes all labels (this view repaints via RefreshTexts)
                    return;
                case StepDevice:
                    _device = SettingsLogic.Wrap(_device, delta, 2);
                    RefreshSteppers();
                    RefreshControls();
                    return;
            }
            RefreshSteppers();
        }

        // ---- Controls / rebinding -------------------------------------------------------

        private static bool InScheme(in InputBinding binding, string scheme)
        {
            return !string.IsNullOrEmpty(binding.groups) && binding.groups.Contains(scheme);
        }

        private InputActionAsset Actions => Services.TryGet(out IInputService input) ? input.Actions : null;

        private void RefreshControls()
        {
            InputActionAsset asset = Actions;
            InputActionMap map = asset != null ? asset.FindActionMap(GameplayMapName, false) : null;
            _controlsMessage.gameObject.SetActive(map == null);
            _resetBindings.interactable = map != null;
            int used = 0;
            if (map != null)
            {
                string scheme = _device == 0 ? SchemeKeyboard : SchemeGamepad;
                var actions = map.actions;
                for (int a = 0; a < actions.Count; a++)
                {
                    InputAction action = actions[a];
                    var bindings = action.bindings;
                    string composite = null;
                    int schemeMatches = 0;
                    for (int b = 0; b < bindings.Count; b++)
                    {
                        InputBinding binding = bindings[b];
                        if (binding.isComposite) { composite = binding.name; continue; }
                        if (!binding.isPartOfComposite) composite = null;
                        if (!InScheme(in binding, scheme)) continue;
                        schemeMatches++;
                        ControlRow row = GetControlRow(used++);
                        row.Action = action;
                        row.BindingIndex = b;
                        row.Locked = !binding.isPartOfComposite && action.expectedControlType == "Vector2";
                        string label = Loc.Get(SettingsLogic.ActionLabelKey(action.name));
                        if (binding.isPartOfComposite) label += " - " + composite + " " + Loc.Get(SettingsLogic.PartLabelKey(binding.name));
                        else if (schemeMatches > 1) label += " (" + schemeMatches + ")";
                        row.Label.text = label;
                        PaintRow(row);
                    }
                }
            }
            for (int i = 0; i < _controlRows.Count; i++) _controlRows[i].Root.gameObject.SetActive(i < used);
        }

        private void PaintRow(ControlRow row)
        {
            string display = null;
            if (_device == 1 && row.Action != null && row.BindingIndex >= 0 && row.BindingIndex < row.Action.bindings.Count)
            {
                GamepadGlyphStyle style = Services.TryGet(out IInputService input) ? input.ActiveGamepadStyle : GamepadGlyphStyle.Xbox;
                display = InputGlyphLogic.FormatControlPath(row.Action.bindings[row.BindingIndex].effectivePath, style, Loc.Current);
            }
            if (string.IsNullOrEmpty(display))
                display = row.Action.GetBindingDisplayString(row.BindingIndex, InputBinding.DisplayStringOptions.DontIncludeInteractions);
            row.Value.text = string.IsNullOrEmpty(display) ? Loc.Get("settings.controls.unbound") : display;
            row.Rebind.interactable = !row.Locked;
            row.RebindLabel.text = Loc.Get(row.Locked ? "settings.controls.locked" : "settings.controls.rebind");
        }

        private ControlRow GetControlRow(int index)
        {
            if (index < _controlRows.Count) return _controlRows[index];
            var row = new ControlRow();
            row.Root = MainMenuUiKit.NewRect("ControlRow", _controlsContent);
            MainMenuUiKit.SetLayoutSize(row.Root.gameObject, 340f, 16f);
            Image bg = row.Root.gameObject.AddComponent<Image>();
            bg.sprite = Theme.Pixel;
            bg.color = new Color(1f, 1f, 1f, 0.05f);
            bg.raycastTarget = false;

            row.Label = MainMenuUiKit.NewText(row.Root, "Label", Theme, null, 7.5f, MainMenuUiKit.TextCol, TextAlignmentOptions.Left);
            row.Label.rectTransform.anchorMin = new Vector2(0f, 0f);
            row.Label.rectTransform.anchorMax = new Vector2(0.52f, 1f);
            row.Label.rectTransform.offsetMin = new Vector2(4f, 0f);
            row.Label.rectTransform.offsetMax = Vector2.zero;
            row.Value = MainMenuUiKit.NewText(row.Root, "Value", Theme, null, 7.5f, MainMenuUiKit.Gold, TextAlignmentOptions.Center);
            row.Value.rectTransform.anchorMin = new Vector2(0.53f, 0f);
            row.Value.rectTransform.anchorMax = new Vector2(0.78f, 1f);
            row.Value.rectTransform.offsetMin = row.Value.rectTransform.offsetMax = Vector2.zero;
            row.Rebind = MainMenuUiKit.NewButton(row.Root, "Rebind", Theme, null, new Vector2(60f, 13f), 7f);
            var rt = (RectTransform)row.Rebind.transform;
            rt.anchorMin = new Vector2(0.8f, 0.5f);
            rt.anchorMax = new Vector2(0.995f, 0.5f);
            rt.offsetMin = new Vector2(0f, -6.5f);
            rt.offsetMax = new Vector2(0f, 6.5f);
            row.RebindLabel = row.Rebind.GetComponentInChildren<TMP_Text>();
            row.Rebind.gameObject.AddComponent<MainMenuScrollFollow>();
            ControlRow captured = row;
            row.Rebind.onClick.AddListener(() => BeginRebind(captured));
            _controlRows.Add(row);
            return row;
        }

        private void BeginRebind(ControlRow row)
        {
            if (_rebindOp != null || _rebindDelay != null || row.Locked || row.Action == null) return;
            _rebindRow = row;
            row.Value.text = Loc.Get(_device == 1 ? "settings.controls.listening_pad" : "settings.controls.listening");
            Group.interactable = false;
            // Wait so the key / button that activated the button is released before listening.
            _rebindDelay = DOVirtual.DelayedCall(RebindStartDelay, StartRebindOperation, true);
        }

        private void StartRebindOperation()
        {
            _rebindDelay = null;
            ControlRow row = _rebindRow;
            if (row == null) { Group.interactable = IsOpen; return; }
            InputAction action = row.Action;
            _rebindWasEnabled = action.enabled;
            if (_rebindWasEnabled) action.Disable();

            bool pad = _device == 1;
            InputActionRebindingExtensions.RebindingOperation op = action.PerformInteractiveRebinding(row.BindingIndex)
                .WithControlsExcluding("<Mouse>/position")
                .WithControlsExcluding("<Mouse>/delta")
                .WithControlsExcluding("<Mouse>/scroll")
                .WithControlsExcluding("<Keyboard>/anyKey")
                .WithCancelingThrough(pad ? "<Gamepad>/select" : "<Keyboard>/escape")
                .OnMatchWaitForAnother(RebindWaitForAnother);
            if (pad)
            {
                op.WithControlsHavingToMatchPath("<Gamepad>")
                    .WithControlsExcluding("<Gamepad>/leftStick")
                    .WithControlsExcluding("<Gamepad>/rightStick");
            }
            else op.WithControlsHavingToMatchPath("<Keyboard>").WithControlsHavingToMatchPath("<Mouse>");
            _rebindOp = op.OnComplete(OnRebindComplete).OnCancel(OnRebindCancel).Start();
        }

        private void OnRebindComplete(InputActionRebindingExtensions.RebindingOperation op)
        {
            SaveBindingOverrides();
            FinishRebind();
        }

        private void OnRebindCancel(InputActionRebindingExtensions.RebindingOperation op) => FinishRebind();

        private void FinishRebind()
        {
            ControlRow row = _rebindRow;
            if (_rebindOp != null) { _rebindOp.Dispose(); _rebindOp = null; }
            if (row != null && row.Action != null && _rebindWasEnabled) row.Action.Enable();
            _rebindRow = null;
            _ignoreBackUntilFrame = Time.frameCount + 2; // the Escape that cancelled must not also close the screen
            if (Group != null) Group.interactable = IsOpen;
            if (row != null) PaintRow(row);
            if (row != null) MainMenuUiKit.Select(row.Rebind.gameObject);
        }

        private void CancelRebind()
        {
            _rebindDelay?.Kill();
            _rebindDelay = null;
            if (_rebindOp != null)
            {
                ControlRow row = _rebindRow;
                _rebindOp.Dispose();
                _rebindOp = null;
                if (row != null && row.Action != null && _rebindWasEnabled) row.Action.Enable();
            }
            if (_rebindRow != null) PaintRow(_rebindRow);
            _rebindRow = null;
            if (Group != null) Group.interactable = IsOpen;
        }

        private void ResetBindings()
        {
            InputActionAsset asset = Actions;
            InputActionMap map = asset != null ? asset.FindActionMap(GameplayMapName, false) : null;
            if (map == null) return;
            map.RemoveAllBindingOverrides();
            SaveBindingOverrides();
            RefreshControls();
        }

        private void SaveBindingOverrides()
        {
            InputActionAsset asset = Actions;
            if (asset == null) return;
            PlayerPrefs.SetString(SettingsKeys.InputBindingsPrefs, asset.SaveBindingOverridesAsJson());
            PlayerPrefs.Save();
            if (Services.TryGet(out IInputService input)) input.NotifyBindingsChanged();
        }
    }
}
