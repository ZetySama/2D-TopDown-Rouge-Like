using System;
using System.Collections.Generic;
using System.IO;
using EmberWick.Roguelite.Core;
using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>Settings keys shared by the settings UI and the systems that apply them.</summary>
    public static class SettingsKeys
    {
        public const string AudioMaster = "audio.master";
        public const string AudioMusic = "audio.music";
        public const string AudioSfx = "audio.sfx";
        public const string AudioVoice = "audio.voice";
        public const string AudioUi = "audio.ui";
        public const string DisplayFullscreen = "display.fullscreen";
        public const string DisplayVsync = "display.vsync";
        public const string DisplayFpsLimit = "display.fpsLimit";
        public const string DisplayResolutionIndex = "display.resolutionIndex";
        public const string GameplayDamageNumbers = "gameplay.damageNumbers";
        public const string GameplayScreenShake = "gameplay.screenShake";
        public const string GameplayFlashes = "gameplay.flashes";
        public const string GameplayVignette = "gameplay.vignette";
        public const string Language = "lang";
    }

    /// <summary>
    /// Global settings (settings.json beside the slots, independent of any slot). Plain C#: path injected for tests.
    /// Missing keys return the caller's fallback. <see cref="Save"/> writes atomically; <see cref="Changed"/> fires per key.
    /// </summary>
    public sealed class SettingsService : ISettingsService
    {
        public const string FileName = "settings.json";

        [Serializable] private struct FloatEntry { public string key; public float value; }
        [Serializable] private struct IntEntry { public string key; public int value; }

        [Serializable]
        private sealed class SettingsFile
        {
            public int version = 1;
            public List<FloatEntry> floats = new List<FloatEntry>();
            public List<IntEntry> ints = new List<IntEntry>();
        }

        private readonly string _path;
        private readonly Dictionary<string, float> _floats = new Dictionary<string, float>();
        private readonly Dictionary<string, int> _ints = new Dictionary<string, int>();

        public SettingsService(string directory)
        {
            _path = Path.Combine(directory, FileName);
            Load();
        }

        public event Action<string> Changed;

        public float GetFloat(string key, float fallback) => _floats.TryGetValue(key, out float v) ? v : fallback;
        public int GetInt(string key, int fallback) => _ints.TryGetValue(key, out int v) ? v : fallback;

        public void SetFloat(string key, float value)
        {
            if (_floats.TryGetValue(key, out float old) && old == value) return;
            _floats[key] = value;
            Changed?.Invoke(key);
        }

        public void SetInt(string key, int value)
        {
            if (_ints.TryGetValue(key, out int old) && old == value) return;
            _ints[key] = value;
            Changed?.Invoke(key);
        }

        public void Save()
        {
            var file = new SettingsFile();
            foreach (KeyValuePair<string, float> p in _floats) file.floats.Add(new FloatEntry { key = p.Key, value = p.Value });
            foreach (KeyValuePair<string, int> p in _ints) file.ints.Add(new IntEntry { key = p.Key, value = p.Value });
            try { AtomicFileIO.Write(_path, JsonUtility.ToJson(file), IsValid); }
            catch (Exception e) { Debug.LogError("[Settings] Save failed: " + e.Message); }
        }

        private void Load()
        {
            if (TryParse(_path, out SettingsFile file) || TryParse(_path + AtomicFileIO.BackupSuffix, out file)) Apply(file);
        }

        private void Apply(SettingsFile file)
        {
            for (int i = 0; i < file.floats.Count; i++) _floats[file.floats[i].key] = file.floats[i].value;
            for (int i = 0; i < file.ints.Count; i++) _ints[file.ints[i].key] = file.ints[i].value;
        }

        private static bool TryParse(string path, out SettingsFile file)
        {
            file = null;
            if (!AtomicFileIO.TryReadText(path, out string text)) return false;
            return TryParseText(text, out file);
        }

        private static bool TryParseText(string text, out SettingsFile file)
        {
            file = null;
            if (string.IsNullOrWhiteSpace(text) || text.TrimStart()[0] != '{' || text.TrimEnd()[text.TrimEnd().Length - 1] != '}') return false;
            try { file = JsonUtility.FromJson<SettingsFile>(text); }
            catch (Exception) { return false; }
            return file != null && file.version > 0;
        }

        private static bool IsValid(string text) => TryParseText(text, out _);
    }
}
