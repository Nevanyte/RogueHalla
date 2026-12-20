using UnityEngine;

namespace Roguehalla.Client
{
    // P59's actual sole probes, one state per terminal limb. A quadruped may
    // land a diagonal pair together; the bounded queue accepts at most two.
    /// <summary>Samples the supporting feet of a posed creature before painting its tracks.</summary>
    internal sealed class CreaturePawContacts
    {
        sealed class Limb
        {
            internal int bone;
            internal Vector3[] points;
            internal Vector3 forward;
            internal bool right, pending;
            internal FootContactLatch latch;
            internal float touch, lift;
            internal FootPlant plant;
        }
        readonly Limb[] limbs;
        readonly Transform[] joints;
        readonly PawShape shape;
        int cursor, taken;

        internal CreaturePawContacts(PawProfiles.Profile profile, FieldRig field,
            Transform[] joints, CreatureTravel travel, Transform face)
        {
            this.joints = joints;
            shape = profile.shape;
            var legs = travel?.Legs;
            // Airborne, unresolved, missing or mismatched geometry cannot
            // produce a ground mark. Never fall back to a humanoid footprint.
            if (shape == PawShape.Boot || field == null || joints == null || face == null ||
                legs == null || legs.Length != profile.limbs.Length) return;
            var result = new Limb[legs.Length];
            for (int i = 0; i < legs.Length; i++)
            {
                var leg = legs[i]; var spec = profile.limbs[i];
                if (leg?.joints == null || leg.joints.Length == 0 || leg.probes == null) return;
                int bone = leg.joints[leg.joints.Length - 1];
                if (field.info == null || field.info.nodes == null || bone < 0 ||
                    bone >= joints.Length || bone >= field.info.nodes.Length ||
                    !joints[bone] || field.info.nodes[bone] != spec.bone) return;
                FieldRig.Support sole = null;
                foreach (var p in leg.probes) if (p != null && p.bone == bone) { sole = p; break; }
                if (sole?.points == null || sole.points.Length < 3) return;
                if (!travel.SoleBand(i, out float touch, out float lift)) return;
                result[i] = new Limb { bone = bone, points = sole.points, touch = touch, lift = lift,
                    forward = spec.forward, right = spec.right };
            }
            limbs = result;
        }

        internal bool SuppressAll => limbs == null;

        internal void Reset()
        {
            stillPlane = null;
            cursor = taken = 0;
            if (limbs == null) return;
            foreach (var l in limbs) { l.latch.Reset(); l.pending = false; }
        }

        internal void Sample(Transform plane, Vector3 velocity)
        {
            stillPlane = null;
            taken = 0;
            if (limbs == null) return;
            foreach (var l in limbs) l.pending = Project(l, plane, velocity, false);
        }

        // A fixed reduced-motion pose has no swing phase. A real distance
        // event may request one mark on a grounded leg. No extra clock runs.
        Transform stillPlane;
        internal void Hold(Transform plane)
        {
            stillPlane = plane;
            taken = 0;
            if (limbs == null) return;
            foreach (var l in limbs) { l.latch.Reset(); l.pending = false; }
        }

        internal void RequestStill(byte foot)
        {
            if (!stillPlane || limbs == null) return;
            for (int pass = 0; pass < 2; pass++)
            for (int j = 0; j < limbs.Length; j++)
            {
                var limb = limbs[(j + cursor) % limbs.Length];
                if (limb.pending || (limb.right == (foot == 1)) != (pass == 0)) continue;
                if (!Project(limb, stillPlane, Vector3.zero, true)) continue;
                limb.pending = true;
                return;
            }
        }

        bool Project(Limb l, Transform plane, Vector3 velocity, bool quiet)
        {
            if (!joints[l.bone]) { l.latch.Reset(); return false; }
            var m = plane.worldToLocalMatrix * joints[l.bone].localToWorldMatrix;
            float low = float.PositiveInfinity;
            foreach (var p in l.points) low = Mathf.Min(low, m.MultiplyPoint3x4(p).y);
            if (quiet ? low > .045f || low < -.12f : !l.latch.LandFitted(low, l.touch, l.lift)) return false;
            Vector3 centre = Vector3.zero;
            int count = 0;
            foreach (var p in l.points)
            {
                var q = m.MultiplyPoint3x4(p);
                if (q.y <= low + .018f) { centre += q; count++; }
            }
            if (count == 0) return false;
            centre /= count; centre.y = 0;
            // Root presentation scale can be nonuniform. Derive the
            // projected floor basis after the actual parent transform.
            Vector3 forward = plane.InverseTransformVector(joints[l.bone].TransformVector(l.forward));
            forward.y = 0;
            Vector3 projected = plane.TransformVector(forward);
            var axis = new Vector2(projected.x, projected.y / ArenaView.GroundSquash);
            if (float.IsNaN(axis.sqrMagnitude) || float.IsInfinity(axis.sqrMagnitude) || axis.sqrMagnitude < .25f) return false;
            axis.Normalize();
            var cross = new Vector2(-axis.y, axis.x);
            float a0 = float.PositiveInfinity, a1 = float.NegativeInfinity;
            float b0 = float.PositiveInfinity, b1 = float.NegativeInfinity;
            foreach (var p in l.points)
            {
                var q = m.MultiplyPoint3x4(p) - centre;
                var offset = plane.TransformVector(new Vector3(q.x, 0, q.z));
                var flat = new Vector2(offset.x, offset.y / ArenaView.GroundSquash);
                float a = Vector2.Dot(flat, axis), b = Vector2.Dot(flat, cross);
                a0 = Mathf.Min(a0, a); a1 = Mathf.Max(a1, a);
                b0 = Mathf.Min(b0, b); b1 = Mathf.Max(b1, b);
            }
            float length = a1 - a0, width = b1 - b0;
            if (float.IsNaN(length) || float.IsNaN(width) ||
                length < .045f || width < .035f || length > 2 || width > 2) return false;
            // Centre the ink within the measured sole envelope. This only
            // projects actual posed mesh points onto the presentation floor.
            var world = plane.TransformPoint(centre);
            world.x += axis.x * (a0+a1)*.5f + cross.x * (b0+b1)*.5f;
            world.y += (axis.y * (a0+a1)*.5f + cross.y * (b0+b1)*.5f) * ArenaView.GroundSquash;
            l.plant = new FootPlant { x = world.x / ArenaView.Scale,
                y = -world.y / (ArenaView.Scale * ArenaView.GroundSquash),
                dx = axis.x, dy = -axis.y, side = (byte)(l.right ? 1 : 0),
                shape = shape, length = length, width = width,
                travel = new Vector2(velocity.x, -velocity.z) };
            return true;
        }

        internal bool Take(out FootPlant plant)
        {
            if (limbs != null && taken < 2)
            {
                for (int n = 0; n < limbs.Length; n++)
                {
                    int i = (cursor + n) % limbs.Length;
                    if (!limbs[i].pending) continue;
                    limbs[i].pending = false; plant = limbs[i].plant;
                    cursor = (i + 1) % limbs.Length; taken++;
                    return true;
                }
            }
            plant = default; return false;
        }
    }
}
