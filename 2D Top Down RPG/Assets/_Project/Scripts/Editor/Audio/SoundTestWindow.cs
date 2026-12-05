using EmberWick.Roguelite.Audio;
using UnityEditor;
using UnityEngine;

namespace EmberWick.Roguelite.EditorTools
{
    /// <summary>Tools/Audio/Sound Test: lists every clip in the AudioCatalog by category and plays it.</summary>
    public class SoundTestWindow : EditorWindow
    {
        private AudioCatalog _catalog;
        private Vector2 _scroll;

        [MenuItem("Tools/Audio/Sound Test")]
        private static void Open() => GetWindow<SoundTestWindow>("Sound Test");

        private void OnEnable() => _catalog = AssetDatabase.LoadAssetAtPath<AudioCatalog>(ElevenLabsGenerator.CatalogPath);

        private void OnGUI()
        {
            _catalog = (AudioCatalog)EditorGUILayout.ObjectField("Catalog", _catalog, typeof(AudioCatalog), false);
            if (_catalog == null) { EditorGUILayout.HelpBox("No AudioCatalog found. Run the generator first.", MessageType.Info); return; }
            if (GUILayout.Button("Stop")) AudioPreview.Stop();

            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            Header("SFX / UI");
            foreach (var e in _catalog.SfxEntries) DrawClips(e.Bus + "  " + e.Id, e.Clips, e.Loop);
            Header("Music");
            foreach (var e in _catalog.MusicEntries)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Label(e.Id.ToString(), GUILayout.Width(200));
                    if (GUILayout.Button("Explore", GUILayout.Width(70))) AudioPreview.Play(e.Explore, e.Loop);
                    using (new EditorGUI.DisabledScope(e.Combat == null))
                        if (GUILayout.Button("Combat", GUILayout.Width(70))) AudioPreview.Play(e.Combat, e.Loop);
                }
            }
            Header("Voice / Ambience");
            foreach (var e in _catalog.NamedEntries) DrawClips(e.Bus + "  " + e.Id, e.Clips, e.Loop);
            EditorGUILayout.EndScrollView();
        }

        private static void Header(string t) { EditorGUILayout.Space(); EditorGUILayout.LabelField(t, EditorStyles.boldLabel); }

        private static void DrawClips(string label, AudioClip[] clips, bool loop)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label(label, GUILayout.Width(260));
                if (clips == null) return;
                for (int i = 0; i < clips.Length; i++)
                    if (GUILayout.Button((i + 1).ToString(), GUILayout.Width(28))) AudioPreview.Play(clips[i], loop);
            }
        }
    }
}
