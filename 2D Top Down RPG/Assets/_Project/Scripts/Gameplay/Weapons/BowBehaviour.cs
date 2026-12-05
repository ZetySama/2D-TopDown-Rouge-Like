using UnityEngine;

namespace EmberWick.Roguelite.Gameplay
{
    /// <summary>
    /// Fast primary arrow; holding secondary charges a piercing shot. Releasing early fires a weaker arrow (above the
    /// minimum charge), a full charge can be held for a short window before it fizzles.
    /// </summary>
    public sealed class BowBehaviour : RangedBehaviourBase
    {
        private readonly float _chargeTime;
        private readonly float _chargeHold;
        private readonly float _minCharge;
        private bool _charging;
        private bool _held;
        private float _chargeStart;
        private float _fraction;

        public BowBehaviour(AttackDefinition primary, AttackDefinition special, float chargeTime, float chargeHold, float minChargeFraction)
            : base(primary, special)
        {
            _chargeTime = Mathf.Max(0.01f, chargeTime);
            _chargeHold = chargeHold;
            _minCharge = minChargeFraction;
        }

        public override bool IsCharging => _charging;
        public override float ChargeFraction => _fraction;
        public override bool IsFullyCharged => _charging && _fraction >= 1f;

        public override void SetSecondaryHeld(bool held) => _held = held;

        public override bool TrySecondary(float now)
        {
            Tick(now);
            if (Phase != WeaponPhase.Idle || SpecialDef == null) return false;
            _charging = true;
            _held = true;
            _chargeStart = now;
            _fraction = 0f;
            EnterPhase(WeaponPhase.Windup, now, now + _chargeTime / AttackSpeed, SpecialDef, true);
            return true;
        }

        public override void Tick(float now)
        {
            if (!_charging) { base.Tick(now); return; }
            float duration = _chargeTime / AttackSpeed;
            float elapsed = now - _chargeStart;
            _fraction = Mathf.Clamp01(elapsed / duration);
            if (!_held)
            {
                Release(now);
            }
            else if (_fraction >= 1f && elapsed - duration > _chargeHold)
            {
                Cancel();
            }
        }

        public override void Cancel()
        {
            _charging = false;
            _fraction = 0f;
            base.Cancel();
        }

        private void Release(float now)
        {
            float fraction = _fraction;
            _charging = false;
            _fraction = 0f;
            if (fraction < _minCharge) { base.Cancel(); return; }
            bool full = fraction >= 1f;
            float mult = full ? SpecialDef.DamageMultiplier : Mathf.Lerp(PrimaryDef.DamageMultiplier, SpecialDef.DamageMultiplier, fraction);
            var shot = new ShotRequest(full ? ShotKind.Charged : ShotKind.Primary, mult, fraction, full ? SpecialDef : PrimaryDef);
            Begin(SpecialDef, shot, true, now, false);
        }
    }
}
