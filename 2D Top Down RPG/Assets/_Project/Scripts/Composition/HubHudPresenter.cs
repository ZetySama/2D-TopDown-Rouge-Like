using EmberWick.Roguelite.Core;
using EmberWick.Roguelite.Gameplay;
using EmberWick.Roguelite.UI;
using UnityEngine;

namespace EmberWick.Roguelite.Composition
{
    /// <summary>Seeds <see cref="HubHudView"/> with the slot's balances; later changes arrive through CurrencyChangedEvent.</summary>
    public sealed class HubHudPresenter : MonoBehaviour
    {
        [SerializeField] private HubHudView _view;

        private void Start()
        {
            if (_view == null || !Services.TryGet(out IMetaProgressionService meta)) return;
            _view.SetValue(Currency.EmberShards, meta.GetBalance(Currency.EmberShards));
            _view.SetValue(Currency.BossHearts, meta.GetBalance(Currency.BossHearts));
        }
    }
}
