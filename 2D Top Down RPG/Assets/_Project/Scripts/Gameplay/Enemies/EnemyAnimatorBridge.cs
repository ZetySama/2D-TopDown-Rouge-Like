using EmberWick.Roguelite.Core;
using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>
    /// Maps EnemyBrain state to Animator states. CONTRACT state names: "&lt;anim&gt;_&lt;dir&gt;" with anim idle, move, telegraph, attack, hurt,
    /// death and optional stun (falls back to hurt), dir s/e/n. When a directional state is missing it falls back to east, then to the
    /// legacy single-direction name "&lt;anim&gt;". Direction follows the target (else the body velocity); west is east with flipX.
    /// Without an Animator it only manages flipX.
    /// </summary>
    public sealed class EnemyAnimatorBridge : MonoBehaviour
    {
        private const int AnimCount = 7;
        private const int Idle = 0, Move = 1, Telegraph = 2, Attack = 3, Hurt = 4, Death = 5, Stun = 6;
        private const float MinVelocitySqr = 0.01f;

        private static readonly string[] AnimNames = { "idle", "move", "telegraph", "attack", "hurt", "death", "stun" };
        private static readonly string[] DirSuffix = { "_s", "_e", "_n" };
        private static readonly int[,] DirHashes = BuildDirHashes();
        private static readonly int[] LegacyHashes = BuildLegacyHashes();

        [SerializeField] private EnemyBrain _brain;
        [SerializeField] private Health _health;
        [SerializeField] private Animator _animator;
        [SerializeField] private SpriteRenderer _sprite;
        [SerializeField] private bool _artFacesRight = true;
        [SerializeField] private float _hurtDuration = 0.2f;
        [SerializeField] private float _crossFade;

        private readonly int[] _dirMask = new int[AnimCount];
        private readonly bool[] _hasLegacy = new bool[AnimCount];
        private bool _statesChecked;
        private int _wanted = Idle;
        private int _currentAnim = -1;
        private int _currentDir = -2;
        private EnemyDir _dir = EnemyDir.South;
        private float _hurtTimer;

        private void Awake()
        {
            if (_brain == null) _brain = GetComponentInParent<EnemyBrain>();
            if (_health == null) _health = GetComponentInParent<Health>();
            if (_animator == null) _animator = GetComponentInChildren<Animator>(true);
            if (_sprite == null) _sprite = GetComponentInChildren<SpriteRenderer>(true);
        }

        private void OnEnable()
        {
            _brain.StateChanged += OnStateChanged;
            _health.Damaged += OnDamaged;
            _wanted = Idle;
            _currentAnim = -1;
            _currentDir = -2;
            _dir = EnemyDir.South;
            _hurtTimer = 0f;
        }

        private void OnDisable()
        {
            _brain.StateChanged -= OnStateChanged;
            _health.Damaged -= OnDamaged;
        }

        private void OnStateChanged(EnemyState from, EnemyState to)
        {
            _hurtTimer = 0f;
            _wanted = StateToAnim(to);
        }

        private void OnDamaged(DamageInfo info, DamageResult result)
        {
            if (!result.Applied || result.Killed) return;
            EnemyState s = _brain.State;
            if (s == EnemyState.Telegraph || s == EnemyState.Attack || s == EnemyState.Dead) return;
            _hurtTimer = _hurtDuration;
            _wanted = Hurt;
        }

        private void LateUpdate()
        {
            if (_brain.State != EnemyState.Dead) _dir = PickDirection();
            if (_animator == null)
            {
                ApplyFlip(-1);
                return;
            }

            if (_hurtTimer > 0f)
            {
                _hurtTimer -= Time.deltaTime;
                if (_hurtTimer <= 0f) _wanted = StateToAnim(_brain.State);
            }
            EnsureStatesChecked();

            int resolved = EnemyFacing.Resolve(_dir, _dirMask[ResolveAnim(_wanted)]);
            if (_wanted != _currentAnim || resolved != _currentDir) Play(_wanted, resolved);
            ApplyFlip(resolved);
        }

        private EnemyDir PickDirection()
        {
            if (_brain.HasTarget)
            {
                Vector2 to = _brain.TargetPosition - _brain.Position;
                return EnemyFacing.Select(to.x, to.y);
            }
            Rigidbody2D body = _brain.Body;
            if (body != null)
            {
                Vector2 v = body.linearVelocity;
                if (v.sqrMagnitude > MinVelocitySqr) return EnemyFacing.Select(v.x, v.y);
            }
            return _dir;
        }

        private void ApplyFlip(int resolvedDir)
        {
            if (_sprite == null) return;
            _sprite.flipX = EnemyFacing.ShouldFlip(resolvedDir, _brain.FacingRight, _artFacesRight);
        }

        private void EnsureStatesChecked()
        {
            if (_statesChecked) return;
            for (int a = 0; a < AnimCount; a++)
            {
                for (int d = 0; d < EnemyFacing.DirCount; d++)
                    if (_animator.HasState(0, DirHashes[a, d])) _dirMask[a] |= 1 << d;
                _hasLegacy[a] = _animator.HasState(0, LegacyHashes[a]);
            }
            _statesChecked = true;
        }

        /// <summary>Stun falls back to hurt when the controller has no stun state.</summary>
        private int ResolveAnim(int anim)
        {
            if (anim == Stun && _dirMask[Stun] == 0 && !_hasLegacy[Stun]) return Hurt;
            return anim;
        }

        private void Play(int anim, int resolvedDir)
        {
            _currentAnim = anim;
            _currentDir = resolvedDir;
            int real = ResolveAnim(anim);
            int hash;
            if (resolvedDir >= 0) hash = DirHashes[real, resolvedDir];
            else if (_hasLegacy[real]) hash = LegacyHashes[real];
            else return;
            _animator.CrossFadeInFixedTime(hash, _crossFade);
        }

        private static int StateToAnim(EnemyState state)
        {
            switch (state)
            {
                case EnemyState.Chase: return Move;
                case EnemyState.Telegraph: return Telegraph;
                case EnemyState.Attack: return Attack;
                case EnemyState.Stunned: return Stun;
                case EnemyState.Dead: return Death;
                default: return Idle;
            }
        }

        private static int[,] BuildDirHashes()
        {
            var hashes = new int[AnimCount, EnemyFacing.DirCount];
            for (int a = 0; a < AnimCount; a++)
                for (int d = 0; d < EnemyFacing.DirCount; d++)
                    hashes[a, d] = Animator.StringToHash(AnimNames[a] + DirSuffix[d]);
            return hashes;
        }

        private static int[] BuildLegacyHashes()
        {
            var hashes = new int[AnimCount];
            for (int a = 0; a < AnimCount; a++) hashes[a] = Animator.StringToHash(AnimNames[a]);
            return hashes;
        }
    }
}
