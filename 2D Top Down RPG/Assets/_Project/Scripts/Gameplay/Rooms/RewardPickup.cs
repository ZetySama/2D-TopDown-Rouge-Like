using DG.Tweening;
using EmberWick.Roguelite.Core;
using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>
    /// Placeholder room reward: rises from the floor, then is taken with the Interact key (E) while the player stands in
    /// range. Raises <see cref="RewardCollectedEvent"/>; real boon selection hooks in during Phase 4.
    /// Lives inside the room prefab (inactive until <see cref="Show"/>), so it is never spawned at runtime.
    /// </summary>
    public sealed class RewardPickup : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer _renderer;
        [SerializeField] private Transform _visual;
        [SerializeField] private RewardIconSet _icons;
        [Tooltip("Trigger collider; interaction range.")]
        [SerializeField] private Collider2D _trigger;
        [SerializeField, Min(0f)] private float _riseDuration = 0.6f;
        [SerializeField, Min(0f)] private float _riseDistance = 0.6f;

        private IInputService _input;
        private Tween _rise;
        private bool _inRange;
        private bool _collectable;
        private RewardType _type;
        private int _amount;
        private int _nodeId;

        public RewardType Type => _type;
        public int Amount => _amount;
        public bool IsCollectable => _collectable;

        private void OnEnable()
        {
            if (Services.TryGet(out _input)) _input.InteractPressed += OnInteract;
        }

        private void OnDisable()
        {
            if (_input != null) _input.InteractPressed -= OnInteract;
            _input = null;
            _rise?.Kill();
            _rise = null;
            _inRange = false;
        }

        /// <summary>Appears at <paramref name="position"/> and becomes collectable once risen.</summary>
        public void Show(RewardType type, int amount, int nodeId, Vector3 position)
        {
            _type = type;
            _amount = amount;
            _nodeId = nodeId;
            _collectable = false;
            _inRange = false;
            transform.position = position;
            gameObject.SetActive(true);
            if (_trigger != null) _trigger.enabled = true;

            Color tint = Color.white;
            if (_icons != null && _renderer != null)
            {
                _icons.TryGet(type, out Sprite sprite, out tint);
                if (sprite != null) _renderer.sprite = sprite;
            }
            if (_renderer != null) _renderer.color = tint;

            Transform visual = _visual != null ? _visual : transform;
            Vector3 end = visual.localPosition;
            visual.localPosition = end + Vector3.down * _riseDistance;
            _rise?.Kill();
            _rise = visual.DOLocalMove(end, _riseDuration).SetEase(Ease.OutBack).SetLink(gameObject).OnComplete(MarkCollectable);
        }

        public void Hide()
        {
            _collectable = false;
            gameObject.SetActive(false);
        }

        private void MarkCollectable() => _collectable = true;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.gameObject.layer == GameLayers.Player) _inRange = true;
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.gameObject.layer == GameLayers.Player) _inRange = false;
        }

        private void OnInteract()
        {
            if (!_collectable || !_inRange) return;
            Collect();
        }

        private void Collect()
        {
            if (Services.TryGet(out IAudioService audio)) audio.PlaySfx(SfxFor(_type), transform.position);
            EventBus<RewardCollectedEvent>.Raise(new RewardCollectedEvent { Type = _type, Amount = _amount, NodeId = _nodeId });
            Hide();
        }

        private static SfxId SfxFor(RewardType type)
        {
            switch (type)
            {
                case RewardType.Gold: return SfxId.GoldPickup;
                case RewardType.Heal: return SfxId.Heal;
                default: return SfxId.ChestOpen;
            }
        }
    }
}
