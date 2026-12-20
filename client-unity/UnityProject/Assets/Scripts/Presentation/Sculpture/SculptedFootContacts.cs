using UnityEngine;

namespace Roguehalla.Client
{
    // A presentation-only contact. Position and toe direction use server XY units
    // and axes, after projection onto the same floor plane as the figure.
    /// <summary>Stores the planted sole and toe direction in map coordinates for this visible pose.</summary>
    internal struct FootPlant
    {
        internal float x, y, dx, dy;
        internal Vector2 travel;
        internal byte side;
        internal PawShape shape;
        internal float length, width;
    }

    /// <summary>Hysteretic contact edge, independent of gait or movement direction.</summary>
    public struct FootContactLatch
    {
        bool seeded, down;
        public void Reset() { seeded = down = false; }
        // A fitted paw must first be seen raised. A sample half way through
        // a step on reveal is insufficient. Keep the standard boot path separate.
        internal bool LandFitted(float y, float touch, float lift)
        {
            if (float.IsNaN(y) || float.IsInfinity(y) || y < -.12f)
            {
                Reset();
                return false;
            }
            if (y >= lift)
            {
                seeded = true;
                down = false;
                return false;
            }
            if (y > touch || down) return false;
            down = true;
            return seeded;
        }

        public bool Land(bool support, float clearance)
        {
            if (float.IsNaN(clearance) || float.IsInfinity(clearance))
            { Reset(); return false; }
            bool contact = support && clearance >= -.12f && clearance <= (down ? .075f : .045f);
            bool landing = seeded && !down && contact;
            seeded = true;
            down = contact;
            return landing;
        }
    }

    internal sealed class SculptedFootContacts
    {
        struct Side
        {
            internal Transform foot;
            internal ChampionSoles.Sole sole;
            internal FieldRig.Leg leg;
            internal FootContactLatch latch;
            internal bool pending;
            internal FootPlant plant;
        }

        readonly Side[] sides = new Side[2];
        readonly CreaturePawContacts paws;
        readonly Transform[] fieldJoints;
        readonly Transform facing;
        float last = -1;
        int wet, lastSide = -1;
        float lastTakenAt = -1;
        internal float At { get; private set; } = -1;

        internal SculptedFootContacts(BrushFighter hero)
        {
            for (int i = 0; i < 2; i++)
            {
                string name = i == 0 ? "Foot.R" : "Foot.L";
                sides[i].sole = ChampionSoles.Get(hero.identity, i == 1);
                foreach (var joint in hero.joints)
                    if (joint.name == name) { sides[i].foot = joint; break; }
            }
        }

        internal SculptedFootContacts(FieldRig field, Transform[] joints, CreatureTravel travel, Transform face)
        {
            fieldJoints = joints;
            facing = face;
            var profile = field != null && field.info != null ? PawProfiles.Get(field.info.id) : null;
            if (profile != null)
            {
                paws = new CreaturePawContacts(profile, field, joints, travel, face);
                return;
            }
            var legs = travel?.Legs;
            if (field == null || legs == null || legs.Length != 2) return;
            // Only the existing named biped ankles establish an anatomical side.
            // Quadrupeds and floating rigs retain the original distance path.
            for (int i = 0; i < 2; i++)
            {
                string ankle = i == 0 ? "Ankle 1" : "Ankle -1";
                foreach (var leg in legs)
                {
                    if (leg?.joints == null || leg.joints.Length < 3 || leg.probes == null ||
                        leg.probes.Length == 0 || field.info.nodes[leg.joints[leg.joints.Length - 1]] != ankle) continue;
                    bool valid = true;
                    foreach (var probe in leg.probes)
                        if (probe == null || probe.bone < 0 || probe.bone >= joints.Length ||
                            probe.points == null || probe.points.Length == 0) valid = false;
                    if (valid) sides[i].leg = leg;
                }
            }
        }

        internal bool UsesPaws => paws != null;
        internal void RequestStill(byte foot) => paws?.RequestStill(foot);

        internal bool SuppressPaws => paws != null && paws.SuppressAll;

        internal bool Supported => paws != null || sides[0].sole != null && sides[1].sole != null &&
            sides[0].foot && sides[1].foot ||
            sides[0].leg != null && sides[1].leg != null && fieldJoints != null && facing;

        internal void Reset()
        {
            paws?.Reset();
            last = At = -1;
            wet = 0; lastSide = -1; lastTakenAt = -1;
            for (int i = 0; i < 2; i++)
            {
                sides[i].latch.Reset();
                sides[i].pending = false;
            }
        }

        internal void Sample(Transform plane, HeroStride stride, float now, Vector3 velocity,
            bool cut, bool visible, bool reduced)
        {
            float speed = velocity.magnitude;
            if (!Supported || !plane) { Reset(); return; }
            // Suppress all creature marks if anatomy is unresolved. Reduced
            // motion retains ordinary sound/water cues without animated steps.
            if (reduced && paws == null) { Reset(); return; }
            if (SuppressPaws) { Reset(); last = At = now; return; }
            // Visibility and cuts take priority even on a duplicate Present.
            bool discontinuity = cut || !visible || now < last || (last >= 0 && now - last > .12f);
            if (discontinuity) { Reset(); last = At = now; return; }
            // Present may be called twice for the same actor in a frame.
            if (now == last) return;
            last = At = now;
            for (int i = 0; i < 2; i++) sides[i].pending = false;
            if (speed < .20f)
            {
                paws?.Reset();
                lastSide = -1;
                for (int i = 0; i < 2; i++) sides[i].latch.Reset();
                return;
            }
            if (paws != null)
            {
                if (reduced) paws.Hold(plane);
                else paws.Sample(plane, velocity);
                return;
            }
            for (int i = 0; i < 2; i++)
            {
                ref var s = ref sides[i];
                bool support = stride == null || (i == 0 ? stride.RightDown : stride.LeftDown);
                float lowest = float.PositiveInfinity;
                if (s.sole != null)
                {
                    foreach (var p in s.sole.points)
                        lowest = Mathf.Min(lowest, plane.InverseTransformPoint(s.foot.TransformPoint(p)).y);
                }
                else
                {
                    foreach (var probe in s.leg.probes)
                    {
                        var m = plane.worldToLocalMatrix * fieldJoints[probe.bone].localToWorldMatrix;
                        foreach (var p in probe.points) lowest = Mathf.Min(lowest, m.MultiplyPoint3x4(p).y);
                    }
                }
                // Hysteresis keeps a planted sole from re-triggering on tiny
                // solver errors. Reject deep penetrations rather than stamping.
                if (!s.latch.Land(support, lowest)) continue;

                Vector3 centre = Vector3.zero;
                int count = 0;
                if (s.sole != null)
                {
                    foreach (var p in s.sole.points)
                    {
                        var q = plane.InverseTransformPoint(s.foot.TransformPoint(p));
                        if (q.y <= lowest + .018f) { centre += q; count++; }
                    }
                }
                else
                {
                    foreach (var probe in s.leg.probes)
                    {
                        var m = plane.worldToLocalMatrix * fieldJoints[probe.bone].localToWorldMatrix;
                        foreach (var p in probe.points)
                        {
                            var q = m.MultiplyPoint3x4(p);
                            if (q.y <= lowest + .018f) { centre += q; count++; }
                        }
                    }
                }
                if (count == 0) continue;
                centre /= count;
                centre.y = 0;
                Vector3 world = plane.TransformPoint(centre);
                Vector3 toe = s.sole != null ? s.foot.TransformDirection(s.sole.forward) : facing.forward;
                Vector3 forward = plane.InverseTransformDirection(toe);
                var dir = new Vector2(forward.x, -forward.z);
                if (dir.sqrMagnitude < .01f) continue;
                dir.Normalize();
                s.plant = new FootPlant { x = world.x / ArenaView.Scale,
                    y = -world.y / (ArenaView.Scale * ArenaView.GroundSquash),
                    dx = dir.x, dy = dir.y, side = (byte)i, travel = new Vector2(velocity.x, -velocity.z) };
                s.pending = true;
            }
        }

        internal bool Take(out FootPlant plant)
        {
            if (paws != null) return paws.Take(out plant);
            // One landing per presented instant. An uncertain repeated side is
            // skipped until the opposite foot lands.
            if (lastTakenAt != At)
            {
                for (int i = 0; i < 2; i++)
                    if (sides[i].pending && i != lastSide)
                    {
                        sides[i].pending = false;
                        lastSide = i; lastTakenAt = At;
                        plant = sides[i].plant;
                        return true;
                    }
            }
            plant = default;
            return false;
        }

        internal void Wet() => wet = Roguehalla.Net.FootTracker.WetPrints;
        internal float TakeDryWetness()
        {
            if (wet <= 0) return 0;
            return (float)wet-- / Roguehalla.Net.FootTracker.WetPrints;
        }
    }

    internal sealed partial class SculptedActor
    {
        SculptedFootContacts _footContacts;
        internal SculptedFootContacts ContactsAt(float now) =>
            _footContacts != null && _footContacts.Supported && _footContacts.At == now
                ? _footContacts : null;

        void SampleContacts(float now, bool cut, bool visible, bool reduced, bool dead)
        {
            if (_hero == null && _travel == null && (_field == null || PawProfiles.Get(_field.info.id) == null)) return;
            if (_footContacts == null)
                _footContacts = _hero != null ? new SculptedFootContacts(_hero) :
                    new SculptedFootContacts(_field, _joints, _travel, _face);
            if (dead) { _footContacts.Reset(); return; }
            _footContacts.Sample(_face.parent, _stride?.feet, now, _velocity, cut, visible, reduced);
        }
    }
}
