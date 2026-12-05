using EmberWick.Roguelite.Core;
using UnityEngine;

namespace EmberWick.Roguelite.Audio
{
    /// <summary>Listens to Core gameplay events and plays matching sounds. Gameplay-asm events are wired by the Bootstrapper side.</summary>
    public class AudioEventRouter : MonoBehaviour
    {
        [SerializeField, Range(0f, 1f)] private float _lowHealthThreshold = 0.25f;
        [SerializeField, Range(0f, 0.5f)] private float _lowHealthHysteresis = 0.05f;
        [Tooltip("Manifest id of the looping ambience started with the scene (e.g. amb_forest). Empty = none.")]
        [SerializeField] private string _ambienceId = string.Empty;

        private void Start()
        {
            if (!string.IsNullOrEmpty(_ambienceId) && Services.TryGet<IAudioServiceExtended>(out var audio)) audio.PlayNamed(_ambienceId);
        }

        private bool _heartbeatOn;

        private void OnEnable()
        {
            EventBus<DamageAppliedEvent>.Subscribe(OnDamage);
            EventBus<EntityDiedEvent>.Subscribe(OnDied);
            EventBus<AttackPerformedEvent>.Subscribe(OnAttack);
            EventBus<PlayerDashedEvent>.Subscribe(OnDash);
            EventBus<PlayerHealthChangedEvent>.Subscribe(OnHealth);
            EventBus<PlayerDiedEvent>.Subscribe(OnPlayerDied);
        }

        private void OnDisable()
        {
            EventBus<DamageAppliedEvent>.Unsubscribe(OnDamage);
            EventBus<EntityDiedEvent>.Unsubscribe(OnDied);
            EventBus<AttackPerformedEvent>.Unsubscribe(OnAttack);
            EventBus<PlayerDashedEvent>.Unsubscribe(OnDash);
            EventBus<PlayerHealthChangedEvent>.Unsubscribe(OnHealth);
            EventBus<PlayerDiedEvent>.Unsubscribe(OnPlayerDied);
            SetHeartbeat(false);
        }

        private void OnDamage(DamageAppliedEvent e)
        {
            if (!e.Result.Applied) return;
            if (e.TargetTeam == Team.Player) { Play(SfxId.PlayerHurt, e.Position); return; }
            if (e.TargetTeam != Team.Enemy) return;

            if (e.Info.IsCritical) Play(SfxId.HitCrit, e.Position);
            else if (e.Info.IsHeavy) Play(SfxId.SwordHeavyHit, e.Position);
            else
            {
                Play(SfxId.SwordHit, e.Position);
                Play(SfxId.HitFlesh, e.Position);
            }
        }

        private void OnDied(EntityDiedEvent e)
        {
            if (e.Team == Team.Enemy) Play(SfxId.EnemyDeath, e.Position);
        }

        private void OnPlayerDied(PlayerDiedEvent e)
        {
            SetHeartbeat(false);
            Play(SfxId.PlayerDeath, e.Position);
        }

        private void OnAttack(AttackPerformedEvent e)
        {
            if (e.Team == Team.Player)
            {
                int combo = Mathf.Clamp(e.ComboIndex, 0, 2);
                Play(SfxId.SwordSwing1 + combo, e.Position);
            }
            else if (e.Team == Team.Enemy) Play(SfxId.EnemyAttack, e.Position);
        }

        private void OnDash(PlayerDashedEvent e)
        {
            if (Services.TryGet<IAudioService>(out var audio)) audio.PlaySfx(SfxId.Dash);
        }

        private void OnHealth(PlayerHealthChangedEvent e)
        {
            if (e.Max <= 0f) return;
            float ratio = e.Current / e.Max;
            if (e.Current <= 0f) SetHeartbeat(false);
            else if (!_heartbeatOn && ratio < _lowHealthThreshold) SetHeartbeat(true);
            else if (_heartbeatOn && ratio > _lowHealthThreshold + _lowHealthHysteresis) SetHeartbeat(false);
        }

        private void SetHeartbeat(bool on)
        {
            if (_heartbeatOn == on) return;
            _heartbeatOn = on;
            if (!Services.TryGet<IAudioServiceExtended>(out var audio)) return;
            if (on) audio.StartLoop(SfxId.LowHealthHeartbeat); else audio.StopLoop(SfxId.LowHealthHeartbeat);
        }

        private static void Play(SfxId id, Vector3 pos)
        {
            if (Services.TryGet<IAudioService>(out var audio)) audio.PlaySfx(id, pos);
        }
    }
}
