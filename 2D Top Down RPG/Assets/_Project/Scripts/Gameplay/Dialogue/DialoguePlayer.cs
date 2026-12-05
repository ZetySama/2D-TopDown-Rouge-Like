using System;
using EmberWick.Roguelite.Core;
using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>
    /// Plays a DialogueDefinition line by line: raises DialogueLineEvent for the UI, plays the voice clip on its own
    /// AudioSource (assign the mixer group in the inspector), and raises DialogueClosedEvent at the end.
    /// Runs on unscaled time so slow-mo / hitstop does not stall it. CinematicSkipRequestedEvent ends it early when skippable;
    /// DialogueAdvanceRequestedEvent (key press on a fully shown line) jumps to the next line without waiting for the hold timer.
    /// </summary>
    public sealed class DialoguePlayer : MonoBehaviour
    {
        private const float LinePadding = 0.25f;

        [SerializeField] private AudioSource _voiceSource;
        [Tooltip("Hold used for lines whose Hold is 0 and that have no voice clip.")]
        [SerializeField, Min(0.1f)] private float _fallbackHold = 2.5f;

        private DialogueDefinition _current;
        private Action _onComplete;
        private int _lineIndex;
        private float _timeLeft;
        private bool _playing;
        private bool _skippable;

        public bool IsPlaying => _playing;

        /// <summary>Raised when a line starts (music ducking, portrait animation). Argument: line index.</summary>
        public event Action<DialogueDefinition, int> LineStarted;

        private void OnEnable()
        {
            EventBus<CinematicSkipRequestedEvent>.Subscribe(OnSkipRequested);
            EventBus<DialogueAdvanceRequestedEvent>.Subscribe(OnAdvanceRequested);
        }

        private void OnDisable()
        {
            EventBus<CinematicSkipRequestedEvent>.Unsubscribe(OnSkipRequested);
            EventBus<DialogueAdvanceRequestedEvent>.Unsubscribe(OnAdvanceRequested);
            if (_playing) Finish(false);
        }

        /// <summary>Starts a dialogue. A null / empty definition completes immediately. Replaces a running dialogue.</summary>
        public void Play(DialogueDefinition definition, bool skippable, Action onComplete = null)
        {
            if (_playing) Finish(false);
            _onComplete = onComplete;
            if (definition == null || definition.LineCount == 0) { Complete(); return; }
            _current = definition;
            _skippable = skippable;
            _lineIndex = -1;
            _playing = true;
            NextLine();
        }

        /// <summary>Stops the dialogue without calling the completion callback.</summary>
        public void Stop()
        {
            if (!_playing) return;
            _onComplete = null;
            Finish(true);
        }

        private void Update()
        {
            if (!_playing) return;
            _timeLeft -= Time.unscaledDeltaTime;
            if (_timeLeft <= 0f) NextLine();
        }

        private void NextLine()
        {
            _lineIndex++;
            if (_lineIndex >= _current.LineCount) { Finish(true); return; }

            DialogueLine line = _current.GetLine(_lineIndex);
            float duration = line.Hold > 0f ? line.Hold : _fallbackHold;
            if (line.Voice != null)
            {
                duration = Mathf.Max(line.Hold, line.Voice.length + LinePadding);
                if (_voiceSource != null)
                {
                    _voiceSource.Stop();
                    _voiceSource.clip = line.Voice;
                    _voiceSource.Play();
                }
            }
            _timeLeft = duration;

            EventBus<DialogueLineEvent>.Raise(new DialogueLineEvent
            {
                Speaker = _current.ResolveSpeaker(),
                Text = _current.ResolveText(_lineIndex),
                Portrait = _current.Portrait,
                SpeakerColor = _current.SpeakerColor,
                Hold = duration
            });
            LineStarted?.Invoke(_current, _lineIndex);
        }

        private void OnAdvanceRequested(DialogueAdvanceRequestedEvent evt)
        {
            if (_playing) NextLine();
        }

        private void OnSkipRequested(CinematicSkipRequestedEvent evt)
        {
            if (_playing && _skippable) Finish(true);
        }

        private void Finish(bool invokeCallback)
        {
            _playing = false;
            if (_voiceSource != null && _voiceSource.isPlaying) _voiceSource.Stop();
            _current = null;
            EventBus<DialogueClosedEvent>.Raise(new DialogueClosedEvent());
            if (invokeCallback) Complete();
            else _onComplete = null;
        }

        private void Complete()
        {
            Action callback = _onComplete;
            _onComplete = null;
            callback?.Invoke();
        }
    }
}
