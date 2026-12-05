using System;
using System.Collections.Generic;
using EmberWick.Roguelite.Core;
using UnityEngine;

namespace EmberWick.Roguelite.Audio
{
    /// <summary>Mixer bus a sound is routed to.</summary>
    public enum AudioBus { Sfx = 0, Ui = 1, Voice = 2, Ambience = 3, Music = 4 }

    [Serializable]
    public class SfxEntry
    {
        public SfxId Id;
        public AudioClip[] Clips;
        public AudioBus Bus = AudioBus.Sfx;
        [Range(0f, 1f)] public float Volume = 1f;
        [Range(0f, 0.3f)] public float PitchJitter = 0.08f;
        [Range(0f, 0.3f)] public float VolumeJitter = 0.1f;
        public int MaxConcurrent = 4;
        public float Cooldown = 0.05f;
        public bool Loop;
    }

    [Serializable]
    public class MusicEntry
    {
        public MusicId Id;
        public AudioClip Explore;
        /// <summary>Optional combat layer, played in sync with Explore and faded in by combat intensity.</summary>
        public AudioClip Combat;
        [Range(0f, 1f)] public float Volume = 1f;
        public bool Loop = true;
    }

    /// <summary>Clips addressed by string id (voice lines, ambience) - ids come from the audio manifest.</summary>
    [Serializable]
    public class NamedClipEntry
    {
        public string Id;
        public AudioBus Bus = AudioBus.Voice;
        public AudioClip[] Clips;
        [Range(0f, 1f)] public float Volume = 1f;
        public bool Loop;
    }

    /// <summary>
    /// Id to clip lookup filled by the ElevenLabs generator. Runtime reads it through lazily built dictionaries.
    /// </summary>
    [CreateAssetMenu(menuName = "EmberWick/Audio/Audio Catalog", fileName = "AudioCatalog")]
    public class AudioCatalog : ScriptableObject
    {
        [SerializeField] private List<SfxEntry> _sfx = new List<SfxEntry>();
        [SerializeField] private List<MusicEntry> _music = new List<MusicEntry>();
        [SerializeField] private List<NamedClipEntry> _named = new List<NamedClipEntry>();

        private Dictionary<int, SfxEntry> _sfxMap;
        private Dictionary<int, MusicEntry> _musicMap;
        private Dictionary<string, NamedClipEntry> _namedMap;

        public IReadOnlyList<SfxEntry> SfxEntries => _sfx;
        public IReadOnlyList<MusicEntry> MusicEntries => _music;
        public IReadOnlyList<NamedClipEntry> NamedEntries => _named;

        public bool TryGetSfx(SfxId id, out SfxEntry entry)
        {
            EnsureMaps();
            return _sfxMap.TryGetValue((int)id, out entry);
        }

        public bool TryGetMusic(MusicId id, out MusicEntry entry)
        {
            EnsureMaps();
            return _musicMap.TryGetValue((int)id, out entry);
        }

        public bool TryGetNamed(string id, out NamedClipEntry entry)
        {
            EnsureMaps();
            return _namedMap.TryGetValue(id ?? string.Empty, out entry);
        }

        /// <summary>Editor/generator API: add or replace an entry. Existing tuning (volume, jitter) is kept when replacing.</summary>
        public SfxEntry UpsertSfx(SfxId id, AudioClip[] clips, AudioBus bus, bool loop)
        {
            int idx = _sfx.FindIndex(e => e.Id == id);
            SfxEntry e = idx >= 0 ? _sfx[idx] : new SfxEntry { Id = id };
            e.Clips = clips; e.Bus = bus; e.Loop = loop;
            if (idx < 0) _sfx.Add(e);
            _sfxMap = null;
            return e;
        }

        public MusicEntry UpsertMusic(MusicId id, AudioClip explore, AudioClip combat, bool loop)
        {
            int idx = _music.FindIndex(e => e.Id == id);
            MusicEntry e = idx >= 0 ? _music[idx] : new MusicEntry { Id = id };
            e.Explore = explore; e.Combat = combat; e.Loop = loop;
            if (idx < 0) _music.Add(e);
            _musicMap = null;
            return e;
        }

        public NamedClipEntry UpsertNamed(string id, AudioClip[] clips, AudioBus bus, bool loop)
        {
            int idx = _named.FindIndex(e => e.Id == id);
            NamedClipEntry e = idx >= 0 ? _named[idx] : new NamedClipEntry { Id = id };
            e.Clips = clips; e.Bus = bus; e.Loop = loop;
            if (idx < 0) _named.Add(e);
            _namedMap = null;
            return e;
        }

        private void OnValidate() { _sfxMap = null; _musicMap = null; _namedMap = null; }

        private void EnsureMaps()
        {
            if (_sfxMap == null)
            {
                _sfxMap = new Dictionary<int, SfxEntry>(_sfx.Count);
                for (int i = 0; i < _sfx.Count; i++) _sfxMap[(int)_sfx[i].Id] = _sfx[i];
            }
            if (_musicMap == null)
            {
                _musicMap = new Dictionary<int, MusicEntry>(_music.Count);
                for (int i = 0; i < _music.Count; i++) _musicMap[(int)_music[i].Id] = _music[i];
            }
            if (_namedMap == null)
            {
                _namedMap = new Dictionary<string, NamedClipEntry>(_named.Count);
                for (int i = 0; i < _named.Count; i++) if (!string.IsNullOrEmpty(_named[i].Id)) _namedMap[_named[i].Id] = _named[i];
            }
        }
    }
}
