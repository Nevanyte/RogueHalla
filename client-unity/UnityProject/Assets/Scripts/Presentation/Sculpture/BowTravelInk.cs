using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Small, travel-led counterturn in the uncommitted part of a bow return.</summary>
    internal struct BowTravelInk
    {
        const float Protected = 2f / 30f;
        const float MaxTurn = 10f;
        const float SideRate = 7f;
        bool _valid;
        float _cue, _sample, _last, _side;

        internal static float Envelope(float time, float release, float duration)
        {
            float start = release + Protected;
            if (time <= start || time >= duration || duration <= start) return 0f;
            float p = Mathf.Clamp01((time - start) / (duration - start));
            float s = Mathf.Sin(Mathf.PI * p);
            return s * s;
        }

        internal static float Side(Vector3 travel)
        {
            float speed = Mathf.Sqrt(travel.x * travel.x + travel.z * travel.z);
            if (speed < .001f) return 0f;
            float weight = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.35f, 2.5f, speed));
            return Mathf.Clamp(travel.x / speed, -1f, 1f) * weight;
        }

        internal float Turn(float now, float cue, float time, float release, float duration, Vector3 travel)
        {
            float envelope = Envelope(time, release, duration);
            if (envelope <= 0f)
            {
                _valid = false;
                return 0f;
            }
            float dt = now - _last;
            if (!_valid || cue != _cue || time < _sample || dt < 0f || dt > .12f)
            {
                _side = 0f;
                _valid = true;
            }
            else if (dt > 0f)
                _side = Mathf.MoveTowards(_side, Side(travel), SideRate * dt);
            _cue = cue;
            _sample = time;
            _last = now;
            return MaxTurn * envelope * _side;
        }

        // Call immediately after Show. The fresh sample is the entire input pose.
        // The hand, grip, bow, string and nock all inherit the same rigid turn.
        internal void Apply(WeaponPose pose, float now, float cue, float time,
            float release, float duration, Vector3 travel)
        {
            float angle = Turn(now, cue, time, release, duration, travel);
            if (angle == 0f || pose.chest == null) return;
            Transform head = pose.head;
            Quaternion gaze = head != null ? head.rotation : Quaternion.identity;
            pose.chest.rotation = Quaternion.AngleAxis(angle, pose.root.up) * pose.chest.rotation;
            if (head != null) head.rotation = gaze;
        }
    }
}
