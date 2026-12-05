namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>Boss attacks selectable from BossDefinition phase lists.</summary>
    public enum BossAttackKind
    {
        RootEruption = 0,
        BarkSlam = 1,
        ThornVolley = 2,
        SummonSaplings = 3,
        Charge = 4
    }

    /// <summary>One boss attack driven by BossBrain through telegraph, active and recover phases. Implemented by MonoBehaviours on the boss prefab.</summary>
    public interface IBossAttack
    {
        BossAttackKind Kind { get; }
        /// <summary>Base telegraph seconds (BossBrain multiplies by the phase telegraph scale).</summary>
        float TelegraphTime { get; }
        /// <summary>Seconds the boss stays vulnerable and still after the attack ends.</summary>
        float RecoverTime { get; }
        void Initialize(BossBrain boss);
        void BeginTelegraph(float duration);
        void TickTelegraph(float dt, float normalized);
        void BeginAttack();
        /// <summary>Returns true when the active phase is over.</summary>
        bool TickAttack(float dt);
        /// <summary>Interrupt (phase change, stun, death): stop visuals, velocity, pending hits.</summary>
        void Cancel();
        /// <summary>Boss died: kill minions etc.</summary>
        void OnBossDied();
    }
}
