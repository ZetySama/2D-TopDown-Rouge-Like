using DG.Tweening;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>Arena look / layout for one boss phase.</summary>
    [System.Serializable]
    public struct BossArenaStep
    {
        public Color LightColor;
        [Min(0f)] public float LightIntensity;
        [Min(0f)] public float TweenSeconds;
        [Tooltip("Objects switched on when this phase starts (closing roots, ember floor).")]
        public GameObject[] Activate;
        [Tooltip("Objects switched off when this phase starts (broken pillars).")]
        public GameObject[] Deactivate;
    }

    /// <summary>
    /// Arena changes per boss phase (GDD 9.1): tweens the arena light and toggles pre-placed objects.
    /// Index = phase index; phases without a step are left unchanged.
    /// </summary>
    public sealed class BossArena : MonoBehaviour
    {
        [SerializeField] private Light2D _arenaLight;
        [SerializeField] private BossArenaStep[] _steps = System.Array.Empty<BossArenaStep>();

        private Tween _lightTween;

        private void OnDisable()
        {
            if (_lightTween != null) { _lightTween.Kill(); _lightTween = null; }
        }

        public void ApplyPhase(int phase)
        {
            if (_steps == null || phase < 0 || phase >= _steps.Length) return;
            BossArenaStep step = _steps[phase];
            Toggle(step.Activate, true);
            Toggle(step.Deactivate, false);
            if (_arenaLight == null) return;
            if (_lightTween != null) _lightTween.Kill();
            float duration = Mathf.Max(0.01f, step.TweenSeconds);
            Color from = _arenaLight.color;
            float fromIntensity = _arenaLight.intensity;
            _lightTween = DOVirtual.Float(0f, 1f, duration, t =>
            {
                _arenaLight.color = Color.Lerp(from, step.LightColor, t);
                _arenaLight.intensity = Mathf.Lerp(fromIntensity, step.LightIntensity, t);
            }).SetLink(gameObject);
        }

        private static void Toggle(GameObject[] objects, bool active)
        {
            if (objects == null) return;
            for (int i = 0; i < objects.Length; i++)
                if (objects[i] != null) objects[i].SetActive(active);
        }
    }
}
