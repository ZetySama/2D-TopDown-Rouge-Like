using System;
using System.Collections.Generic;
using EmberWick.Roguelite.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace EmberWick.Roguelite.UI
{
    /// <summary>
    /// Save slot screen: scrollable list of slots, new game (name entry), continue, rename and delete (type "SİL").
    /// Talks to <see cref="ISaveService"/> only; navigation leaves through NavigationRequestEvent.
    /// </summary>
    public sealed class SlotSelectView : MainMenuScreenBase
    {
        [Serializable]
        private sealed class WeaponIcon
        {
            [SerializeField] private string _id;
            [SerializeField] private Sprite _sprite;
            public string Id => _id;
            public Sprite Sprite => _sprite;
        }

        private enum Modal { None, Action, Name, Delete }
        private enum NameMode { NewGame, Rename }

        [SerializeField] private int _maxRows = 10;
        [SerializeField] private int _iconsPerRow = 5;
        [SerializeField] private Vector2 _rowSize = new Vector2(400f, 34f);
        [SerializeField] private List<WeaponIcon> _weaponIcons = new List<WeaponIcon>();

        [SerializeField] private SlotRowView[] _rows = new SlotRowView[0];
        [SerializeField] private CanvasGroup _listGroup;
        [SerializeField] private ScrollRect _scroll;
        [SerializeField] private TMP_Text _warning;
        [SerializeField] private Button _back;

        [SerializeField] private GameObject _modalRoot;
        [SerializeField] private GameObject _actionPanel;
        [SerializeField] private TMP_Text _actionTitle;
        [SerializeField] private Button _actionContinue;
        [SerializeField] private Button _actionRename;
        [SerializeField] private Button _actionDelete;
        [SerializeField] private Button _actionClose;

        [SerializeField] private GameObject _namePanel;
        [SerializeField] private TMP_Text _nameTitle;
        [SerializeField] private TMP_InputField _nameInput;
        [SerializeField] private TMP_Text _nameError;
        [SerializeField] private Button _nameConfirm;
        [SerializeField] private Button _nameCancel;

        [SerializeField] private GameObject _deletePanel;
        [SerializeField] private TMP_Text _deleteSlotLabel;
        [SerializeField] private TMP_InputField _deleteInput;
        [SerializeField] private Button _deleteConfirm;
        [SerializeField] private Button _deleteCancel;

        private const float DeleteHoldSeconds = 1.0f;

        private readonly Dictionary<string, Sprite> _iconMap = new Dictionary<string, Sprite>();
        private Func<string, Sprite> _resolver;
        private ISaveService _save;
        private Modal _modal;
        private NameMode _nameMode;
        private int _targetSlot;
        private int _lastRowFocus;
        private SlotSummary _targetSummary;
        private TMP_Text _deleteConfirmLabel;
        private float _deleteHoldTimer;
        private int _deleteHoldShownPercent = -1;
        private int _ignoreBackUntilFrame = -1;

        // ---- Build ----------------------------------------------------------------------

        protected override void BuildContent()
        {
            Transform root = transform;
            Image dim = MainMenuUiKit.NewImage(root, "Dim", Theme.Pixel, new Color(0.04f, 0.03f, 0.06f, 0.9f), false, true);
            MainMenuUiKit.Stretch(dim.rectTransform, 0f);

            TextMeshProUGUI title = MainMenuUiKit.NewText(root, "Title", Theme, "slot.title", 16f, MainMenuUiKit.Ember, TextAlignmentOptions.Center);
            title.rectTransform.anchorMin = title.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            title.rectTransform.pivot = new Vector2(0.5f, 1f);
            title.rectTransform.sizeDelta = new Vector2(300f, 22f);
            title.rectTransform.anchoredPosition = new Vector2(0f, -10f);

            RectTransform listRoot = MainMenuUiKit.Center("List", root, new Vector2(_rowSize.x + 14f, 196f), new Vector2(0f, -4f));
            _listGroup = listRoot.gameObject.AddComponent<CanvasGroup>();
            _scroll = MainMenuUiKit.NewScroll(listRoot, "Scroll", out RectTransform content, 4f, 2);
            MainMenuUiKit.Stretch((RectTransform)_scroll.transform, 0f);
            _rows = new SlotRowView[_maxRows];
            for (int i = 0; i < _maxRows; i++) _rows[i] = SlotRowView.Create(content, Theme, _rowSize, _iconsPerRow);

            _warning = MainMenuUiKit.NewText(root, "Warning", Theme, "slot.no_service", 10f, MainMenuUiKit.Danger, TextAlignmentOptions.Center);
            _warning.rectTransform.anchorMin = _warning.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            _warning.rectTransform.sizeDelta = new Vector2(300f, 16f);
            _warning.gameObject.SetActive(false);

            _back = MainMenuUiKit.NewButton(root, "Back", Theme, "menu.back", new Vector2(90f, 16f));
            var backRt = (RectTransform)_back.transform;
            backRt.anchorMin = backRt.anchorMax = new Vector2(0.5f, 0f);
            backRt.pivot = new Vector2(0.5f, 0f);
            backRt.anchoredPosition = new Vector2(0f, 6f);

            BuildModals(root);
        }

        private void BuildModals(Transform root)
        {
            RectTransform modal = MainMenuUiKit.Stretch("Modal", root);
            Image dim = modal.gameObject.AddComponent<Image>();
            dim.color = new Color(0f, 0f, 0f, 0.7f);
            dim.raycastTarget = true;
            _modalRoot = modal.gameObject;

            // Action panel
            RectTransform action = BuildPanel(modal, "ActionPanel", new Vector2(176f, 136f));
            _actionPanel = action.gameObject;
            _actionTitle = MainMenuUiKit.NewText(action, "Title", Theme, null, 10f, MainMenuUiKit.Ember, TextAlignmentOptions.Center);
            _actionTitle.rectTransform.sizeDelta = new Vector2(0f, 14f);
            MainMenuUiKit.SetLayoutSize(_actionTitle.gameObject, 150f, 14f);
            _actionContinue = MainMenuUiKit.NewButton(action, "Continue", Theme, "slot.continue", new Vector2(150f, 18f));
            _actionRename = MainMenuUiKit.NewButton(action, "Rename", Theme, "slot.rename", new Vector2(150f, 18f));
            _actionDelete = MainMenuUiKit.NewButton(action, "Delete", Theme, "slot.delete", new Vector2(150f, 18f));
            _actionClose = MainMenuUiKit.NewButton(action, "Close", Theme, "menu.back", new Vector2(150f, 18f));

            // Name panel
            RectTransform name = BuildPanel(modal, "NamePanel", new Vector2(190f, 104f));
            _namePanel = name.gameObject;
            _nameTitle = MainMenuUiKit.NewText(name, "Title", Theme, "slot.new_title", 10f, MainMenuUiKit.Ember, TextAlignmentOptions.Center);
            MainMenuUiKit.SetLayoutSize(_nameTitle.gameObject, 160f, 14f);
            TextMeshProUGUI prompt = MainMenuUiKit.NewText(name, "Prompt", Theme, "slot.name_prompt", 7f, MainMenuUiKit.Muted, TextAlignmentOptions.Center);
            MainMenuUiKit.SetLayoutSize(prompt.gameObject, 160f, 10f);
            _nameInput = MainMenuUiKit.NewInputField(name, "Input", Theme, "slot.name_placeholder", SlotSelectLogic.NameMaxLength, new Vector2(160f, 18f));
            _nameError = MainMenuUiKit.NewText(name, "Error", Theme, "slot.name_invalid", 6.5f, MainMenuUiKit.Danger, TextAlignmentOptions.Center);
            MainMenuUiKit.SetLayoutSize(_nameError.gameObject, 160f, 9f);
            RectTransform nameButtons = MainMenuUiKit.NewRect("Buttons", name);
            MainMenuUiKit.AddHorizontal(nameButtons.gameObject, 6f, 0, TextAnchor.MiddleCenter);
            MainMenuUiKit.SetLayoutSize(nameButtons.gameObject, 160f, 18f);
            _nameConfirm = MainMenuUiKit.NewButton(nameButtons, "Confirm", Theme, "menu.confirm", new Vector2(77f, 18f), 8f);
            _nameCancel = MainMenuUiKit.NewButton(nameButtons, "Cancel", Theme, "menu.cancel", new Vector2(77f, 18f), 8f);

            // Delete panel
            RectTransform del = BuildPanel(modal, "DeletePanel", new Vector2(210f, 120f));
            _deletePanel = del.gameObject;
            TextMeshProUGUI delTitle = MainMenuUiKit.NewText(del, "Title", Theme, "slot.delete_title", 10f, MainMenuUiKit.Danger, TextAlignmentOptions.Center);
            MainMenuUiKit.SetLayoutSize(delTitle.gameObject, 180f, 14f);
            _deleteSlotLabel = MainMenuUiKit.NewText(del, "Slot", Theme, null, 8f, MainMenuUiKit.TextCol, TextAlignmentOptions.Center);
            MainMenuUiKit.SetLayoutSize(_deleteSlotLabel.gameObject, 180f, 10f);
            TextMeshProUGUI delPrompt = MainMenuUiKit.NewText(del, "Prompt", Theme, "slot.delete_prompt", 7f, MainMenuUiKit.Muted, TextAlignmentOptions.Center);
            delPrompt.textWrappingMode = TextWrappingModes.Normal;
            MainMenuUiKit.SetLayoutSize(delPrompt.gameObject, 190f, 20f);
            _deleteInput = MainMenuUiKit.NewInputField(del, "Input", Theme, "slot.delete_placeholder", 8, new Vector2(100f, 18f));
            RectTransform delButtons = MainMenuUiKit.NewRect("Buttons", del);
            MainMenuUiKit.AddHorizontal(delButtons.gameObject, 6f, 0, TextAnchor.MiddleCenter);
            MainMenuUiKit.SetLayoutSize(delButtons.gameObject, 180f, 18f);
            _deleteConfirm = MainMenuUiKit.NewButton(delButtons, "Confirm", Theme, "slot.delete", new Vector2(87f, 18f), 8f);
            _deleteCancel = MainMenuUiKit.NewButton(delButtons, "Cancel", Theme, "menu.cancel", new Vector2(87f, 18f), 8f);

            _actionPanel.SetActive(false);
            _namePanel.SetActive(false);
            _deletePanel.SetActive(false);
            _modalRoot.SetActive(false);
        }

        private RectTransform BuildPanel(Transform parent, string name, Vector2 size)
        {
            Image panel = MainMenuUiKit.NewPanel(parent, name, Theme, Color.white);
            var rt = panel.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            MainMenuUiKit.AddVertical(panel.gameObject, 4f, 8, TextAnchor.MiddleCenter, false);
            return rt;
        }

        // ---- Wiring ---------------------------------------------------------------------

        protected override void OnWire()
        {
            _iconMap.Clear();
            for (int i = 0; i < _weaponIcons.Count; i++)
                if (_weaponIcons[i] != null && !string.IsNullOrEmpty(_weaponIcons[i].Id)) _iconMap[_weaponIcons[i].Id] = _weaponIcons[i].Sprite;
            _resolver = ResolveIcon;

            for (int i = 0; i < _rows.Length; i++)
            {
                int index = i;
                _rows[i].Button.onClick.AddListener(() => OnRowClicked(index));
            }
            _back.onClick.AddListener(RaiseBack);
            _actionContinue.onClick.AddListener(OnContinue);
            _actionRename.onClick.AddListener(OnRenameClicked);
            _actionDelete.onClick.AddListener(OnDeleteClicked);
            _actionClose.onClick.AddListener(CloseModal);
            _nameConfirm.onClick.AddListener(OnNameConfirm);
            _nameCancel.onClick.AddListener(CloseModal);
            _nameInput.onSubmit.AddListener(OnNameSubmit);
            _nameInput.onValueChanged.AddListener(OnNameChanged);
            _deleteConfirm.onClick.AddListener(OnDeleteConfirm);
            _deleteCancel.onClick.AddListener(CloseModal);
            _deleteInput.onValueChanged.AddListener(OnDeleteInputChanged);
            _deleteInput.onSubmit.AddListener(OnDeleteSubmit);
            _deleteConfirmLabel = _deleteConfirm != null ? _deleteConfirm.GetComponentInChildren<TMP_Text>() : null;
        }

        protected override void OnUnwire()
        {
            UnsubscribeSave();
            for (int i = 0; i < _rows.Length; i++)
                if (_rows[i] != null) _rows[i].Button.onClick.RemoveAllListeners();
            if (_back != null) _back.onClick.RemoveListener(RaiseBack);
            if (_actionContinue != null) _actionContinue.onClick.RemoveListener(OnContinue);
            if (_actionRename != null) _actionRename.onClick.RemoveListener(OnRenameClicked);
            if (_actionDelete != null) _actionDelete.onClick.RemoveListener(OnDeleteClicked);
            if (_actionClose != null) _actionClose.onClick.RemoveListener(CloseModal);
            if (_nameConfirm != null) _nameConfirm.onClick.RemoveListener(OnNameConfirm);
            if (_nameCancel != null) _nameCancel.onClick.RemoveListener(CloseModal);
            if (_nameInput != null) { _nameInput.onSubmit.RemoveListener(OnNameSubmit); _nameInput.onValueChanged.RemoveListener(OnNameChanged); }
            if (_deleteConfirm != null) _deleteConfirm.onClick.RemoveListener(OnDeleteConfirm);
            if (_deleteCancel != null) _deleteCancel.onClick.RemoveListener(CloseModal);
            if (_deleteInput != null) { _deleteInput.onValueChanged.RemoveListener(OnDeleteInputChanged); _deleteInput.onSubmit.RemoveListener(OnDeleteSubmit); }
        }

        private Sprite ResolveIcon(string id) => _iconMap.TryGetValue(id, out Sprite s) ? s : null;

        // ---- Show / refresh -------------------------------------------------------------

        protected override void OnShown()
        {
            UnsubscribeSave();
            Services.TryGet(out _save);
            if (_save != null) _save.SlotChanged += OnSlotChanged;
            _modal = Modal.None;
            _modalRoot.SetActive(false);
            _listGroup.interactable = true;
            _lastRowFocus = 0;
            Refresh();
        }

        protected override void OnHiding()
        {
            UnsubscribeSave();
            CloseModalImmediate();
        }

        private void UnsubscribeSave()
        {
            if (_save != null) _save.SlotChanged -= OnSlotChanged;
            _save = null;
        }

        private void OnSlotChanged(int slot) => Refresh();

        protected override GameObject FirstSelected()
        {
            switch (_modal)
            {
                case Modal.Action: return _actionContinue != null ? _actionContinue.gameObject : null;
                case Modal.Name: return IsGamepadActive() ? _nameConfirm.gameObject : _nameInput.gameObject;
                case Modal.Delete: return IsGamepadActive() ? _deleteCancel.gameObject : _deleteInput.gameObject;
            }
            if (_save == null || _rows.Length == 0 || ActiveRowCount() == 0) return _back.gameObject;
            return _rows[Mathf.Clamp(_lastRowFocus, 0, ActiveRowCount() - 1)].gameObject;
        }

        protected override void Update()
        {
            base.Update();
            if (!IsOpen || _modal == Modal.None) return;

            Gamepad pad = Gamepad.current;
            bool inputFocused = (_nameInput != null && _nameInput.isFocused) || (_deleteInput != null && _deleteInput.isFocused);
            if (inputFocused && pad != null && pad.buttonEast.wasPressedThisFrame)
            {
                _ignoreBackUntilFrame = Time.frameCount + 1;
                CloseModal();
                return;
            }

            if (_modal == Modal.Delete && IsGamepadActive() && !SlotSelectLogic.IsDeleteConfirmed(_deleteInput.text))
                UpdateGamepadDeleteHold(pad);
        }

        private void UpdateGamepadDeleteHold(Gamepad pad)
        {
            EventSystem es = EventSystem.current;
            bool holding = pad != null && pad.buttonSouth.isPressed
                           && es != null && _deleteConfirm != null
                           && es.currentSelectedGameObject == _deleteConfirm.gameObject;
            if (!holding)
            {
                if (_deleteHoldTimer > 0f || _deleteHoldShownPercent >= 0) ResetDeleteHoldLabel();
                return;
            }

            _deleteHoldTimer += Time.unscaledDeltaTime;
            int pct = Mathf.Clamp(Mathf.RoundToInt((_deleteHoldTimer / DeleteHoldSeconds) * 100f), 0, 100);
            if (pct != _deleteHoldShownPercent && _deleteConfirmLabel != null)
            {
                _deleteHoldShownPercent = pct;
                _deleteConfirmLabel.text = Loc.Get("slot.delete") + " %" + pct;
            }
            if (_deleteHoldTimer >= DeleteHoldSeconds) ExecuteDelete();
        }

        private void ResetDeleteHoldLabel()
        {
            _deleteHoldTimer = 0f;
            _deleteHoldShownPercent = -1;
            if (_deleteConfirmLabel != null) _deleteConfirmLabel.text = Loc.Get("slot.delete");
        }

        private int ActiveRowCount() => _save == null ? 0 : Mathf.Min(_save.SlotCount, _rows.Length);

        private void Refresh()
        {
            int count = ActiveRowCount();
            _warning.gameObject.SetActive(_save == null);
            for (int i = 0; i < _rows.Length; i++)
            {
                bool on = i < count;
                _rows[i].gameObject.SetActive(on);
                if (!on) continue;
                SlotSummary summary = _save.GetSummary(i);
                _rows[i].Bind(i, in summary, _resolver);
            }
        }

        // ---- Row / action flow ----------------------------------------------------------

        private void OnRowClicked(int index)
        {
            if (_save == null || _modal != Modal.None) return;
            _lastRowFocus = index;
            _targetSlot = index;
            _targetSummary = _save.GetSummary(index);
            if (_targetSummary.IsEmpty) OpenName(NameMode.NewGame, string.Empty);
            else OpenAction();
        }

        private void OpenAction()
        {
            _actionTitle.text = string.IsNullOrEmpty(_targetSummary.ProfileName) ? SlotSelectLogic.FormatSlotNumber(_targetSlot) : _targetSummary.ProfileName;
            ShowModal(Modal.Action, _actionContinue.gameObject);
        }

        private void OpenName(NameMode mode, string preset)
        {
            _nameMode = mode;
            _nameTitle.GetComponent<MainMenuLocalizedText>().SetKey(mode == NameMode.NewGame ? "slot.new_title" : "slot.rename_title");
            bool pad = IsGamepadActive();
            if (mode == NameMode.NewGame && string.IsNullOrEmpty(preset) && pad)
                preset = SlotSelectLogic.DefaultProfileName(_targetSlot, Loc.Get("slot.default_name_fmt"));
            _nameInput.SetTextWithoutNotify(preset);
            _nameError.gameObject.SetActive(false);
            if (pad)
            {
                ShowModal(Modal.Name, _nameConfirm.gameObject);
            }
            else
            {
                ShowModal(Modal.Name, _nameInput.gameObject);
                _nameInput.ActivateInputField();
            }
        }

        private void OpenDelete()
        {
            _deleteSlotLabel.text = string.IsNullOrEmpty(_targetSummary.ProfileName) ? SlotSelectLogic.FormatSlotNumber(_targetSlot) : _targetSummary.ProfileName;
            _deleteInput.SetTextWithoutNotify(string.Empty);
            ResetDeleteHoldLabel();
            bool pad = IsGamepadActive();
            _deleteConfirm.interactable = pad;
            if (pad)
            {
                ShowModal(Modal.Delete, _deleteCancel.gameObject);
            }
            else
            {
                ShowModal(Modal.Delete, _deleteInput.gameObject);
                _deleteInput.ActivateInputField();
            }
        }

        private void ShowModal(Modal modal, GameObject focus)
        {
            _modal = modal;
            _modalRoot.SetActive(true);
            _actionPanel.SetActive(modal == Modal.Action);
            _namePanel.SetActive(modal == Modal.Name);
            _deletePanel.SetActive(modal == Modal.Delete);
            _listGroup.interactable = false;
            _back.interactable = false;
            MainMenuUiKit.Select(focus);
        }

        private void CloseModal()
        {
            if (_modal == Modal.None) return;
            MainMenuUiKit.PlaySfx(SfxId.UiBack);
            CloseModalImmediate();
            if (IsOpen) MainMenuUiKit.Select(FirstSelected());
        }

        private void CloseModalImmediate()
        {
            _modal = Modal.None;
            ResetDeleteHoldLabel();
            _modalRoot.SetActive(false);
            _listGroup.interactable = true;
            _back.interactable = true;
        }

        protected override void HandleBack()
        {
            if (Time.frameCount <= _ignoreBackUntilFrame) return;
            if (_modal != Modal.None) CloseModal();
            else RaiseBack();
        }

        // ---- Actions --------------------------------------------------------------------

        private void OnContinue()
        {
            if (_save == null) return;
            if (!_save.LoadSlot(_targetSlot)) { Fail(); return; }
            MainMenuUiKit.PlaySfx(SfxId.UiSave);
            GameStateId target = _targetSummary.HasSuspendedRun ? GameStateId.RoomLoading : GameStateId.Hub;
            EventBus<NavigationRequestEvent>.Raise(new NavigationRequestEvent { Target = target });
        }

        private void OnRenameClicked() => OpenName(NameMode.Rename, _targetSummary.ProfileName);

        private void OnDeleteClicked() => OpenDelete();

        private void OnNameChanged(string value) => _nameError.gameObject.SetActive(false);

        private void OnNameSubmit(string value) => OnNameConfirm();

        private void OnNameConfirm()
        {
            if (_save == null || _modal != Modal.Name) return;
            if (!SlotSelectLogic.TryNormalizeName(_nameInput.text, out string name))
            {
                _nameError.gameObject.SetActive(true);
                MainMenuUiKit.PlaySfx(SfxId.UiError);
                return;
            }

            if (_nameMode == NameMode.Rename)
            {
                if (!_save.RenameSlot(_targetSlot, name)) { Fail(); return; }
                CloseModal();
                Refresh();
                return;
            }

            if (!_save.CreateSlot(_targetSlot, name)) { Fail(); return; }
            if (_save.ActiveSlot != _targetSlot) _save.LoadSlot(_targetSlot);
            MainMenuUiKit.PlaySfx(SfxId.UiSave);
            EventBus<NavigationRequestEvent>.Raise(new NavigationRequestEvent { Target = GameStateId.Hub });
        }

        private void OnDeleteInputChanged(string value) => _deleteConfirm.interactable = IsGamepadActive() || SlotSelectLogic.IsDeleteConfirmed(value);

        private void OnDeleteSubmit(string value) => OnDeleteConfirm();

        private void OnDeleteConfirm()
        {
            if (_save == null || _modal != Modal.Delete) return;
            if (!SlotSelectLogic.IsDeleteConfirmed(_deleteInput.text))
            {
                // On gamepad, deletion requires holding the button (UpdateGamepadDeleteHold); a quick tap is ignored safely.
                if (!IsGamepadActive()) MainMenuUiKit.PlaySfx(SfxId.UiError);
                return;
            }
            ExecuteDelete();
        }

        private void ExecuteDelete()
        {
            if (_save == null || _modal != Modal.Delete) return;
            ResetDeleteHoldLabel();
            if (!_save.DeleteSlot(_targetSlot)) { Fail(); return; }
            CloseModal();
            Refresh();
            if (IsOpen) MainMenuUiKit.Select(FirstSelected());
        }

        private void Fail()
        {
            MainMenuUiKit.PlaySfx(SfxId.UiError);
            Debug.LogWarning("[SlotSelectView] " + Loc.Get("slot.failed"));
        }
    }
}
