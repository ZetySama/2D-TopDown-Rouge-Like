using System;
using DG.Tweening;
using EmberWick.Roguelite.Core;
using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>
    /// Bridges the boss Health to the UI (BossBarEvent on every change and phase change) and runs the defeat sequence:
    /// slow-mo, big hitstop, shake, death VFX, bar hidden, defeat dialogue, then <see cref="Defeated"/>.
    /// The room reward is left to RoomController (BossHeart reward of the boss room node).
    /// </summary>
    public sealed class BossHealthBridge : MonoBehaviour
    {
        [SerializeField] private BossBrain _brain;
        [SerializeField] private Health _health;
        [SerializeField] private SpriteFlash _flash;
        [SerializeField] private PooledVfx _deathVfx;
        [Tooltip("Colliders switched off on death and back on when a new encounter is prepared.")]
        [SerializeField] private Collider2D[] _collidersToDisable;
        [SerializeField] private Color _deathFlashColor = Color.white;
        [SerializeField, Min(0.01f)] private float _deathFlashSeconds = 0.3f;

        private bool _barVisible;
        private bool _defeated;
        private Tween _endTween;

        /// <summary>Raised after the defeat sequence (including the defeat dialogue) is over.</summary>
        public event Action Defeated;


        private void Awake()
        {
            if (_brain == null) _brain = GetComponent<BossBrain>();
            if (_health == null) _health = GetComponent<Health>();
        }

        private void OnEnable()
        {
            _health.Damaged += OnDamaged;
            _health.Died += OnDied;
            _brain.PhaseChanged += OnPhaseChanged;
        }

        private void OnDisable()
        {
            _health.Damaged -= OnDamaged;
            _health.Died -= OnDied;
            _brain.PhaseChanged -= OnPhaseChanged;
            if (_endTween != null) { _endTween.Kill(); _endTween = null; }
        }

        /// <summary>Re-arms the bridge for a new encounter (colliders back on, bar hidden).</summary>
        public void ResetForEncounter()
        {
            _defeated = false;
            _barVisible = false;
            SetColliders(true);
        }

        public void PublishBar(bool visible)
        {
            _barVisible = visible;
            RaiseBar(visible);
        }

        private void OnDamaged(DamageInfo info, DamageResult result)
        {
            if (_barVisible && result.Applied && !_defeated) RaiseBar(true);
        }

        private void OnPhaseChanged(int phase, int previous)
        {
            if (_barVisible) RaiseBar(true);
        }

        private void RaiseBar(bool visible)
        {
            BossDefinition def = _brain.Definition;
            if (def == null) return;
            EventBus<BossBarEvent>.Raise(new BossBarEvent
            {
                Visible = visible,
                Name = def.DisplayName,
                Current = _health.Current,
                Max = _health.Max,
                Phase = _brain.Phase,
                PhaseThresholds = def.PhaseThresholds
            });
        }

        private void OnDied()
        {
            if (_defeated) return;
            _defeated = true;
            BossDefinition def = _brain.Definition;
            Vector3 position = transform.position;

            _barVisible = false;
            RaiseBar(false);
            SetColliders(false);
            if (_flash != null) _flash.Flash(_deathFlashColor, _deathFlashSeconds);
            BossFx.SpawnVfx(_deathVfx, position);
            BossFx.PlaySfx(SfxId.Explosion, position);
            BossFx.Shake(def.DefeatShake, Vector2.down);
            BossFx.ZoomPunch(def.IntroZoomAmount, def.IntroZoomDuration);
            if (Services.TryGet(out ITimeService time))
            {
                time.RequestHitstop(def.DefeatHitstop);
                time.RequestSlowMotion(def.DefeatSlowMoScale, def.DefeatSlowMoSeconds);
            }

            DialoguePlayer dialogue = _brain.Dialogue;
            DialogueContext ctx = BossEncounterMemory.CreateContext(def.Id);
            DialogueDefinition line = DialogueConditions.Select(def.DefeatDialogues, in ctx);
            if (dialogue != null && line != null) dialogue.Play(line, false, OnDefeatDialogueDone);
            else OnDefeatDialogueDone();
        }

        private void OnDefeatDialogueDone()
        {
            float delay = _brain.Definition.DefeatEndDelay;
            if (_endTween != null) _endTween.Kill();
            _endTween = DOVirtual.DelayedCall(delay, RaiseDefeated, true).SetLink(gameObject);
        }

        private void RaiseDefeated()
        {
            _endTween = null;
            Defeated?.Invoke();
        }

        private void SetColliders(bool enabled)
        {
            if (_collidersToDisable == null) return;
            for (int i = 0; i < _collidersToDisable.Length; i++)
                if (_collidersToDisable[i] != null) _collidersToDisable[i].enabled = enabled;
        }
    }
}
