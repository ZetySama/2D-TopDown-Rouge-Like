using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>Marks a doorway in a room prefab and holds its <see cref="DoorView"/>. RoomController assigns graph exits to sockets in order.</summary>
    public sealed class DoorSocket : MonoBehaviour
    {
        [SerializeField] private DoorView _door;

        public DoorView Door => _door;
        public Vector3 Position => transform.position;
    }
}
