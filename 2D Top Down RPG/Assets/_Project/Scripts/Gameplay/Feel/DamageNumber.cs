using EmberWick.Roguelite.Core;
using TMPro;
using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>Pooled world-space damage text. Floats up with ease-out, fades at the end, punches in scale on (re)stack.</summary>
    public sealed class DamageNumber : MonoBehaviour, IPoolable
    {
        [SerializeField] private TMP_Text _text;

        private readonly char[] _chars = new char[DamageNumberFormatter.BufferSize];
        private Vector3 _origin;
        private float _riseDistance, _lifetime, _fade, _punchAmount, _punchDuration;
        private float _age, _punchAge, _baseScale;
        private Color _color;
        private bool _active;

        /// <summary>Incremented per spawn so the spawner can detect that a recycled instance no longer belongs to a stack.</summary>
        public int Token { get; private set; }
        public bool IsActive => _active;

        public void Begin(int token, Vector3 origin, int amount, in DamageNumberStyle style, FeelSettings settings)
        {
            Token = token;
            _origin = origin;
            _riseDistance = settings.DamageRiseDistance;
            _lifetime = settings.DamageLifetime;
            _fade = settings.DamageFadeDuration;
            _punchAmount = settings.DamagePunchScale;
            _punchDuration = settings.DamagePunchDuration;
            _age = 0f;
            _active = true;
            Apply(amount, style);
            Tick(0f);
        }

        /// <summary>Updates the text after a merge: restarts the punch and extends life.</summary>
        public void Restack(int amount, in DamageNumberStyle style)
        {
            _age = Mathf.Min(_age, _lifetime - _fade);
            Apply(amount, style);
        }

        private void Apply(int amount, in DamageNumberStyle style)
        {
            int len = DamageNumberFormatter.Write(amount, _chars);
            _text.SetCharArray(_chars, 0, len);
            _color = style.Color;
            _baseScale = style.Scale;
            _text.color = _color;
            _punchAge = 0f;
        }

        private void Update() { if (_active) Tick(Time.unscaledDeltaTime); }

        private void Tick(float dt)
        {
            _age += dt;
            _punchAge += dt;
            if (_age >= _lifetime) { Finish(); return; }

            float rise = FeelMath.EaseOutCubic(_age / _lifetime) * _riseDistance;
            transform.position = _origin + new Vector3(0f, rise, 0f);

            float punchT = _punchDuration > 0f ? Mathf.Clamp01(_punchAge / _punchDuration) : 1f;
            float punch = _punchAmount * (1f - FeelMath.EaseOutQuad(punchT));
            float s = _baseScale * (1f + punch);
            transform.localScale = new Vector3(s, s, s);

            Color c = _color;
            c.a *= FeelMath.FadeAlpha(_age, _lifetime, _fade);
            _text.color = c;
        }

        private void Finish()
        {
            _active = false;
            if (Services.TryGet<IPoolService>(out IPoolService pool)) pool.Despawn(this);
            else gameObject.SetActive(false);
        }

        public void OnSpawned() { }
        public void OnDespawned() { _active = false; }
    }
}
