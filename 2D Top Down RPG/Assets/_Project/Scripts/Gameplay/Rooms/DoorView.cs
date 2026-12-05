using DG.Tweening;
using EmberWick.Roguelite.Core;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>
    /// A room exit. In the forest rooms this is an architectural opening (ruin pillars, torches, a rune pedestal with the floating
    /// reward icon) closed by a thorn barrier while locked: the bushes grow from the ground on lock and shrink away with a dust puff
    /// on open. Also tells <see cref="IRunService"/> which exit the player picked. Locked exits keep a solid blocker.
    /// The optional single sprite (<c>_doorRenderer</c>) path is kept for the grey-box room template.
    /// </summary>
    public sealed class DoorView : MonoBehaviour
    {
        private enum Mode { Sealed, Exit, BiomeExit }

        [Header("Single sprite door (grey-box template only)")]
        [SerializeField] private SpriteRenderer _doorRenderer;
        [SerializeField] private Sprite _lockedSprite;
        [SerializeField] private Sprite _openSprite;
        [SerializeField] private Color _lockedColor = new Color(0.55f, 0.35f, 0.3f, 1f);
        [SerializeField] private Color _openColor = Color.white;
        [SerializeField, Range(0f, 1f)] private float _spriteSwapPoint = 0.5f;
        [SerializeField, Min(0f)] private float _punchStrength = 0.2f;

        [Header("Reward preview")]
        [SerializeField] private SpriteRenderer _iconRenderer;
        [SerializeField] private RewardIconSet _icons;
        [SerializeField, Range(0f, 1f)] private float _iconLockedAlpha = 0.55f;
        [SerializeField, Min(1f)] private float _iconOpenScale = 1.15f;
        [SerializeField, Min(0f)] private float _iconBobHeight = 0.14f;
        [SerializeField, Min(0.1f)] private float _iconBobPeriod = 1.8f;

        [Header("Thorn barrier")]
        [Tooltip("Bush sprites (pivot bottom) that grow from the ground while the exit is locked.")]
        [SerializeField] private SpriteRenderer[] _barrierSprites;
        [SerializeField] private Color _barrierColor = new Color(0.55f, 0.42f, 0.62f, 1f);
        [SerializeField, Range(0f, 0.5f)] private float _growStagger = 0.12f;
        [SerializeField, Range(0f, 1f)] private float _minWidthScale = 0.55f;
        [SerializeField] private ParticleSystem _dust;

        [Header("Gate art")]
        [Tooltip("Renderer of the composed gate (two towers + lintel built from MysticWoods stone).")]
        [SerializeField] private SpriteRenderer _gateRenderer;
        [Tooltip("Optional single gate sprite (e.g. a PixelLab castle gate). When set it replaces the composed gate art (GateArt).")]
        [SerializeField] private Sprite _gateSprite;
        [Tooltip("Hub dungeon entrance: no thorns, no blocker, no pedestal; the gate is just an open archway.")]
        [SerializeField] private bool _alwaysOpen;

        [Header("Architecture")]
        [Tooltip("Rune pedestal under the floating icon; hidden for sealed exits.")]
        [SerializeField] private GameObject _pedestal;
        [Tooltip("Warm light between the torches; only lit for exits that lead somewhere.")]
        [SerializeField] private Light2D _exitLight;

        [Header("Colliders")]
        [Tooltip("Solid collider that blocks the opening while locked.")]
        [SerializeField] private Collider2D _blocker;
        [Tooltip("Trigger collider the player walks into; enabled only while open.")]
        [SerializeField] private Collider2D _trigger;

        [Header("Animation")]
        [SerializeField, Min(0f)] private float _openDuration = 0.55f;
        [SerializeField, Min(0f)] private float _lockDuration = 0.5f;

        private Mode _mode = Mode.Sealed;
        private int _targetNodeId = -1;
        private bool _locked = true;
        private bool _used;
        private float _openness;
        private Color _iconTint = Color.white;
        private Vector3 _iconBasePosition;
        private Vector3 _iconBaseScale = Vector3.one;
        private Vector3[] _barrierBaseScales;
        private Tween _tween;
        private Tween _punch;
        private Tween _bob;
        private bool _cached;

        public bool IsLocked => _locked;
        public bool IsSealed => _mode == Mode.Sealed;
        public int TargetNodeId => _targetNodeId;

        private void Awake()
        {
            CacheBases();
            ApplyGateSprite();
            if (_alwaysOpen)
            {
                ApplyAlwaysOpen();
                return;
            }
            SetArchitecture(false);
            ApplyOpenness(0f);
        }

        /// <summary>Makes this exit a permanently open archway (hub dungeon entrance). Safe to call in Edit Mode.</summary>
        public void SetAlwaysOpen()
        {
            _alwaysOpen = true;
            ApplyAlwaysOpen();
        }

        private void ApplyGateSprite()
        {
            if (_gateRenderer != null && _gateSprite != null) _gateRenderer.sprite = _gateSprite;
        }

        private void ApplyAlwaysOpen()
        {
            CacheBases();
            _locked = false;
            if (_blocker != null) _blocker.enabled = false;
            if (_trigger != null) _trigger.enabled = false;
            if (_pedestal != null) _pedestal.SetActive(false);
            if (_exitLight != null) _exitLight.enabled = true;
            if (_iconRenderer != null) _iconRenderer.enabled = false;
            ApplyBarrier(0f);
        }

        private void OnEnable()
        {
            CacheBases();
            StartBob();
        }

        private void OnDisable()
        {
            _tween?.Kill();
            _punch?.Kill();
            _bob?.Kill();
            _tween = null;
            _punch = null;
            _bob = null;
            if (_iconRenderer != null && _cached) _iconRenderer.transform.localPosition = _iconBasePosition;
        }

        private void CacheBases()
        {
            if (_cached) return;
            _cached = true;
            if (_iconRenderer != null)
            {
                _iconBasePosition = _iconRenderer.transform.localPosition;
                _iconBaseScale = _iconRenderer.transform.localScale;
            }
            int n = _barrierSprites != null ? _barrierSprites.Length : 0;
            _barrierBaseScales = new Vector3[n];
            for (int i = 0; i < n; i++) _barrierBaseScales[i] = _barrierSprites[i] != null ? _barrierSprites[i].transform.localScale : Vector3.one;
        }

        /// <summary>Makes this exit lead to <paramref name="target"/> and shows its reward icon.</summary>
        public void Configure(RoomNode target)
        {
            _mode = Mode.Exit;
            _targetNodeId = target.Id;
            _used = false;
            SetIcon(target.Reward);
            SetArchitecture(true);
            SetLocked(true, false);
        }

        /// <summary>Turns this exit into the boss-room exit that advances to the next biome.</summary>
        public void ConfigureBiomeExit(RewardType icon)
        {
            _mode = Mode.BiomeExit;
            _targetNodeId = -1;
            _used = false;
            SetIcon(icon);
            SetArchitecture(true);
            SetLocked(true, false);
        }

        /// <summary>Permanently closed opening (socket without an exit): thorns stay, pedestal and light are off.</summary>
        public void Seal()
        {
            _mode = Mode.Sealed;
            _targetNodeId = -1;
            SetIcon(RewardType.None);
            SetArchitecture(false);
            SetLocked(true, false);
        }

        public void SetLocked(bool locked, bool animate)
        {
            if (_mode == Mode.Sealed) locked = true;
            bool changed = locked != _locked;
            _locked = locked;
            if (_blocker != null) _blocker.enabled = locked;
            if (_trigger != null) _trigger.enabled = !locked;
            float target = locked ? 0f : 1f;
            _tween?.Kill();
            _tween = null;
            if (!animate) { ApplyOpenness(target); return; }
            float duration = locked ? _lockDuration : _openDuration;
            _tween = DOTween.To(GetOpenness, ApplyOpenness, target, duration).SetEase(locked ? Ease.OutBack : Ease.InOutQuad).SetLink(gameObject);
            if (changed || locked) PlayDust();
            Punch();
        }

        /// <summary>Slam feedback used when an already-closed exit is locked on room entry.</summary>
        public void PlayLockSlam()
        {
            if (_mode == Mode.Sealed) return;
            SetLocked(true, true);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_locked || _used || _mode == Mode.Sealed || other.gameObject.layer != GameLayers.Player) return;
            if (!Services.TryGet(out IRunService run)) return;
            _used = true;
            bool accepted = _mode == Mode.BiomeExit ? CompleteBiome(run) : run.ChooseExit(_targetNodeId);
            if (!accepted) _used = false;
        }

        private static bool CompleteBiome(IRunService run)
        {
            run.CompleteBiome();
            return true;
        }

        private void SetArchitecture(bool active)
        {
            if (_pedestal != null) _pedestal.SetActive(active);
            if (_exitLight != null) _exitLight.enabled = active;
        }

        private void SetIcon(RewardType reward)
        {
            if (_iconRenderer == null) return;
            if (reward == RewardType.None || _icons == null)
            {
                _iconRenderer.enabled = false;
                return;
            }
            _icons.TryGet(reward, out Sprite sprite, out Color tint);
            _iconRenderer.sprite = sprite;
            _iconTint = tint;
            _iconRenderer.enabled = true;
        }

        private void StartBob()
        {
            _bob?.Kill();
            _bob = null;
            if (_iconRenderer == null || _iconBobHeight <= 0f) return;
            _iconRenderer.transform.localPosition = _iconBasePosition;
            _bob = _iconRenderer.transform.DOLocalMoveY(_iconBasePosition.y + _iconBobHeight, _iconBobPeriod * 0.5f)
                .SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetLink(gameObject);
        }

        private void PlayDust()
        {
            if (_dust == null) return;
            _dust.Clear();
            _dust.Play();
        }

        private float GetOpenness() => _openness;

        private void ApplyOpenness(float t)
        {
            _openness = t;
            if (_doorRenderer != null)
            {
                _doorRenderer.color = Color.Lerp(_lockedColor, _openColor, t);
                Sprite sprite = t >= _spriteSwapPoint ? _openSprite : _lockedSprite;
                if (sprite != null) _doorRenderer.sprite = sprite;
            }
            if (_iconRenderer != null)
            {
                Color c = _iconTint;
                c.a *= Mathf.Lerp(_iconLockedAlpha, 1f, Mathf.Clamp01(t));
                _iconRenderer.color = c;
                _iconRenderer.transform.localScale = _iconBaseScale * Mathf.Lerp(1f, _iconOpenScale, Mathf.Clamp01(t));
            }
            ApplyBarrier(Mathf.Clamp01(1f - t));
        }

        /// <summary>Thorns grow bottom-up with a small per-bush stagger; growth 1 = fully closed, 0 = gone.</summary>
        private void ApplyBarrier(float growth)
        {
            if (_barrierSprites == null || _barrierBaseScales == null) return;
            int n = _barrierSprites.Length;
            float span = Mathf.Max(0.01f, 1f - (n - 1) * _growStagger);
            for (int i = 0; i < n; i++)
            {
                SpriteRenderer sr = _barrierSprites[i];
                if (sr == null) continue;
                float s = Mathf.Clamp01((growth - i * _growStagger) / span);
                bool visible = s > 0.001f;
                if (sr.enabled != visible) sr.enabled = visible;
                if (!visible) continue;
                Vector3 b = _barrierBaseScales[i];
                sr.transform.localScale = new Vector3(b.x * Mathf.Lerp(_minWidthScale, 1f, s), b.y * s, b.z);
                Color c = _barrierColor;
                c.a = Mathf.Clamp01(s * 1.5f);
                sr.color = c;
            }
        }

        private void Punch()
        {
            if (_doorRenderer == null) return;
            _punch?.Kill(true);
            _punch = _doorRenderer.transform.DOPunchScale(Vector3.one * _punchStrength, _lockDuration).SetLink(gameObject);
        }
    }
}
