using System;
using EmberWick.Roguelite.Core;
using UnityEngine;
using UnityEngine.Audio;

namespace EmberWick.Roguelite.Audio
{
    /// <summary>
    /// Runtime audio: pooled 2D AudioSources, per-sfx throttling, pitch/volume jitter, light stereo pan,
    /// two-deck music crossfade with explore/combat layers, and music ducking. Cosmetic RNG only.
    /// </summary>
    [DefaultExecutionOrder(-900)]
    public class AudioService : MonoBehaviour, IAudioServiceExtended
    {
        private sealed class Voice
        {
            public AudioSource Source;
            public double StartTime;
            public int LoopKey = int.MinValue;
            public float FadeOutSpeed;   // >0 while fading out a loop
            public float BaseVolume;
        }

        private sealed class Deck
        {
            public AudioSource Explore;
            public AudioSource Combat;
            public float Level;       // 0..1 deck fade
            public float Target;
            public float FadeSpeed;
            public float BaseVolume = 1f;
            public bool HasCombat;
        }

        [Header("Data")]
        [SerializeField] private AudioCatalog _catalog;

        [Header("Mixer groups (optional)")]
        [SerializeField] private AudioMixerGroup _sfxGroup;
        [SerializeField] private AudioMixerGroup _uiGroup;
        [SerializeField] private AudioMixerGroup _voiceGroup;
        [SerializeField] private AudioMixerGroup _ambienceGroup;
        [SerializeField] private AudioMixerGroup _musicGroup;

        [Header("Pool & feel")]
        [SerializeField] private int _poolSize = 24;
        [SerializeField, Range(0f, 1f)] private float _maxPan = 0.4f;
        [SerializeField] private float _panRange = 12f;
        [SerializeField] private float _combatLayerSmoothing = 2f;
        [SerializeField, Range(0f, 1f)] private float _exploreMinAtFullCombat = 0.35f;
        [SerializeField] private float _duckAttack = 6f;
        [SerializeField] private float _duckRelease = 1.5f;

        private Voice[] _voices;
        private readonly SfxThrottle _throttle = new SfxThrottle();
        private System.Random _rng;
        private Transform _listener;

        private Deck _active, _fading;
        private Deck _deckA, _deckB;
        private MusicId _currentMusic;
        private float _combatTarget, _combatCurrent;
        private float _duckTarget, _duckCurrent = 1f, _duckUntil;

        private void Awake()
        {
            _rng = new System.Random(Environment.TickCount);
            BuildPool();
            _deckA = BuildDeck("MusicDeckA");
            _deckB = BuildDeck("MusicDeckB");
            Services.Register<IAudioService>(this);
            Services.Register<IAudioServiceExtended>(this);
        }

        private void OnDestroy()
        {
            Services.Unregister<IAudioService>(this);
            Services.Unregister<IAudioServiceExtended>(this);
        }

        public void SetCatalog(AudioCatalog catalog) => _catalog = catalog;
        public void SetListener(Transform listener) => _listener = listener;

        // ---------- SFX ----------

        public void PlaySfx(SfxId id) => PlaySfxInternal(id, false, 0f);

        public void PlaySfx(SfxId id, Vector3 position) => PlaySfxInternal(id, true, position.x);

        private void PlaySfxInternal(SfxId id, bool positional, float worldX)
        {
            if (_catalog == null || !_catalog.TryGetSfx(id, out var e) || e.Clips == null || e.Clips.Length == 0) return;
            AudioClip clip = e.Clips[_rng.Next(e.Clips.Length)];
            if (clip == null) return;

            double now = Time.unscaledTimeAsDouble;
            if (!_throttle.TryPlay((int)id, now, clip.length, e.Cooldown, e.MaxConcurrent)) return;

            Voice v = Acquire();
            if (v == null) return;

            float vol = e.Volume * (1f + Jitter(e.VolumeJitter));
            Configure(v, clip, e.Bus, vol, 1f + Jitter(e.PitchJitter), e.Loop, positional ? PanFor(worldX) : 0f, now);
        }

        public void StartLoop(SfxId id)
        {
            if (_catalog == null || !_catalog.TryGetSfx(id, out var e) || e.Clips == null || e.Clips.Length == 0) return;
            int key = (int)id;
            for (int i = 0; i < _voices.Length; i++)
                if (_voices[i].LoopKey == key) { _voices[i].FadeOutSpeed = 0f; _voices[i].Source.volume = _voices[i].BaseVolume; return; }
            Voice v = Acquire();
            if (v == null || e.Clips[0] == null) return;
            Configure(v, e.Clips[0], e.Bus, e.Volume, 1f, true, 0f, Time.unscaledTimeAsDouble);
            v.LoopKey = key;
        }

        public void StopLoop(SfxId id, float fadeSeconds = 0.2f)
        {
            int key = (int)id;
            for (int i = 0; i < _voices.Length; i++)
            {
                if (_voices[i].LoopKey != key) continue;
                if (fadeSeconds <= 0f) { StopVoice(_voices[i]); }
                else _voices[i].FadeOutSpeed = _voices[i].BaseVolume / fadeSeconds;
            }
        }

        public void PlayNamed(string id)
        {
            if (_catalog == null || !_catalog.TryGetNamed(id, out var e) || e.Clips == null || e.Clips.Length == 0) return;
            AudioClip clip = e.Clips[_rng.Next(e.Clips.Length)];
            if (clip == null) return;
            Voice v = Acquire();
            if (v == null) return;
            Configure(v, clip, e.Bus, e.Volume, 1f, e.Loop, 0f, Time.unscaledTimeAsDouble);
        }

        // ---------- Music ----------

        public void PlayMusic(MusicId id, float fadeSeconds = 1f)
        {
            if (id == MusicId.None) { StopMusic(fadeSeconds); return; }
            if (_active != null && _currentMusic == id && _active.Target > 0f) return;
            if (_catalog == null || !_catalog.TryGetMusic(id, out var e) || e.Explore == null) return;

            // Swap decks: the idle one starts the new track, the previous one fades out.
            Deck next = _active == _deckA ? _deckB : _deckA;
            if (_fading != null && _fading != next) { StopDeck(_fading); }
            _fading = _active;
            if (_fading != null) { _fading.Target = 0f; _fading.FadeSpeed = Speed(fadeSeconds); }

            next.BaseVolume = e.Volume;
            next.Explore.clip = e.Explore; next.Explore.loop = e.Loop; next.Explore.Play();
            next.HasCombat = e.Combat != null;
            if (next.HasCombat) { next.Combat.clip = e.Combat; next.Combat.loop = e.Loop; next.Combat.Play(); }
            else next.Combat.Stop();
            next.Level = 0f; next.Target = 1f; next.FadeSpeed = Speed(fadeSeconds);
            _active = next;
            _currentMusic = id;
        }

        public void StopMusic(float fadeSeconds = 1f)
        {
            if (_active != null) { _active.Target = 0f; _active.FadeSpeed = Speed(fadeSeconds); }
            _currentMusic = MusicId.None;
        }

        public void SetCombatIntensity(float intensity01) => _combatTarget = Mathf.Clamp01(intensity01);

        public void Duck(float amount, float duration)
        {
            _duckTarget = 1f - Mathf.Clamp01(amount);
            _duckUntil = Time.unscaledTime + Mathf.Max(0f, duration);
        }

        // ---------- Update ----------

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;

            // Ducking: attack towards target, release after the hold time ends.
            float duckGoal = Time.unscaledTime < _duckUntil ? _duckTarget : 1f;
            float duckSpeed = duckGoal < _duckCurrent ? _duckAttack : 1f / Mathf.Max(0.01f, _duckRelease);
            _duckCurrent = Mathf.MoveTowards(_duckCurrent, duckGoal, duckSpeed * dt);

            _combatCurrent = Mathf.MoveTowards(_combatCurrent, _combatTarget, _combatLayerSmoothing * dt);

            UpdateDeck(_deckA, dt);
            UpdateDeck(_deckB, dt);

            for (int i = 0; i < _voices.Length; i++)
            {
                Voice v = _voices[i];
                if (!v.Source.isPlaying) { if (v.LoopKey != int.MinValue) v.LoopKey = int.MinValue; continue; }
                if (v.FadeOutSpeed > 0f)
                {
                    v.Source.volume -= v.FadeOutSpeed * dt;
                    if (v.Source.volume <= 0.001f) StopVoice(v);
                }
            }
        }

        private void UpdateDeck(Deck d, float dt)
        {
            if (!d.Explore.isPlaying && !d.Combat.isPlaying) return;
            d.Level = Mathf.MoveTowards(d.Level, d.Target, d.FadeSpeed * dt);
            float master = d.Level * d.BaseVolume * _duckCurrent;
            float c = d.HasCombat ? _combatCurrent : 0f;
            d.Explore.volume = master * Mathf.Lerp(1f, _exploreMinAtFullCombat, c);
            d.Combat.volume = master * c;
            if (d.Level <= 0f && d.Target <= 0f) StopDeck(d);
        }

        // ---------- Helpers ----------

        private void BuildPool()
        {
            _voices = new Voice[Mathf.Max(1, _poolSize)];
            for (int i = 0; i < _voices.Length; i++)
            {
                var go = new GameObject("SfxVoice" + i);
                go.transform.SetParent(transform, false);
                var src = go.AddComponent<AudioSource>();
                src.playOnAwake = false; src.spatialBlend = 0f;
                _voices[i] = new Voice { Source = src };
            }
        }

        private Deck BuildDeck(string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var d = new Deck { Explore = go.AddComponent<AudioSource>(), Combat = go.AddComponent<AudioSource>() };
            foreach (var s in new[] { d.Explore, d.Combat })
            {
                s.playOnAwake = false; s.spatialBlend = 0f; s.outputAudioMixerGroup = _musicGroup; s.ignoreListenerPause = false;
            }
            return d;
        }

        private Voice Acquire()
        {
            Voice oldest = null;
            for (int i = 0; i < _voices.Length; i++)
            {
                Voice v = _voices[i];
                if (!v.Source.isPlaying) return v;
                if (v.LoopKey != int.MinValue) continue;
                if (oldest == null || v.StartTime < oldest.StartTime) oldest = v;
            }
            if (oldest != null) oldest.Source.Stop();
            return oldest;
        }

        private void Configure(Voice v, AudioClip clip, AudioBus bus, float volume, float pitch, bool loop, float pan, double now)
        {
            AudioSource s = v.Source;
            s.clip = clip; s.loop = loop; s.volume = volume; s.pitch = pitch; s.panStereo = pan;
            s.outputAudioMixerGroup = GroupFor(bus);
            v.StartTime = now; v.BaseVolume = volume; v.FadeOutSpeed = 0f; v.LoopKey = int.MinValue;
            s.Play();
        }

        private static void StopVoice(Voice v) { v.Source.Stop(); v.LoopKey = int.MinValue; v.FadeOutSpeed = 0f; }

        private static void StopDeck(Deck d) { d.Explore.Stop(); d.Combat.Stop(); d.Level = 0f; d.Target = 0f; }

        private static float Speed(float seconds) => 1f / Mathf.Max(0.01f, seconds);

        private AudioMixerGroup GroupFor(AudioBus bus)
        {
            switch (bus)
            {
                case AudioBus.Ui: return _uiGroup;
                case AudioBus.Voice: return _voiceGroup;
                case AudioBus.Ambience: return _ambienceGroup;
                case AudioBus.Music: return _musicGroup;
                default: return _sfxGroup;
            }
        }

        private float Jitter(float range) => range <= 0f ? 0f : ((float)_rng.NextDouble() * 2f - 1f) * range;

        private float PanFor(float worldX)
        {
            if (_listener == null)
            {
                Camera cam = Camera.main;
                if (cam == null) return 0f;
                _listener = cam.transform;
            }
            return Mathf.Clamp((worldX - _listener.position.x) / Mathf.Max(0.01f, _panRange), -1f, 1f) * _maxPan;
        }
    }
}
