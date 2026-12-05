using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace EmberWick.Roguelite.UI
{
    /// <summary>
    /// Animated main menu background: sky + three parallax silhouette layers (far mountains, mid forest, near trees)
    /// generated as Texture2D at runtime, plus rising ember particles (pooled UI Images, no per-frame allocation).
    /// </summary>
    public sealed class MainMenuBackdrop : MonoBehaviour
    {
        public enum LayerKind { Sky = 0, Far = 1, Mid = 2, Near = 3 }

        public const int TexWidth = 256;
        public const int TexHeight = 144;
        private const int LayerCount = 4;

        [SerializeField] private RawImage[] _layers = new RawImage[0];
        [SerializeField] private float[] _scrollSpeeds = { 0f, 0.004f, 0.012f, 0.03f };
        [SerializeField] private float[] _mouseFactors = { 0f, 0.01f, 0.025f, 0.05f };
        [SerializeField] private Image[] _embers = new Image[0];
        [SerializeField] private float _emberRiseSpeed = 0.07f;
        [SerializeField] private float _emberSway = 0.015f;
        [SerializeField] private int _emberCount = 36;
        [SerializeField] private int _seed = 1337;

        private Texture2D[] _textures;
        private float[] _offsets;
        private float _mouseX;
        private float[] _ex, _ey, _speed, _phase, _freq;
        private RectTransform[] _emberRects;
        private System.Random _rng;
        private bool _ready;

        /// <summary>Creates layer RawImages and ember Images under this transform (editor bake or runtime fallback).</summary>
        public void Build(MainMenuTheme theme)
        {
            if (_layers != null && _layers.Length == LayerCount && _layers[0] != null) return;
            _layers = new RawImage[LayerCount];
            string[] names = { "Sky", "FarMountains", "MidForest", "NearTrees" };
            for (int i = 0; i < LayerCount; i++)
            {
                RectTransform rt = MainMenuUiKit.Stretch(names[i], transform);
                var raw = rt.gameObject.AddComponent<RawImage>();
                raw.raycastTarget = false;
                raw.color = Color.white;
                _layers[i] = raw;
            }
            RectTransform embersRoot = MainMenuUiKit.Stretch("Embers", transform);
            _embers = new Image[_emberCount];
            for (int i = 0; i < _emberCount; i++)
            {
                Image img = MainMenuUiKit.NewImage(embersRoot, "Ember" + i, theme != null ? theme.Pixel : null, MainMenuUiKit.Ember, false, false);
                var rt = (RectTransform)img.transform;
                rt.sizeDelta = new Vector2(2f, 2f);
                _embers[i] = img;
            }
            if (Application.isPlaying) Setup();
        }

        private void Awake() => Setup();

        private void Setup()
        {
            if (_ready || _layers == null || _layers.Length == 0 || _layers[0] == null) return;
            _ready = true;
            _textures = new Texture2D[LayerCount];
            _offsets = new float[LayerCount];
            for (int i = 0; i < _layers.Length && i < LayerCount; i++)
            {
                _textures[i] = CreateTexture((LayerKind)i, _seed + i * 101);
                _layers[i].texture = _textures[i];
            }
            InitEmbers();
        }

        private void OnDestroy()
        {
            if (_textures == null) return;
            for (int i = 0; i < _textures.Length; i++)
                if (_textures[i] != null) Destroy(_textures[i]);
        }

        private void InitEmbers()
        {
            int n = _embers.Length;
            _ex = new float[n]; _ey = new float[n]; _speed = new float[n]; _phase = new float[n]; _freq = new float[n];
            _emberRects = new RectTransform[n];
            _rng = new System.Random(_seed);
            for (int i = 0; i < n; i++)
            {
                _emberRects[i] = (RectTransform)_embers[i].transform;
                Respawn(i, true);
            }
        }

        private void Respawn(int i, bool randomHeight)
        {
            _ex[i] = (float)_rng.NextDouble();
            _ey[i] = randomHeight ? (float)_rng.NextDouble() : -0.03f;
            _speed[i] = (0.5f + (float)_rng.NextDouble()) * _emberRiseSpeed;
            _phase[i] = (float)_rng.NextDouble() * 6.2831f;
            _freq[i] = 0.6f + (float)_rng.NextDouble() * 1.4f;
            float size = _rng.NextDouble() < 0.25 ? 3f : 2f;
            _emberRects[i].sizeDelta = new Vector2(size, size);
            _embers[i].color = _rng.NextDouble() < 0.3 ? MainMenuUiKit.Gold : MainMenuUiKit.Ember;
        }

        private void Update()
        {
            if (!_ready) return;
            float dt = Time.unscaledDeltaTime;
            float t = Time.unscaledTime;

            float targetX = 0f;
            Mouse mouse = Mouse.current;
            if (mouse != null && Screen.width > 0) targetX = mouse.position.ReadValue().x / Screen.width - 0.5f;
            _mouseX = Mathf.Lerp(_mouseX, targetX, Mathf.Clamp01(dt * 3f));

            for (int i = 0; i < _layers.Length; i++)
            {
                _offsets[i] = Mathf.Repeat(_offsets[i] + _scrollSpeeds[i] * dt, 1f);
                _layers[i].uvRect = new Rect(_offsets[i] + _mouseX * _mouseFactors[i], 0f, 1f, 1f);
            }

            for (int i = 0; i < _embers.Length; i++)
            {
                _ey[i] += _speed[i] * dt;
                if (_ey[i] > 1.03f) Respawn(i, false);
                float x = _ex[i] + Mathf.Sin(t * _freq[i] + _phase[i]) * _emberSway;
                var p = new Vector2(x, _ey[i]);
                _emberRects[i].anchorMin = p;
                _emberRects[i].anchorMax = p;
                _emberRects[i].anchoredPosition = Vector2.zero;
                Color c = _embers[i].color;
                c.a = Mathf.Clamp01(1f - _ey[i]) * (0.55f + 0.45f * Mathf.Sin(t * 5f + _phase[i]));
                _embers[i].color = c;
            }
        }

        // ---- Texture generation (pure; also used by tests) --------------------------------

        private static Texture2D CreateTexture(LayerKind kind, int seed)
        {
            var tex = new Texture2D(TexWidth, TexHeight, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Repeat,
                name = "MenuBackdrop_" + kind
            };
            tex.SetPixels32(GeneratePixels(kind, TexWidth, TexHeight, seed));
            tex.Apply(false, true);
            return tex;
        }

        /// <summary>Pixel data of a layer. Horizontally seamless (periodic functions / wrapped tree columns).</summary>
        public static Color32[] GeneratePixels(LayerKind kind, int w, int h, int seed)
        {
            var px = new Color32[w * h];
            switch (kind)
            {
                case LayerKind.Sky: FillSky(px, w, h, seed); break;
                case LayerKind.Far: FillFar(px, w, h); break;
                case LayerKind.Mid: FillTrees(px, w, h, seed, 22, 0.20f, 0.18f, 0.12f, 0.30f, new Color32(0x24, 0x1A, 0x2C, 255)); break;
                default: FillTrees(px, w, h, seed, 7, 0.0f, 0.75f, 0.55f, 0.18f, new Color32(0x10, 0x0B, 0x15, 255)); break;
            }
            return px;
        }

        private static void FillSky(Color32[] px, int w, int h, int seed)
        {
            Color top = new Color(0.06f, 0.04f, 0.09f);
            Color mid = new Color(0.17f, 0.08f, 0.15f);
            Color horizon = new Color(0.50f, 0.20f, 0.12f);
            for (int y = 0; y < h; y++)
            {
                float t = y / (float)(h - 1);
                Color c = t > 0.45f ? Color.Lerp(mid, top, (t - 0.45f) / 0.55f) : Color.Lerp(horizon, mid, t / 0.45f);
                for (int x = 0; x < w; x++) px[y * w + x] = c;
            }
            var rng = new System.Random(seed);
            for (int i = 0; i < 40; i++)
            {
                int x = rng.Next(w);
                int y = (int)(h * (0.55f + 0.43f * (float)rng.NextDouble()));
                byte v = (byte)rng.Next(120, 220);
                px[y * w + x] = new Color32(v, (byte)(v * 0.9f), (byte)(v * 0.8f), 255);
            }
        }

        private static void FillFar(Color32[] px, int w, int h)
        {
            var body = new Color32(0x2B, 0x1B, 0x33, 255);
            var rim = new Color32(0x4A, 0x2C, 0x3E, 255);
            const float Tau = 6.2831853f;
            for (int x = 0; x < w; x++)
            {
                float u = x / (float)w;
                float height = h * 0.34f + h * 0.10f * Mathf.Sin(Tau * 3f * u) + h * 0.06f * Mathf.Sin(Tau * 7f * u + 1.3f) + h * 0.03f * Mathf.Sin(Tau * 13f * u + 0.4f);
                int top = Mathf.Clamp(Mathf.RoundToInt(height), 1, h - 1);
                for (int y = 0; y < top; y++) px[y * w + x] = y >= top - 1 ? rim : body;
            }
        }

        /// <summary>Pine silhouettes. <paramref name="groundFrac"/> ground height, heights as fractions of h.</summary>
        private static void FillTrees(Color32[] px, int w, int h, int seed, int count, float groundFrac, float heightFrac,
            float heightVar, float halfWidthFrac, Color32 color)
        {
            var top = new int[w];
            int ground = Mathf.RoundToInt(h * groundFrac);
            for (int x = 0; x < w; x++) top[x] = ground;
            var rng = new System.Random(seed);
            bool near = groundFrac <= 0f;
            for (int i = 0; i < count; i++)
            {
                float cx = (i + 0.5f + ((float)rng.NextDouble() - 0.5f) * 0.6f) * w / count;
                float ht = h * (heightFrac + ((float)rng.NextDouble() - 0.5f) * heightVar);
                float hw = ht * halfWidthFrac;
                int reach = Mathf.CeilToInt(hw);
                for (int dx = -reach; dx <= reach; dx++)
                {
                    float cone = ht * (1f - Mathf.Abs(dx) / hw);
                    cone -= (cone % 5f) * 0.35f;
                    int xx = ((Mathf.RoundToInt(cx) + dx) % w + w) % w;
                    int value = ground + Mathf.RoundToInt(cone);
                    if (value > top[xx]) top[xx] = value;
                }
                if (near)
                {
                    int trunk = Mathf.RoundToInt(cx);
                    for (int dx = -2; dx <= 2; dx++)
                    {
                        int xx = ((trunk + dx) % w + w) % w;
                        top[xx] = Mathf.Max(top[xx], Mathf.RoundToInt(h * 0.9f));
                    }
                }
            }
            for (int x = 0; x < w; x++)
            {
                int t = Mathf.Clamp(top[x], 0, h);
                for (int y = 0; y < t; y++) px[y * w + x] = color;
            }
        }
    }
}
