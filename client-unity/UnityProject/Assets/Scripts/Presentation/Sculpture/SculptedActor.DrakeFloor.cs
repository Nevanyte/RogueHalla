using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Seats the drake's posed feet on the same pitched floor as the other actors.</summary>
    internal sealed partial class SculptedActor
    {
        // Pose-only correction, after the fresh clip / stride sample. Never
        // accumulate corrections and never lift a collapsing defeat pose.
        void ClearDrakeContact(bool dead)
        {
            if (dead || _field == null || _field.info.id != "AshDrake") return;
            var legs = _field.info.soles;
            if (legs == null || legs.Length != 4) return;
            var ground = _face.worldToLocalMatrix;
            foreach (var leg in legs)
            {
                if (leg?.joints == null || leg.joints.Length == 0 || leg.probes == null) continue;
                float low = float.PositiveInfinity;
                foreach (var probe in leg.probes)
                {
                    if (probe?.points == null || probe.bone < 0 || probe.bone >= _joints.Length) continue;
                    var m = ground * _joints[probe.bone].localToWorldMatrix;
                    foreach (var p in probe.points)
                        low = Mathf.Min(low, m.m10*p.x + m.m11*p.y + m.m12*p.z + m.m13);
                }
                int hip = leg.joints[0];
                if (low < .0015f && hip >= 0 && hip < _joints.Length)
                {
                    float lift = Mathf.Min(.12f, .0015f - low);
                    _joints[hip].position += _face.TransformVector(0, lift, 0);
                }
            }
        }
    }
}
