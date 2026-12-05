using System.Collections.Generic;
using EmberWick.Roguelite.Core;
using EmberWick.Roguelite.Gameplay;
using EmberWick.Roguelite.UI;
using UnityEngine;

namespace EmberWick.Roguelite.Composition
{
    /// <summary>
    /// Connects <see cref="AltarScreenView"/> to <see cref="IMetaProgressionService"/>: builds the rows, buys tiers on
    /// request and pauses player input while the screen is open. Call <see cref="Open"/> from a hub interactable.
    /// </summary>
    public sealed class AltarPresenter : MonoBehaviour
    {
        [SerializeField] private AltarScreenView _view;

        private readonly List<AltarEntryData> _rows = new List<AltarEntryData>();
        private AltarEntryData[] _array = new AltarEntryData[0];
        private IMetaProgressionService _meta;
        private IInputService _input;
        private bool _open;

        private void OnEnable()
        {
            if (_view == null) return;
            _view.PurchaseRequested += OnPurchase;
            _view.BackRequested += Close;
        }

        private void OnDisable()
        {
            if (_view != null)
            {
                _view.PurchaseRequested -= OnPurchase;
                _view.BackRequested -= Close;
            }
            if (_open) SetGameplayInput(true);
            _open = false;
        }

        /// <summary>Shows the altar with fresh rows and balances.</summary>
        public void Open()
        {
            if (_view == null || _open) return;
            if (!Services.TryGet(out _meta)) { Debug.LogWarning("[AltarPresenter] Meta service missing (start from the Boot scene)."); return; }
            _open = true;
            SetGameplayInput(false);
            Refresh();
            _view.Show();
        }

        /// <summary>Hides the altar and gives input back to the player.</summary>
        public void Close()
        {
            if (!_open) return;
            _open = false;
            _view.Hide();
            SetGameplayInput(true);
        }

        private void OnPurchase(string id)
        {
            if (_meta == null) return;
            AltarUpgradeDefinition def = AltarEntryBuilder.Find(_meta.AltarDefinitions, id);
            if (def != null) _meta.TryUpgradeAltar(def);
            Refresh();
        }

        private void Refresh()
        {
            AltarEntryBuilder.BuildAll(_meta.AltarDefinitions, _meta, _rows);
            if (_array.Length != _rows.Count) _array = new AltarEntryData[_rows.Count];
            _rows.CopyTo(_array);
            _view.SetEntries(_array);
            _view.SetBalances(_meta.GetBalance(Currency.EmberShards), _meta.GetBalance(Currency.BossHearts));
        }

        private void SetGameplayInput(bool enabled)
        {
            if (_input == null) Services.TryGet(out _input);
            if (_input == null) return;
            _input.SetGameplayEnabled(enabled);
            _input.SetModalOpen(!enabled);
        }
    }
}
