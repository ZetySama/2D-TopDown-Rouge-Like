using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace EmberWick.Roguelite.EditorTools
{
    /// <summary>Tools/Audio/ElevenLabs Generator: manifest list, status, dry-run, generate, preview, regenerate.</summary>
    public class ElevenLabsGeneratorWindow : EditorWindow
    {
        private static readonly string[] Categories = { "all", "sfx", "ui", "voice", "music", "ambience" };

        private AudioManifest _manifest;
        private readonly HashSet<string> _selected = new HashSet<string>();
        private int _cat;
        private Vector2 _scroll;
        private string _log = "";

        [MenuItem("Tools/Audio/ElevenLabs Generator")]
        private static void Open() => GetWindow<ElevenLabsGeneratorWindow>("ElevenLabs Generator");

        private void OnEnable() { Reload(); EditorApplication.update += Tick; }
        private void OnDisable() { EditorApplication.update -= Tick; }
        private void Tick() { if (ElevenLabsBatch.IsRunning) Repaint(); }

        private void Reload()
        {
            ElevenLabsGenerator.ReloadCache();
            try { _manifest = AudioManifest.Load(); } catch (System.Exception e) { _manifest = null; _log = "Manifest load failed: " + e.Message; }
        }

        private void OnGUI()
        {
            EditorGUILayout.LabelField(ElevenLabsKey.HasApiKey ? "API key: found" : "API key: NOT FOUND (.env / env / UserSettings/elevenlabs.key)", EditorStyles.miniLabel);
            if (_manifest == null) { if (GUILayout.Button("Reload")) Reload(); EditorGUILayout.HelpBox(_log, MessageType.Error); return; }

            using (new EditorGUILayout.HorizontalScope())
            {
                _cat = EditorGUILayout.Popup(_cat, Categories, GUILayout.Width(120));
                if (GUILayout.Button("Reload", GUILayout.Width(70))) Reload();
                if (GUILayout.Button("Select missing", GUILayout.Width(110))) SelectMissing();
                if (GUILayout.Button("Clear", GUILayout.Width(60))) _selected.Clear();
                if (GUILayout.Button("Credits left", GUILayout.Width(90))) ElevenLabsBatch.LogSubscription();
                if (GUILayout.Button("Stop preview", GUILayout.Width(95))) AudioPreview.Stop();
            }

            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            foreach (var e in _manifest.entries)
            {
                if (_cat > 0 && e.category != Categories[_cat]) continue;
                var st = ElevenLabsGenerator.EntryStatus(_manifest, e);
                using (new EditorGUILayout.HorizontalScope())
                {
                    bool sel = _selected.Contains(e.id);
                    bool now = EditorGUILayout.Toggle(sel, GUILayout.Width(18));
                    if (now != sel) { if (now) _selected.Add(e.id); else _selected.Remove(e.id); }
                    GUI.color = st == AudioStatus.UpToDate ? Color.green : st == AudioStatus.Stale ? Color.yellow : new Color(1f, 0.5f, 0.5f);
                    GUILayout.Label(st == AudioStatus.UpToDate ? "cache ok" : st == AudioStatus.Stale ? "stale" : "missing", GUILayout.Width(62));
                    GUI.color = Color.white;
                    GUILayout.Label(e.category, GUILayout.Width(62));
                    GUILayout.Label(e.id, GUILayout.MinWidth(160));
                    if (GUILayout.Button("Play", GUILayout.Width(44)))
                    {
                        var clips = ElevenLabsGenerator.LoadClips(e);
                        if (clips.Length > 0) AudioPreview.Play(clips[Random.Range(0, clips.Length)], e.loop);
                    }
                    if (GUILayout.Button("Regen", GUILayout.Width(50)) && !ElevenLabsBatch.IsRunning)
                        _log = ElevenLabsBatch.GenerateSelected(new[] { e.id }, true);
                }
            }
            EditorGUILayout.EndScrollView();

            string filter = _cat > 0 ? Categories[_cat] : null;
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Dry-run (missing)")) _log = ElevenLabsBatch.Summarize(ElevenLabsGenerator.Plan(_manifest, filter, null, true), filter);
                if (GUILayout.Button("Dry-run (selected)"))
                    _log = ElevenLabsBatch.Summarize(ElevenLabsGenerator.Plan(_manifest, filter, _selected, true), filter);
                using (new EditorGUI.DisabledScope(ElevenLabsBatch.IsRunning))
                {
                    if (GUILayout.Button("Generate missing") && EditorUtility.DisplayDialog("Generate", "Spends ElevenLabs credits. Run dry-run first. Continue?", "Generate", "Cancel"))
                        _log = ElevenLabsBatch.GenerateMissing(filter, 0);
                    if (GUILayout.Button("Generate selected") && _selected.Count > 0)
                        _log = ElevenLabsBatch.GenerateSelected(_selected, false);
                }
                if (ElevenLabsBatch.IsRunning && GUILayout.Button("Cancel")) ElevenLabsBatch.Cancel();
            }
            if (!string.IsNullOrEmpty(_log)) EditorGUILayout.HelpBox(_log, MessageType.None);
        }

        private void SelectMissing()
        {
            _selected.Clear();
            foreach (var e in _manifest.entries)
                if (ElevenLabsGenerator.EntryStatus(_manifest, e) != AudioStatus.UpToDate) _selected.Add(e.id);
        }
    }
}
