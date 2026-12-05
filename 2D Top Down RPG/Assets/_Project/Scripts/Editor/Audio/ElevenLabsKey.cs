using System;
using System.IO;
using UnityEngine;

namespace EmberWick.Roguelite.EditorTools
{
    /// <summary>
    /// Resolves ElevenLabs settings: repo-root .env, then environment variables, then UserSettings/elevenlabs.key (key only).
    /// The key is never logged, printed or serialized.
    /// </summary>
    public static class ElevenLabsKey
    {
        public static string ProjectRoot => Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        public static string RepoRoot => Path.GetFullPath(Path.Combine(ProjectRoot, ".."));

        public static string Get(string name)
        {
            string v = ReadDotEnv(Path.Combine(RepoRoot, ".env"), name);
            if (string.IsNullOrWhiteSpace(v)) v = ReadDotEnv(Path.Combine(ProjectRoot, ".env"), name);
            if (string.IsNullOrWhiteSpace(v)) v = Environment.GetEnvironmentVariable(name);
            return string.IsNullOrWhiteSpace(v) ? null : v.Trim();
        }

        public static string ApiKey
        {
            get
            {
                string k = Get("ELEVENLABS_API_KEY");
                if (!string.IsNullOrEmpty(k)) return k;
                string file = Path.Combine(ProjectRoot, "UserSettings", "elevenlabs.key");
                if (File.Exists(file)) { k = File.ReadAllText(file).Trim(); if (k.Length > 0) return k; }
                return null;
            }
        }

        public static bool HasApiKey => !string.IsNullOrEmpty(ApiKey);

        public static string DefaultVoiceId => Get("ELEVENLABS_VOICE_ID");
        public static string ModelId => Get("ELEVENLABS_MODEL_ID");

        /// <summary>Per-speaker voice: ELEVENLABS_VOICE_GRUMHAL etc., falling back to ELEVENLABS_VOICE_ID.</summary>
        public static string VoiceForSpeaker(string speaker)
        {
            if (!string.IsNullOrEmpty(speaker))
            {
                string v = Get("ELEVENLABS_VOICE_" + speaker.ToUpperInvariant());
                if (!string.IsNullOrEmpty(v)) return v;
            }
            return DefaultVoiceId;
        }

        /// <summary>Parses KEY=VALUE lines (optional quotes, # comments). Returns null when missing.</summary>
        public static string ReadDotEnv(string path, string name)
        {
            if (!File.Exists(path)) return null;
            foreach (string raw in File.ReadAllLines(path))
            {
                string line = raw.Trim();
                if (line.Length == 0 || line[0] == '#') continue;
                if (line.StartsWith("export ")) line = line.Substring(7).TrimStart();
                int eq = line.IndexOf('=');
                if (eq <= 0 || line.Substring(0, eq).Trim() != name) continue;
                string val = line.Substring(eq + 1).Trim();
                if (val.Length >= 2 && (val[0] == '"' || val[0] == '\'') && val[val.Length - 1] == val[0]) val = val.Substring(1, val.Length - 2);
                return val;
            }
            return null;
        }
    }
}
