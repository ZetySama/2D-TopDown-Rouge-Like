using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>Dash ghost trail using a fixed internal pool of SpriteRenderers (created once in Awake). Unscaled time.</summary>
    public sealed class DashAfterImage : MonoBehaviour
    {
        private const int PoolSize = 8;

        [SerializeField] private FeelSettings _settings;
        [Tooltip("Optional. Falls back to the source renderer's material.")]
        [SerializeField] private Material _ghostMaterial;

        private SpriteRenderer[] _ghosts;
        private float[] _ages;
        private bool[] _alive;
        private SpriteRenderer _source;
        private GameObject _sourceOwner;
        private float _remaining;
        private float _spawnTimer;
        private int _spawned;
        private bool _dashing;

        private void Awake()
        {
            _ghosts = new SpriteRenderer[PoolSize];
            _ages = new float[PoolSize];
            _alive = new bool[PoolSize];
            for (int i = 0; i < PoolSize; i++)
            {
                GameObject go = new GameObject("DashGhost" + i);
                go.transform.SetParent(transform, false);
                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                if (_ghostMaterial != null) sr.sharedMaterial = _ghostMaterial;
                go.SetActive(false);
                _ghosts[i] = sr;
            }
            enabled = false;
        }

        /// <summary>Begins a trail for the given player for duration seconds (capped by ghost count).</summary>
        public void Begin(GameObject player, float duration)
        {
            if (player == null) return;
            if (_sourceOwner != player || _source == null)
            {
                _sourceOwner = player;
                _source = player.GetComponentInChildren<SpriteRenderer>();
            }
            if (_source == null) return;
            _remaining = duration;
            _spawned = 0;
            _spawnTimer = 0f;
            _dashing = true;
            enabled = true;
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (_dashing)
            {
                _remaining -= dt;
                _spawnTimer -= dt;
                if (_spawnTimer <= 0f && _spawned < _settings.GhostCount && _source != null)
                {
                    SpawnGhost();
                    _spawned++;
                    _spawnTimer = _settings.GhostInterval;
                }
                if (_remaining <= 0f || _spawned >= _settings.GhostCount) _dashing = false;
            }

            bool any = false;
            float life = _settings.GhostLifetime;
            Color tint = _settings.GhostColor;
            for (int i = 0; i < PoolSize; i++)
            {
                if (!_alive[i]) continue;
                _ages[i] += dt;
                if (_ages[i] >= life) { _alive[i] = false; _ghosts[i].gameObject.SetActive(false); continue; }
                Color c = tint;
                c.a = tint.a * (1f - _ages[i] / life);
                _ghosts[i].color = c;
                any = true;
            }
            if (!any && !_dashing) enabled = false;
        }

        private void SpawnGhost()
        {
            int slot = 0;
            float oldest = -1f;
            for (int i = 0; i < PoolSize; i++)
            {
                if (!_alive[i]) { slot = i; oldest = float.MaxValue; break; }
                if (_ages[i] > oldest) { oldest = _ages[i]; slot = i; }
            }
            SpriteRenderer g = _ghosts[slot];
            Transform t = _source.transform;
            g.transform.SetPositionAndRotation(t.position, t.rotation);
            g.transform.localScale = t.lossyScale;
            g.sprite = _source.sprite;
            g.flipX = _source.flipX;
            g.flipY = _source.flipY;
            g.sortingLayerID = _source.sortingLayerID;
            g.sortingOrder = _source.sortingOrder - 1;
            if (_ghostMaterial == null) g.sharedMaterial = _source.sharedMaterial;
            g.color = _settings.GhostColor;
            _ages[slot] = 0f;
            _alive[slot] = true;
            g.gameObject.SetActive(true);
        }
    }
}
