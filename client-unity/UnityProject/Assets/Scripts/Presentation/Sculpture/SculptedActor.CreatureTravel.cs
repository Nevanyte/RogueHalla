using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Keep feet and carried weapons clear during interruptions and blend the zombie’s delivered cues.</summary>
    internal sealed partial class SculptedActor
    {
        // A return can blend across the floor even when both endpoint poses clear it.
        // Lift a planted hip or rotate the whole held assembly at its shoulder.
        void ClearReturnFloor()
        {
            var ground = _face.worldToLocalMatrix;
            var legs = _travel.Legs;
            foreach (var leg in legs)
            {
                float lowest = float.PositiveInfinity;
                foreach (var probe in leg.probes)
                {
                    var m = ground * _joints[probe.bone].localToWorldMatrix;
                    foreach (var point in probe.points)
                        lowest = Mathf.Min(lowest, m.m10 * point.x + m.m11 * point.y + m.m12 * point.z + m.m13);
                }
                if (lowest < .0015f)
                    _joints[leg.joints[0]].position += _face.up * Mathf.Min(.17f, .0015f - lowest);
            }
            var clearance = _travel.ReturnClearance;
            if (clearance == null || clearance.probes == null) return;
            var pivot = _joints[clearance.pivot];
            for (int pass = 0; pass < 3; pass++)
            {
                float lowest = float.PositiveInfinity;
                Vector3 tip = Vector3.zero;
                foreach (var probe in clearance.probes)
                {
                    var m = ground * _joints[probe.bone].localToWorldMatrix;
                    foreach (var point in probe.points)
                    {
                        var p = m.MultiplyPoint3x4(point);
                        if (p.y < lowest) { lowest = p.y; tip = p; }
                    }
                }
                if (lowest >= .0015f) break;
                var origin = ground.MultiplyPoint3x4(pivot.position);
                var radius = tip - origin;
                var axis = Vector3.Cross(radius, Vector3.up);
                if (axis.sqrMagnitude < .000001f) break;
                float length = radius.magnitude;
                float a = Mathf.Asin(Mathf.Clamp(radius.y / length, -1, 1));
                float b = Mathf.Asin(Mathf.Clamp((radius.y + .0015f - lowest) / length, -1, 1));
                float degrees = Mathf.Min(.12f, b - a) * Mathf.Rad2Deg;
                pivot.rotation = Quaternion.AngleAxis(degrees, _face.TransformDirection(axis.normalized)) * pivot.rotation;
            }
        }

        // Only a delivered windup may open this pose. Appearance from fog is never a spawn cue.
        int _zSpine, _zHead, _zRight, _zLeft;
        bool _zombie;

        void FindZombie()
        {
            if (_field.info.id != "Zombie") return;
            int Find(string label) => System.Array.IndexOf(_field.info.nodes, label);
            _zSpine = Find("Spine");
            _zHead = Find("Head");
            _zRight = Find("Shoulder 1");
            _zLeft = Find("Shoulder -1");
            _zombie = _zSpine >= 0 && _zHead >= 0 && _zRight >= 0 && _zLeft >= 0;
        }

        bool ShowZombieGather(float now, bool reduced)
        {
            var gather = _field.Find("Windup");
            if (gather == null || _motion == null) return false;
            float t = reduced ? 1 : Mathf.Clamp01((now - _began) / Mathf.Max(.001f, _prep));
            float intoSwing = Mathf.InverseLerp(.38f, 1, t);
            if (t < .70f)
            {
                // Use the first recoil of the authored gather. Its final keys loop to idle.
                Pose = gather.key;
                _field.Sample(gather, gather.duration * t, _joints);
                if (intoSwing > 0) CapturePose();
            }
            if (intoSwing > 0)
            {
                if (t >= .70f) Pose = _motion.key;
                float anticipation = Mathf.Max(0, _release - 1f / 30f) * intoSwing;
                _field.Sample(_motion, anticipation, _joints);
                if (t < .70f) MixPose(Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.38f, .70f, t)));
            }
            VaryZombie(Mathf.SmoothStep(0, 1, t * 3), intoSwing);
            return true;
        }

        static Quaternion MirrorHand(Quaternion q) => new Quaternion(q.x, -q.y, -q.z, q.w);

        // The observed facing and root never change. Alternate the leading hand,
        // then gather both shoulders and drive both palms forward for the third blow.
        void VaryZombie(float blend, float reach)
        {
            if (Ordinal == 0 || blend <= 0) return;
            var spine = _joints[_zSpine];
            var head = _joints[_zHead];
            var first = _joints[_zRight];
            var other = _joints[_zLeft];
            Quaternion lead = first.localRotation;
            if (Ordinal == 1)
            {
                first.localRotation = Quaternion.Slerp(lead, MirrorHand(other.localRotation), blend);
                other.localRotation = Quaternion.Slerp(other.localRotation, MirrorHand(lead), blend);
                spine.localRotation = Quaternion.Slerp(spine.localRotation, MirrorHand(spine.localRotation), blend);
                head.localRotation = Quaternion.Slerp(head.localRotation, MirrorHand(head.localRotation), blend);
                return;
            }
            float drive = Mathf.SmoothStep(0, 1, reach);
            var palms = Quaternion.AngleAxis(Mathf.Lerp(-4, -25, drive), Vector3.right) * lead;
            var straight = Quaternion.Slerp(spine.localRotation, MirrorHand(spine.localRotation), .5f);
            var dip = Quaternion.AngleAxis(Mathf.Lerp(-7, 3, drive), Vector3.right);
            spine.localRotation = Quaternion.Slerp(spine.localRotation, dip * straight, blend);
            first.localRotation = Quaternion.Slerp(lead, palms, blend);
            other.localRotation = Quaternion.Slerp(other.localRotation, MirrorHand(palms), blend);
        }

        // Blend the authored recovery into the tail of the original visual window.
        void ShowZombieReturn(float time)
        {
            float frame = time * 30;
            float last = _motion.frames - 1;
            float fade = Mathf.InverseLerp(15, last, frame);
            VaryZombie(1 - Mathf.SmoothStep(0, 1, fade), 1);
            if (frame <= 17) return;
            var recover = _field.Find("Recover");
            if (recover == null) return;
            CapturePose();
            _field.Sample(recover, Mathf.InverseLerp(17, last, frame) * recover.duration, _joints);
            MixPose(Mathf.SmoothStep(0, 1, Mathf.InverseLerp(17, 22, frame)));
            Pose = recover.key;
        }
    }
}
