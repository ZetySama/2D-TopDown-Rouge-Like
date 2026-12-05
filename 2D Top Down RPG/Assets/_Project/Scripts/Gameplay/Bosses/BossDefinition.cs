using System;
using EmberWick.Roguelite.Core;
using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>A weighted entry in a phase's attack pool.</summary>
    [Serializable]
    public struct BossAttackEntry
    {
        public BossAttackKind Attack;
        [Min(0f)] public float Weight;
    }

    /// <summary>Per-phase tuning: attack pool, pacing and the replica played when the phase starts.</summary>
    [Serializable]
    public struct BossPhaseData
    {
        public string Label;
        public BossAttackEntry[] Attacks;
        [Tooltip("Multiplies every attack telegraph time in this phase (0.8 = 20 percent faster).")]
        [Min(0.1f)] public float TelegraphScale;
        [Tooltip("Seconds of repositioning between attacks.")]
        [Min(0f)] public float IdleTime;
        [Min(0f)] public float MoveSpeed;
        [Tooltip("Distance the boss tries to keep from the player while repositioning.")]
        [Min(0f)] public float PreferredRange;
        [Tooltip("Dialogue candidates for the transition INTO this phase (empty for phase 0).")]
        public DialogueDefinition[] TransitionDialogues;
    }

    /// <summary>
    /// Data-only description of a boss (GDD 9): HP, phase thresholds, per-phase attack pools, dialogues and intro / transition
    /// tuning. Attack-specific numbers (damage, radius, counts) live on the attack components of the boss prefab.
    /// </summary>
    [CreateAssetMenu(menuName = "EmberWick/Data/Boss", fileName = "Boss_New")]
    public sealed class BossDefinition : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private string _id = "grumhal";
        [SerializeField] private string _nameKey = "boss.grumhal.name";
        [SerializeField] private string _defaultName = "GRUMHAL";
        [SerializeField] private string _titleKey = "boss.grumhal.title";
        [SerializeField] private string _defaultTitle = "Çürükorman'ın Kabuk Kralı";
        [SerializeField] private MusicId _music = MusicId.BossGrumhal;

        [Header("Health and phases")]
        [SerializeField, Min(1f)] private float _maxHealth = 2800f;
        [Tooltip("Descending HP fractions that start phase 2, phase 3, ...")]
        [SerializeField] private float[] _phaseThresholds = { 0.66f, 0.33f };
        [SerializeField] private BossPhaseData[] _phases = Array.Empty<BossPhaseData>();
        [Tooltip("Seconds of invulnerability and stillness at a phase change.")]
        [SerializeField, Min(0f)] private float _transitionDuration = 2f;
        [SerializeField, Min(0f)] private float _transitionShake = 1.2f;
        [Tooltip("Damage multiplier while the boss is stunned (charge into a wall).")]
        [SerializeField, Min(1f)] private float _stunDamageMultiplier = 1.5f;

        [Header("Dialogue")]
        [SerializeField] private DialogueDefinition[] _introDialogues = Array.Empty<DialogueDefinition>();
        [SerializeField] private DialogueDefinition[] _defeatDialogues = Array.Empty<DialogueDefinition>();
        [SerializeField] private DialogueDefinition[] _playerDiedDialogues = Array.Empty<DialogueDefinition>();

        [Header("Intro cinematic")]
        [SerializeField, Min(0f)] private float _introRiseDuration = 1.8f;
        [SerializeField, Min(0f)] private float _introNameCardHold = 2.2f;
        [SerializeField, Min(0f)] private float _introZoomAmount = 0.25f;
        [SerializeField, Min(0f)] private float _introZoomDuration = 1.2f;
        [SerializeField, Min(0f)] private float _introRoarShake = 2.2f;
        [SerializeField, Min(0f)] private float _letterboxDuration = 0.6f;
        [SerializeField, Min(0f)] private float _introEndDelay = 0.6f;
        [Tooltip("Repeat encounters scale rise, name card and end delay by this factor.")]
        [SerializeField, Range(0.1f, 1f)] private float _repeatIntroScale = 0.4f;

        [Header("Defeat")]
        [SerializeField, Range(0.05f, 1f)] private float _defeatSlowMoScale = 0.2f;
        [SerializeField, Min(0f)] private float _defeatSlowMoSeconds = 1.6f;
        [SerializeField, Min(0f)] private float _defeatHitstop = 0.35f;
        [SerializeField, Min(0f)] private float _defeatShake = 3f;
        [SerializeField, Min(0f)] private float _defeatEndDelay = 1.2f;

        public string Id => _id;
        public string DisplayName => DialogueDefinition.ResolveText(_nameKey, _defaultName);
        public string Title => DialogueDefinition.ResolveText(_titleKey, _defaultTitle);
        public MusicId Music => _music;
        public float MaxHealth => _maxHealth;
        public float[] PhaseThresholds => _phaseThresholds;
        public int PhaseCount => _phases != null ? _phases.Length : 0;
        public BossPhaseData GetPhase(int index) => _phases[Mathf.Clamp(index, 0, _phases.Length - 1)];
        public float TransitionDuration => _transitionDuration;
        public float TransitionShake => _transitionShake;
        public float StunDamageMultiplier => _stunDamageMultiplier;
        public DialogueDefinition[] IntroDialogues => _introDialogues;
        public DialogueDefinition[] DefeatDialogues => _defeatDialogues;
        public DialogueDefinition[] PlayerDiedDialogues => _playerDiedDialogues;
        public float IntroRiseDuration => _introRiseDuration;
        public float IntroNameCardHold => _introNameCardHold;
        public float IntroZoomAmount => _introZoomAmount;
        public float IntroZoomDuration => _introZoomDuration;
        public float IntroRoarShake => _introRoarShake;
        public float LetterboxDuration => _letterboxDuration;
        public float IntroEndDelay => _introEndDelay;
        public float RepeatIntroScale => _repeatIntroScale;
        public float DefeatSlowMoScale => _defeatSlowMoScale;
        public float DefeatSlowMoSeconds => _defeatSlowMoSeconds;
        public float DefeatHitstop => _defeatHitstop;
        public float DefeatShake => _defeatShake;
        public float DefeatEndDelay => _defeatEndDelay;
    }
}
