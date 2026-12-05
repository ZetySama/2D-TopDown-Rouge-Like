using EmberWick.Roguelite.Core;
using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>Hub NPC line source (GDD 10.4): each Speak raises a <see cref="DialogueLineEvent"/> with the next line, cycling.</summary>
    public sealed class HubNpcDialogue : MonoBehaviour
    {
        [SerializeField] private string _speaker = string.Empty;
        [SerializeField] private Color _speakerColor = Color.white;
        [SerializeField, TextArea] private string[] _lines = new string[0];
        [SerializeField, Min(0f)] private float _hold = 4f;

        private int _next;

        /// <summary>Index of the line the next <see cref="Speak"/> uses (cycles through the array).</summary>
        public int NextIndex => _next;

        public void Speak()
        {
            if (_lines == null || _lines.Length == 0) return;
            string line = _lines[_next % _lines.Length];
            _next = (_next + 1) % _lines.Length;
            EventBus<DialogueLineEvent>.Raise(new DialogueLineEvent
            {
                Speaker = _speaker,
                Text = line,
                SpeakerColor = _speakerColor,
                Hold = _hold
            });
        }
    }
}
