using EmberWick.Roguelite.Core;
using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>
    /// Hub NPC conversation (GDD 10.4). Speak starts the conversation at the first line; each further line is shown when the dialogue
    /// box raises <see cref="DialogueAdvanceRequestedEvent"/> (line complete + key press). After the last line, or on
    /// <see cref="CinematicSkipRequestedEvent"/> (Esc, at any moment), it raises <see cref="DialogueClosedEvent"/>.
    /// Lines carry <see cref="DialogueLineEvent.LocksInput"/>, so the dialogue box freezes player input while the box is open.
    /// </summary>
    public sealed class HubNpcDialogue : MonoBehaviour
    {
        [SerializeField] private string _speaker = string.Empty;
        [SerializeField] private Color _speakerColor = Color.white;
        [SerializeField] private Sprite _portrait;
        [SerializeField, TextArea] private string[] _lines = new string[0];

        private int _index;
        private bool _active;

        /// <summary>True while this NPC's conversation is open.</summary>
        public bool IsActive => _active;

        /// <summary>Index of the line currently shown (valid while <see cref="IsActive"/>).</summary>
        public int LineIndex => _index;

        private void OnEnable()
        {
            EventBus<DialogueAdvanceRequestedEvent>.Subscribe(OnAdvance);
            EventBus<CinematicSkipRequestedEvent>.Subscribe(OnSkip);
        }

        private void OnDisable()
        {
            EventBus<DialogueAdvanceRequestedEvent>.Unsubscribe(OnAdvance);
            EventBus<CinematicSkipRequestedEvent>.Unsubscribe(OnSkip);
            if (_active) End();
        }

        /// <summary>Starts the conversation (no-op when already talking or there are no lines).</summary>
        public void Speak()
        {
            if (_active || _lines == null || _lines.Length == 0) return;
            _active = true;
            _index = 0;
            ShowLine();
        }

        private void OnAdvance(DialogueAdvanceRequestedEvent evt)
        {
            if (!_active) return;
            _index++;
            if (_index >= _lines.Length) End();
            else ShowLine();
        }

        private void OnSkip(CinematicSkipRequestedEvent evt)
        {
            if (_active) End();
        }

        private void ShowLine()
        {
            EventBus<DialogueLineEvent>.Raise(new DialogueLineEvent
            {
                Speaker = _speaker,
                Text = _lines[_index],
                Portrait = _portrait,
                SpeakerColor = _speakerColor,
                Hold = -1f,
                LocksInput = true
            });
        }

        private void End()
        {
            _active = false;
            EventBus<DialogueClosedEvent>.Raise(new DialogueClosedEvent());
        }
    }
}
