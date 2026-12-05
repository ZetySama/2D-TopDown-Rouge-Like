using System;
using System.Reflection;
using UnityEngine;

namespace EmberWick.Roguelite.EditorTools
{
    /// <summary>Plays AudioClips in the editor via UnityEditor.AudioUtil (internal, accessed by reflection).</summary>
    public static class AudioPreview
    {
        private static MethodInfo _play, _stop;
        private static bool _resolved;

        private static void Resolve()
        {
            if (_resolved) return;
            _resolved = true;
            var t = typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.AudioUtil");
            if (t == null) return;
            const BindingFlags f = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            _play = t.GetMethod("PlayPreviewClip", f, null, new[] { typeof(AudioClip), typeof(int), typeof(bool) }, null)
                    ?? t.GetMethod("PlayPreviewClip", f, null, new[] { typeof(AudioClip) }, null);
            _stop = t.GetMethod("StopAllPreviewClips", f);
        }

        public static void Play(AudioClip clip, bool loop = false)
        {
            if (clip == null) return;
            Resolve();
            if (_play == null) { Debug.LogWarning("[Audio] Preview unavailable (AudioUtil.PlayPreviewClip not found)."); return; }
            Stop();
            try
            {
                if (_play.GetParameters().Length == 3) _play.Invoke(null, new object[] { clip, 0, loop });
                else _play.Invoke(null, new object[] { clip });
            }
            catch (Exception ex) { Debug.LogWarning("[Audio] Preview failed: " + ex.Message); }
        }

        public static void Stop()
        {
            Resolve();
            try { _stop?.Invoke(null, null); } catch { }
        }
    }
}
