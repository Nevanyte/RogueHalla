using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Presentation-only weight response to already displayed velocity and heading.</summary>
    public struct HeroBodyMotion
    {
        bool _ready;
        Vector3 _velocity, _acceleration, _tilt;
        float _heading, _turn;

        public void Reset()
        {
            _ready = false;
            _velocity = _acceleration = _tilt = Vector3.zero;
            _heading = _turn = 0;
        }

        static bool Finite(float x) => !float.IsNaN(x) && !float.IsInfinity(x);

        // Angles are yaw, pitch, roll in degrees in the current facing basis.
        // This cannot move the actor or delay its supplied facing.
        public Vector3 Step(int role, Vector3 velocity, float heading, float dt, bool cut)
        {
            velocity.y = 0;
            if (cut || !Finite(velocity.sqrMagnitude) || !Finite(heading) || !Finite(dt) || dt > .12f || dt < 0)
            {
                Reset();
                return Vector3.zero;
            }
            if (!_ready)
            {
                _ready = true;
                _velocity = velocity;
                _heading = heading;
                return Vector3.zero;
            }
            if (dt <= .0001f) return _tilt;

            float follow = 1 - Mathf.Exp(-dt * 16);
            Vector3 raw = (velocity - _velocity) / dt;
            if (raw.sqrMagnitude < .25f) raw = Vector3.zero;
            raw = Vector3.ClampMagnitude(raw, 14);
            _acceleration = Vector3.LerpUnclamped(_acceleration, raw, follow);

            // Only a stationary change contributes to the pivot. Large single-sample
            // changes may be a correction, so they never produce an invented turn.
            float delta = Mathf.DeltaAngle(_heading * Mathf.Rad2Deg, heading * Mathf.Rad2Deg);
            if (velocity.sqrMagnitude <= .0625f && _velocity.sqrMagnitude <= .0625f && Mathf.Abs(delta) <= 100)
                _turn = Mathf.Clamp(_turn * Mathf.Exp(-dt * 12) + delta, -26, 26);
            else _turn = 0;

            var facing = Quaternion.Euler(0, 90 + heading * Mathf.Rad2Deg, 0);
            Vector3 local = Quaternion.Inverse(facing) * _acceleration;
            float mass = role switch { 0 => 1f, 1 => .88f, 2 => 1.06f, 3 => .78f, 4 => .96f, _ => 1f };
            _tilt = new Vector3(-_turn * .21f, local.z * .36f, -local.x * .29f - _turn * .035f) * mass;
            _tilt = new Vector3(Mathf.Clamp(_tilt.x, -6, 6), Mathf.Clamp(_tilt.y, -5, 5),
                Mathf.Clamp(_tilt.z, -4, 4));
            _velocity = velocity;
            _heading = heading;
            return _tilt;
        }
    }

    internal sealed partial class SculptedActor
    {
        HeroBodyMotion _bodyMotion;

        // Run after the foot solver and the optional carry overlay. Only a freshly
        // sampled free pose is eligible. Every other presentation owns its own body.
        void BodyTransitionFrame(float now, float dt, bool cut, bool dead, bool reduced, float hidden, float opacity)
        {
            // A discontinuity discards an unfinished blend. A newly lifted
            // reduced setting can still start from its fixed guard.
            if (cut && _resumeTime > 0) _resumeTime = -1;
            ResumeLook(dt, reduced, !dead && hidden >= .99f && opacity >= .99f);
            if (_hero == null || _stride == null || dead || reduced || cut || hidden < .99f || opacity < .99f ||
                (Pose != "Idle" && Pose != "Walk" && Pose != "Run") ||
                (_arm != null && now < _cueEnd) || _cast != CastPhase.None)
            {
                ForgetWatch();
                _bodyMotion.Reset();
                return;
            }
            var chest = _stride.chest;
            var head = _stride.head;
            var spine = chest ? chest.parent : null;
            if (!spine || !head)
            {
                ForgetWatch();
                _bodyMotion.Reset();
                return;
            }
            Vector3 tilt = _bodyMotion.Step(_hero.identity, _velocity, Heading, dt, false);
            Watch(dt, spine, head, tilt);
            if (tilt.sqrMagnitude < .000001f) return;
            Quaternion look = head.rotation;
            Quaternion turn = Quaternion.AngleAxis(tilt.x, _face.up) *
                Quaternion.AngleAxis(tilt.y, _face.right) * Quaternion.AngleAxis(tilt.z, _face.forward);
            spine.rotation = turn * spine.rotation;
            head.rotation = Quaternion.Slerp(head.rotation, look, .86f);
        }
    }
}
