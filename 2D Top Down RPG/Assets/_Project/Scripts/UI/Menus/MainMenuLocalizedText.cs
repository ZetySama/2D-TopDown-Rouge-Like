using TMPro;
using UnityEngine;

namespace EmberWick.Roguelite.UI
{
    /// <summary>Keeps a TMP label in sync with a <see cref="EmberWick.Roguelite.Core.Loc"/> key and the current language.</summary>
    [RequireComponent(typeof(TMP_Text))]
    public sealed class MainMenuLocalizedText : MonoBehaviour
    {
        [SerializeField] private string _key;

        private TMP_Text _text;

        public string Key => _key;

        private void OnEnable()
        {
            MainMenuLoc.EnsureRegistered();
            MainMenuLoc.Changed += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            MainMenuLoc.Changed -= Refresh;
        }

        /// <summary>Changes the key and refreshes immediately.</summary>
        public void SetKey(string key)
        {
            _key = key;
            Refresh();
        }

        private void Refresh()
        {
            if (_text == null) _text = GetComponent<TMP_Text>();
            if (_text != null && !string.IsNullOrEmpty(_key)) _text.text = EmberWick.Roguelite.Core.Loc.Get(_key);
        }
    }
}
