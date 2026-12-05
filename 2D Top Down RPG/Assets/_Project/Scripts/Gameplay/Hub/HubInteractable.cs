using System;
using EmberWick.Roguelite.Core;
using UnityEngine;
using UnityEngine.Events;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>
    /// Hub object the player uses with the Interact key while standing in its trigger. Shows an <see cref="InteractPromptEvent"/>
    /// bubble in range and raises <see cref="Interacted"/> / the UnityEvent on press. Needs a trigger Collider2D.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class HubInteractable : MonoBehaviour
    {
        [Tooltip("Prompt text; empty uses the default interact text.")]
        [SerializeField] private string _promptText = string.Empty;
        [SerializeField] private Vector3 _promptOffset = new Vector3(0f, 1.2f, 0f);
        [SerializeField] private UnityEvent _onInteract = new UnityEvent();

        private IInputService _input;
        private bool _inRange;
        private int _inside;

        /// <summary>Raised when the player interacts while in range.</summary>
        public event Action Interacted;

        public bool InRange => _inRange;

        private void OnEnable()
        {
            if (Services.TryGet(out _input)) _input.InteractPressed += OnInteract;
        }

        private void OnDisable()
        {
            if (_input != null) _input.InteractPressed -= OnInteract;
            _input = null;
            _inside = 0;
            SetInRange(false);
        }

        // Counted: a wide (box) trigger can be entered by several player colliders; the prompt stays until the last one leaves.
        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.gameObject.layer != GameLayers.Player) return;
            _inside++;
            SetInRange(true);
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.gameObject.layer != GameLayers.Player || _inside == 0) return;
            _inside--;
            if (_inside == 0) SetInRange(false);
        }

        private void SetInRange(bool value)
        {
            if (_inRange == value) return;
            _inRange = value;
            EventBus<InteractPromptEvent>.Raise(new InteractPromptEvent
            {
                Visible = value,
                Text = _promptText,
                WorldPosition = transform.position + _promptOffset
            });
        }

        private void OnInteract()
        {
            if (!_inRange) return;
            Interacted?.Invoke();
            _onInteract.Invoke();
        }
    }
}
