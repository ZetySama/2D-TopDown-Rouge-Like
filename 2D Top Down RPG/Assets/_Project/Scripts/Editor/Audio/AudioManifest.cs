using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace EmberWick.Roguelite.EditorTools
{
    /// <summary>One sound definition. Public fields because JsonUtility DTOs need them.</summary>
    [Serializable]
    public class AudioManifestEntry
    {
        public string id;
        /// <summary>sfx / ui / voice / music / ambience</summary>
        public string category;
        public string prompt;
        public float duration;
        public bool loop;
        public int variations = 1;
        public string voiceId;
        public string speaker;
        public string text;
        public float targetLufs;
        public float promptInfluence;
    }

    [Serializable]
    public class AudioManifest
    {
        public int version = 1;
        /// <summary>Optional TTS model override; empty = ELEVENLABS_MODEL_ID or default.</summary>
        public string modelId;
        public List<AudioManifestEntry> entries = new List<AudioManifestEntry>();

        public const string RelativePath = "Assets/_Project/Audio/audio_manifest.json";

        public static AudioManifest Parse(string json) => JsonUtility.FromJson<AudioManifest>(json);

        public static AudioManifest LoadFromFile(string absolutePath) => Parse(File.ReadAllText(absolutePath, Encoding.UTF8));

        public static string AbsolutePath => Path.GetFullPath(Path.Combine(Application.dataPath, "..", RelativePath));

        public static AudioManifest Load() => LoadFromFile(AbsolutePath);

        public AudioManifestEntry Find(string id) => entries.Find(e => e.id == id);
    }

    /// <summary>Category/folder helpers and the deterministic cache hash.</summary>
    public static class AudioManifestRules
    {
        public const string Sfx = "sfx", Ui = "ui", Voice = "voice", Music = "music", Ambience = "ambience";

        public static string FolderFor(string category)
        {
            switch (category)
            {
                case Ui: return "UI";
                case Voice: return "Voice";
                case Music: return "Music";
                case Ambience: return "Ambience";
                default: return "SFX";
            }
        }

        public static string AssetPath(AudioManifestEntry e, int variationOneBased, string extension = "mp3")
            => "Assets/_Project/Audio/" + FolderFor(e.category) + "/" + e.id + "_" + variationOneBased + "." + extension;

        public static int VariationCount(AudioManifestEntry e)
            => (e.category == Sfx || e.category == Ui) ? Math.Max(1, e.variations) : 1;

        /// <summary>SHA1 over every parameter that influences the generated audio. Same input gives the same hex string.</summary>
        public static string ComputeHash(AudioManifestEntry e, int variationOneBased, string resolvedVoiceId, string modelId, string outputFormat)
        {
            var sb = new StringBuilder(256);
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            sb.Append(e.category).Append('|').Append(e.prompt).Append('|')
              .Append(e.duration.ToString("R", inv)).Append('|').Append(e.loop ? '1' : '0').Append('|')
              .Append(e.promptInfluence.ToString("R", inv)).Append('|').Append(resolvedVoiceId).Append('|')
              .Append(e.text).Append('|').Append(modelId).Append('|').Append(outputFormat).Append('|')
              .Append(variationOneBased);
            using (var sha = SHA1.Create())
            {
                byte[] h = sha.ComputeHash(Encoding.UTF8.GetBytes(sb.ToString()));
                var hex = new StringBuilder(h.Length * 2);
                for (int i = 0; i < h.Length; i++) hex.Append(h[i].ToString("x2"));
                return hex.ToString();
            }
        }
    }
}
