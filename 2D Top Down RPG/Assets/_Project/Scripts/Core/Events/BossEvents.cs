using UnityEngine;

namespace EmberWick.Roguelite.Core
{
    /// <summary>Gameplay → UI: slam the boss name card (big pixel name + title line).</summary>
    public struct BossNameCardEvent : IEvent { public string Name; public string Title; }

    /// <summary>Gameplay → UI: show/hide the wide boss health bar. PhaseThresholds are 0..1 HP fractions for notch marks.</summary>
    public struct BossBarEvent : IEvent
    {
        public bool Visible;
        public string Name;
        public float Current;
        public float Max;
        public int Phase;
        public float[] PhaseThresholds;
    }

    /// <summary>Gameplay → UI: cinematic letterbox bars in/out.</summary>
    public struct LetterboxEvent : IEvent { public bool Visible; public float Duration; }

    /// <summary>Gameplay → UI: show one dialogue line (typewriter). Text already localized. Auto-advances after Hold seconds unless Hold &lt; 0.</summary>
    public struct DialogueLineEvent : IEvent
    {
        public string Speaker;
        public string Text;
        public Sprite Portrait;
        public Color SpeakerColor;
        public float Hold;
    }

    /// <summary>Gameplay → UI: hide the dialogue box.</summary>
    public struct DialogueClosedEvent : IEvent { }

    /// <summary>UI → gameplay: player pressed skip during an intro or dialogue.</summary>
    public struct CinematicSkipRequestedEvent : IEvent { }
}
