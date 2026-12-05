using System.Collections.Generic;
using EmberWick.Roguelite.Core;
using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>
    /// Run-scene bridge to the meta layer: applies altar modifiers and start bonuses to the player, starts a new run or restores
    /// the slot's suspended run, grants the Extra Life revive and autosaves the run after each cleared room (after its reward
    /// was taken, before a door is chosen). Place on the Run scene next to RunDirector (set RunDirector.StartOnStart = false).
    /// Works without the Boot scene: then no meta is applied and a fresh run starts.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class RunSessionController : MonoBehaviour
    {
        [SerializeField] private RunDirector _director;
        [SerializeField] private PlayerBoonBridge _player;
        [SerializeField] private Health _health;
        [SerializeField] private BoonConfig _boons;
        [SerializeField] private MetaConfig _config;

        private IGameFlow _flow;
        private IMetaProgressionService _meta;
        private ISaveDataProvider _data;
        private ISaveService _save;
        private IRunService _run;
        private RunStartBonuses _bonuses;
        private bool _extraLifeUsed;
        private bool _reviveHeal;
        private bool _dirty;
        private int _dirtyFrame;

        private void OnEnable()
        {
            EventBus<RewardCollectedEvent>.Subscribe(OnReward);
            EventBus<BoonAcquiredEvent>.Subscribe(OnBoonAcquired);
            EventBus<RoomClearedBannerRequestEvent>.Subscribe(OnClearedBanner);
            if (_player != null) _player.ExtraLifeHandler = OnExtraLife;
        }

        private void OnDisable()
        {
            EventBus<RewardCollectedEvent>.Unsubscribe(OnReward);
            EventBus<BoonAcquiredEvent>.Unsubscribe(OnBoonAcquired);
            EventBus<RoomClearedBannerRequestEvent>.Unsubscribe(OnClearedBanner);
            if (_player != null && _player.ExtraLifeHandler == (System.Func<bool>)OnExtraLife) _player.ExtraLifeHandler = null;
        }

        private void Start()
        {
            RoomResume.Clear();
            Services.TryGet(out _flow);
            Services.TryGet(out _meta);
            Services.TryGet(out _data);
            Services.TryGet(out _save);
            if (_director == null) { Debug.LogError("[RunSessionController] RunDirector missing.", this); return; }
            _run = _director.Run;
            if (_run == null) return;

            SaveData data = _data != null ? _data.ActiveData : null;
            bool resume = _flow != null && _flow.ConsumeResumeRequest() && data != null && data.hasSuspendedRun;

            ApplyMeta();
            if (resume) Resume(data.suspendedRun);
            else
            {
                if (!_run.IsActive) _director.StartRun();
                StartNewRunBonuses();
            }
        }

        private void Update()
        {
            if (_reviveHeal)
            {
                _reviveHeal = false;
                _health.SetCurrent(_health.Max * _bonuses.ExtraLifeHealthFraction);
            }
            if (!_dirty || Time.frameCount <= _dirtyFrame) return;
            if (Services.TryGet(out IBoonService boons) && boons.IsOfferOpen) return;
            _dirty = false;
            Suspend();
        }

        // ---- start ----

        private void ApplyMeta()
        {
            if (_meta == null || _player == null) return;
            IReadOnlyList<StatModifier> mods = _meta.GetRunStartModifiers();
            for (int i = 0; i < mods.Count; i++) _player.Stats.AddModifier(mods[i]);
            _bonuses = _meta.GetRunStartBonuses();
        }

        private void StartNewRunBonuses()
        {
            if (_bonuses.StartingGold > 0) _run.AddGold(_bonuses.StartingGold);
            AddRerolls();
        }

        private void AddRerolls()
        {
            if (_bonuses.ExtraRerolls > 0 && Services.TryGet(out IBoonService boons)) boons.AddRerolls(_bonuses.ExtraRerolls);
        }

        private void Resume(SuspendedRunData saved)
        {
            RunState state = Clone(saved.run);
            RoomResume.MarkCleared(state.CurrentNodeId);
            _run.Restore(state);
            _extraLifeUsed = saved.extraLifeUsed;
            AddRerolls();
            RestoreBoons(saved);
            if (_health != null) _health.SetCurrent(saved.playerHp);
            _flow?.Tally.Import(saved, Time.time);
        }

        private void RestoreBoons(SuspendedRunData saved)
        {
            if (_player == null || _boons == null) return;
            BoonDefinition[] catalog = _boons.Catalog;
            for (int i = 0; i < saved.boons.Count; i++)
            {
                BoonSnapshot snap = saved.boons[i];
                BoonDefinition def = Find(catalog, snap.id);
                if (def == null) continue;
                for (int level = 0; level < snap.level; level++) _player.Acquire(def, (Rarity)snap.rarity);
            }
        }

        private static BoonDefinition Find(BoonDefinition[] catalog, string id)
        {
            for (int i = 0; i < catalog.Length; i++) if (catalog[i] != null && catalog[i].Id == id) return catalog[i];
            return null;
        }

        // ---- extra life ----

        private bool OnExtraLife()
        {
            if (!_bonuses.HasExtraLife || _extraLifeUsed) return false;
            _extraLifeUsed = true;
            _reviveHeal = true;
            if (_health != null && _config != null) _health.SetInvulnerable(_config.ReviveInvulnerability);
            return true;
        }

        // ---- autosave ----

        private void OnReward(RewardCollectedEvent evt) => MarkDirty();
        private void OnBoonAcquired(BoonAcquiredEvent evt) => MarkDirty();

        private void OnClearedBanner(RoomClearedBannerRequestEvent evt)
        {
            // Rooms without a reward have nothing to wait for.
            if (_run != null && _run.CurrentNode != null && _run.CurrentNode.Reward == RewardType.None) MarkDirty();
        }

        private void MarkDirty()
        {
            if (_run == null || !_run.IsActive || _save == null) return;
            _dirty = true;
            _dirtyFrame = Time.frameCount;
        }

        private void Suspend()
        {
            SaveData data = _data != null ? _data.ActiveData : null;
            if (data == null || _run == null || !_run.IsActive) return;
            RunState live = _run.Capture();
            var saved = new SuspendedRunData
            {
                run = Clone(live),
                playerHp = _health != null ? _health.Current : live.PlayerHp,
                playerMaxHp = _health != null ? _health.Max : live.PlayerMaxHp,
                gold = live.Gold,
                extraLifeUsed = _extraLifeUsed
            };
            CaptureBoons(saved);
            _flow?.Tally.Export(saved, Time.time);
            data.suspendedRun = saved;
            data.hasSuspendedRun = true;
            _save.SaveActive();
        }

        private void CaptureBoons(SuspendedRunData saved)
        {
            PlayerBoonState state = _player != null ? _player.State : null;
            if (state == null) return;
            for (int i = 0; i < state.Count; i++)
            {
                BoonDefinition def = state.GetDefinition(i);
                saved.boons.Add(new BoonSnapshot { id = def.Id, level = state.GetLevelAt(i), rarity = (int)state.GetRarity(def.Id) });
            }
        }

        private static RunState Clone(RunState source) => JsonUtility.FromJson<RunState>(JsonUtility.ToJson(source));
    }
}
