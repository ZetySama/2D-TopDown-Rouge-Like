using System;
using DG.Tweening;
using EmberWick.Roguelite.Core;
using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>
    /// Boss intro cinematic (brief 6.1): input lock, music cut, letterbox, camera on the boss, rise + roar, name card,
    /// intro dialogue, letterbox out, camera back to the player, boss music, boss bar, input unlock, fight start.
    /// Repeat encounters run a shortened version that CinematicSkipRequestedEvent can cut. Driven by DOTween delays
    /// (unscaled time), no coroutines.
    /// </summary>
    public sealed class BossIntroDirector : MonoBehaviour
    {
        private enum Step { Idle, Rise, NameCard, Dialogue, Ending, Done }

        [Tooltip("How far below its resting position the boss visual starts the rise.")]
        [SerializeField, Min(0f)] private float _riseDepth = 2.2f;
        [SerializeField, Min(0f)] private float _punchScale = 0.15f;
        [SerializeField, Min(0.05f)] private float _punchSeconds = 0.4f;
        [Tooltip("Fraction of the rise at which the roar (sfx + shake) fires.")]
        [SerializeField, Range(0.1f, 1f)] private float _roarAt = 0.7f;
        [SerializeField] private Transform _playerFallback;

        private TweenCallback _onWaitDone;
        private BossBrain _boss;
        private BossHealthBridge _bridge;
        private DialoguePlayer _dialogue;
        private BossDefinition _def;
        private DialogueContext _context;
        private Action _onFinished;
        private Action _next;
        private Tween _wait;
        private Sequence _rise;
        private Step _step = Step.Idle;
        private float _scale = 1f;
        private bool _skippable;
        private bool _inputLocked;
        private Vector3 _visualBasePosition;
        private Vector3 _visualBaseScale;

        public bool IsRunning => _step != Step.Idle && _step != Step.Done;

        private void Awake() => _onWaitDone = OnWaitDone;

        private void OnEnable() => EventBus<CinematicSkipRequestedEvent>.Subscribe(OnSkipRequested);

        private void OnDisable()
        {
            EventBus<CinematicSkipRequestedEvent>.Unsubscribe(OnSkipRequested);
            KillTweens();
            if (_inputLocked) SetInput(true);
            _step = Step.Idle;
        }

        /// <summary>Starts the intro. <paramref name="context"/> decides first / repeat variant and the dialogue.</summary>
        public void Run(BossBrain boss, BossHealthBridge bridge, DialoguePlayer dialogue, in DialogueContext context, Action onFinished)
        {
            _boss = boss;
            _bridge = bridge;
            _dialogue = dialogue;
            _def = boss.Definition;
            _context = context;
            _onFinished = onFinished;
            bool repeat = context.PreviousEncounters > 0;
            _skippable = repeat;
            _scale = repeat ? _def.RepeatIntroScale : 1f;

            _step = Step.Rise;
            SetInput(false);
            if (Services.TryGet(out IAudioService audio)) audio.StopMusic();
            EventBus<LetterboxEvent>.Raise(new LetterboxEvent { Visible = true, Duration = _def.LetterboxDuration * _scale });
            if (Services.TryGet(out ICameraFxService camera))
            {
                camera.SetFollowTarget(boss.transform);
                camera.ZoomPunch(_def.IntroZoomAmount, _def.IntroZoomDuration * _scale);
            }
            float rise = _def.IntroRiseDuration * _scale;
            StartRise(rise);
            Wait(rise + _punchSeconds, StepNameCard);
        }

        private void StartRise(float seconds)
        {
            SpriteRenderer sprite = _boss.Sprite;
            if (sprite == null) return;
            Transform visual = sprite.transform;
            _visualBasePosition = visual.localPosition;
            _visualBaseScale = visual.localScale;
            visual.localPosition = _visualBasePosition + Vector3.down * _riseDepth;
            Color color = sprite.color;
            color.a = 0f;
            sprite.color = color;

            _rise = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
            _rise.Append(visual.DOLocalMove(_visualBasePosition, Mathf.Max(0.01f, seconds)).SetEase(Ease.OutCubic));
            _rise.Join(sprite.DOFade(1f, seconds * 0.5f));
            _rise.InsertCallback(seconds * _roarAt, Roar);
            _rise.Append(visual.DOPunchScale(_visualBaseScale * _punchScale, _punchSeconds, 8, 0.8f));
            _rise.OnComplete(FinishRiseVisuals);
        }

        private void Roar()
        {
            BossFx.PlaySfx(SfxId.Explosion, _boss.transform.position);
            BossFx.Shake(_def.IntroRoarShake, Vector2.down);
        }

        private void FinishRiseVisuals()
        {
            SpriteRenderer sprite = _boss.Sprite;
            if (sprite == null) return;
            Transform visual = sprite.transform;
            visual.localPosition = _visualBasePosition;
            visual.localScale = _visualBaseScale;
            Color color = sprite.color;
            color.a = 1f;
            sprite.color = color;
        }

        private void StepNameCard()
        {
            if (_step != Step.Rise) return;
            _step = Step.NameCard;
            EventBus<BossNameCardEvent>.Raise(new BossNameCardEvent { Name = _def.DisplayName, Title = _def.Title });
            BossFx.Shake(_def.IntroRoarShake * 0.5f, Vector2.down);
            Wait(_def.IntroNameCardHold * _scale, StepDialogue);
        }

        private void StepDialogue()
        {
            if (_step != Step.NameCard) return;
            _step = Step.Dialogue;
            DialogueDefinition dialogue = DialogueConditions.Select(_def.IntroDialogues, in _context);
            if (_dialogue == null || dialogue == null) { StepEnd(); return; }
            _dialogue.Play(dialogue, _skippable, OnDialogueDone);
        }

        private void OnDialogueDone()
        {
            if (_step == Step.Dialogue) StepEnd();
        }

        private void StepEnd()
        {
            if (_step == Step.Ending || _step == Step.Done || _step == Step.Idle) return;
            _step = Step.Ending;
            KillTweens();
            FinishRiseVisuals();
            EventBus<LetterboxEvent>.Raise(new LetterboxEvent { Visible = false, Duration = _def.LetterboxDuration * _scale });
            if (Services.TryGet(out ICameraFxService camera))
            {
                Transform player = ResolvePlayer();
                if (player != null) camera.SetFollowTarget(player);
            }
            Wait(_def.IntroEndDelay * _scale, StepFinish);
        }

        private void StepFinish()
        {
            if (_step != Step.Ending) return;
            _step = Step.Done;
            if (Services.TryGet(out IAudioService audio)) audio.PlayMusic(_def.Music);
            _bridge.PublishBar(true);
            SetInput(true);
            _boss.BeginFight();
            Action finished = _onFinished;
            _onFinished = null;
            finished?.Invoke();
        }

        private void OnSkipRequested(CinematicSkipRequestedEvent evt)
        {
            if (!_skippable || _step == Step.Idle || _step == Step.Ending || _step == Step.Done) return;
            if (_dialogue != null && _step == Step.Dialogue) _dialogue.Stop();
            StepEnd();
        }

        private Transform ResolvePlayer()
        {
            if (Services.TryGet(out IPlayerTarget provider) && provider.Player != null) return provider.Player;
            return _playerFallback;
        }

        private void Wait(float seconds, Action next)
        {
            _next = next;
            if (_wait != null) { _wait.Kill(); _wait = null; }
            if (seconds <= 0f) { OnWaitDone(); return; }
            _wait = DOVirtual.DelayedCall(seconds, _onWaitDone, true).SetLink(gameObject);
        }

        private void OnWaitDone()
        {
            _wait = null;
            Action next = _next;
            _next = null;
            next?.Invoke();
        }

        private void KillTweens()
        {
            if (_wait != null) { _wait.Kill(); _wait = null; }
            if (_rise != null) { _rise.Kill(); _rise = null; }
        }

        private void SetInput(bool enabled)
        {
            _inputLocked = !enabled;
            if (Services.TryGet(out IInputService input)) input.SetGameplayEnabled(enabled);
        }
    }
}
