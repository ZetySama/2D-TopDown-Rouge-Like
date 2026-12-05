namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>
    /// One-shot marker: after a suspended run is restored its current room was already cleared, so
    /// <see cref="RoomController.Begin"/> opens the doors instead of starting the waves again.
    /// </summary>
    public static class RoomResume
    {
        private static int _clearedNodeId = -1;

        public static void MarkCleared(int nodeId) => _clearedNodeId = nodeId;

        public static void Clear() => _clearedNodeId = -1;

        /// <summary>True once for the marked node.</summary>
        public static bool ConsumeCleared(int nodeId)
        {
            if (_clearedNodeId < 0 || _clearedNodeId != nodeId) return false;
            _clearedNodeId = -1;
            return true;
        }
    }
}
