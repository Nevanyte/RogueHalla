using Roguehalla.Net;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Small chest-only accents in the facing basis. No gameplay or equipment state.</summary>
    public static class HeroCarryArt
    {
        struct Profile
        {
            public float Yaw, Pitch, Roll, Lag, Load;
            public Profile(float yaw, float pitch, float roll, float lag, float load)
            { Yaw = yaw; Pitch = pitch; Roll = roll; Lag = lag; Load = load; }
        }

        static Profile Shape(WeaponId id) => id switch
        {
            WeaponId.Sword  => new Profile(4.1f, -1.8f, 2.1f, .00f, .63f),
            WeaponId.Bow    => new Profile(2.4f,  1.4f,-1.1f, .12f, .41f),
            WeaponId.Wand   => new Profile(-3.2f, 1.5f, 2.5f, .20f, .34f),
            WeaponId.Shield => new Profile(-4.8f,-2.6f,-2.8f,-.08f, .88f),
            WeaponId.Axe    => new Profile(-5.8f,-3.7f, 3.6f, .24f, 1.00f),
            WeaponId.Fists  => new Profile(5.0f,  2.0f,-3.2f, .04f, .54f),
            _ => default
        };

        // Yaw, pitch, roll in degrees. A negative change means no swap pulse.
        // The pulse begins and ends at zero; the selected weapon changes immediately.
        public static Vector3 Sample(int role, WeaponId weapon, float phase, float speed,
            WeaponId? previous, float change)
        {
            if ((byte)weapon >= 6 || !Finite(phase) || !Finite(speed) || !Finite(change)) return Vector3.zero;
            var a = Shape(weapon);
            var b = previous.HasValue && (byte)previous.Value < 6 ? Shape(previous.Value) : default;
            float mass = role switch { 0 => .96f, 1 => .91f, 2 => .88f, 3 => 1.08f, 4 => .94f, _ => 1f };
            float offset = role switch { 0 => .01f, 1 => -.03f, 2 => .035f, 3 => .025f, 4 => -.015f, _ => 0f };
            float stride = Mathf.SmoothStep(0, 1, (speed - .13f) / .92f);
            float t = 2 * Mathf.PI * (phase + a.Lag + offset);
            var tilt = new Vector3(a.Yaw * Mathf.Sin(t),
                a.Pitch * (.62f + .38f * Mathf.Cos(2 * t)), a.Roll * Mathf.Cos(t)) * stride;
            if (change >= 0 && change < 1)
            {
                float impulse = Mathf.Sin(Mathf.PI * change);
                impulse *= impulse;
                tilt += new Vector3((a.Yaw - b.Yaw) * .57f,
                    -(a.Load + b.Load) * .38f, (a.Roll - b.Roll) * .48f) * impulse;
            }
            tilt *= mass;
            return new Vector3(Mathf.Clamp(tilt.x, -8, 8), Mathf.Clamp(tilt.y, -5, 5), Mathf.Clamp(tilt.z, -6, 6));
        }

        static bool Finite(float f) => !float.IsNaN(f) && !float.IsInfinity(f);
    }

    internal sealed partial class SculptedActor
    {
        const float CarrySettle = .18f; // presentation only, never a weapon equip delay
        float _gripChangedAt = -20;
        bool _carryPending;
        WeaponId? _carryFrom;

        void ClearCarryChange()
        {
            _gripChangedAt = -20;
            _carryPending = false;
            _carryFrom = null;
        }

        void QueueCarryChange(WeaponId? before, WeaponId? after)
        {
            ClearCarryChange();
            if (!after.HasValue) return;
            _carryFrom = before;
            _carryPending = true;
        }

        // Called after fresh free-carry sampling and foot placement. A common ancestor
        // carries both hands and every weapon socket through the same rigid transform.
        // No limb, root, attack, target or animation clock is written here.
        void CarryFigure(float now, WeaponId? held, bool dead, bool reduced, bool cut, float hidden, float opacity)
        {
            if (_hero == null || _stride == null || !held.HasValue || dead || reduced || cut ||
                hidden < .99f || opacity < .99f ||
                (Pose != "Idle" && Pose != "Walk" && Pose != "Run") ||
                (_arm != null && now < _cueEnd) || _cast != CastPhase.None)
            {
                ClearCarryChange();
                return;
            }
            if (_carryPending) { _carryPending = false; _gripChangedAt = now; }
            float change = _gripChangedAt < 0 ? -1 : (now - _gripChangedAt) / CarrySettle;
            if (change >= 1 || change < 0) { ClearCarryChange(); change = -1; }
            var chest = _stride.chest;
            var head = _stride.head;
            if (!chest || !head) { ClearCarryChange(); return; }
            Vector3 tilt = HeroCarryArt.Sample(_hero.identity, held.Value, _stride.feet.Phase,
                _velocity.magnitude, _carryFrom, change);
            if (tilt.sqrMagnitude < .000001f) return;
            Quaternion look = head.rotation;
            Quaternion turn = Quaternion.AngleAxis(tilt.x, _face.up) *
                Quaternion.AngleAxis(tilt.y, _face.right) * Quaternion.AngleAxis(tilt.z, _face.forward);
            chest.rotation = turn * chest.rotation;
            head.rotation = Quaternion.Slerp(head.rotation, look, .85f);
        }
    }
}
