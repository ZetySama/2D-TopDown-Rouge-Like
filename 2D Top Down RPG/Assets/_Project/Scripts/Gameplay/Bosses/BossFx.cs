using EmberWick.Roguelite.Core;
using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>Small service-backed helpers shared by boss components (camera shake, sfx, pooled vfx). All calls are no-ops without the service.</summary>
    public static class BossFx
    {
        public static void Shake(float strength, Vector2 direction)
        {
            if (strength > 0f && Services.TryGet(out ICameraFxService camera)) camera.Shake(strength, direction);
        }

        public static void ZoomPunch(float amount, float duration)
        {
            if (amount > 0f && Services.TryGet(out ICameraFxService camera)) camera.ZoomPunch(amount, duration);
        }

        public static void PlaySfx(SfxId id, Vector3 position)
        {
            if (Services.TryGet(out IAudioService audio)) audio.PlaySfx(id, position);
        }

        public static void SpawnVfx(PooledVfx prefab, Vector3 position)
        {
            if (prefab != null && Services.TryGet(out IPoolService pool)) pool.Spawn(prefab, position, Quaternion.identity);
        }
    }
}
