using System;
using EmberWick.Roguelite.Core;
using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>One spoken line: localisation key with a Turkish fallback, optional voice clip and on-screen hold time.</summary>
    [Serializable]
    public struct DialogueLine
    {
        public string TextKey;
        [TextArea(1, 3)] public string DefaultText;
        public AudioClip Voice;
        [Tooltip("Seconds the line stays up. The line lasts at least as long as its voice clip.")]
        public float Hold;
    }

    /// <summary>
    /// Data asset for a boss / NPC dialogue (brief 6.2): speaker, portrait, lines and selection conditions.
    /// Text is resolved through Loc and falls back to the Turkish default when a key is not registered.
    /// </summary>
    [CreateAssetMenu(menuName = "EmberWick/Data/Dialogue", fileName = "Dialogue_New")]
    public sealed class DialogueDefinition : ScriptableObject
    {
        [SerializeField] private string _id = "dialogue";
        [SerializeField] private string _speakerKey = "speaker.unknown";
        [SerializeField] private string _defaultSpeaker = "???";
        [SerializeField] private Color _speakerColor = Color.white;
        [SerializeField] private Sprite _portrait;
        [SerializeField] private DialogueLine[] _lines = Array.Empty<DialogueLine>();
        [SerializeField] private DialogueConditionData _conditions;

        public string Id => _id;
        public Color SpeakerColor => _speakerColor;
        public Sprite Portrait => _portrait;
        public DialogueConditionData Conditions => _conditions;
        public int LineCount => _lines != null ? _lines.Length : 0;
        public DialogueLine GetLine(int index) => _lines[index];

        public string ResolveSpeaker() => ResolveText(_speakerKey, _defaultSpeaker);

        public string ResolveText(int lineIndex)
        {
            DialogueLine line = _lines[lineIndex];
            return ResolveText(line.TextKey, line.DefaultText);
        }

        /// <summary>Loc lookup with a fallback for keys that no table registered (Loc returns the key itself then).</summary>
        public static string ResolveText(string key, string fallback)
        {
            string text = Loc.Get(key);
            return (string.IsNullOrEmpty(text) || text == key) && !string.IsNullOrEmpty(fallback) ? fallback : text;
        }
    }
}
