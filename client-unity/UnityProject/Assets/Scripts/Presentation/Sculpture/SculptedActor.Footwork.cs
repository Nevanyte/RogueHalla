using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Turn the observed stride beneath an independently aimed creature. Preserve the weapon, root and hit direction.</summary>
    internal sealed partial class SculptedActor
    {
        static readonly string[] Variations = { "AttackFirst", "AttackSecond", "AttackThird" };
        const float StrikeBrace = .45f;
        FieldRig.Clip _step, _rest;
        float _phase, _unwind = -20;
        PoseKey[] _cancelled;
        CreatureTravel _travel;
        struct PoseKey
        {
            public Quaternion Turn;
            public Vector3 Point, Size;
        }

        void InitCreature()
        {
            _step = _field.Find("Move") ?? _field.Find("Walk");
            _rest = _field.Find("Idle");
            _cancelled = new PoseKey[_joints.Length];
            _travel = CreatureTravel.Load(_field.info);
            InitPlants();
            FindZombie();
        }

        // Capture exactly the sample that the viewer saw. A cancellation 20% into a windup
        // must not snap to the last lifted-weapon pose or reach the contact frame.
        internal void Interrupt(float now)
        {
            bool heroReturn = CaptureHeroReturn();
            StopChannel(now);
            if (_field != null && Prepared && now < _cueEnd && _motion != null &&
                (Pose == _motion.key || (_zombie && Pose == "Windup")))
            {
                CapturePose();
                _unwind = now;
            }
            Cancel();
            if (heroReturn) _heroReturnAt = now;
        }

        void CapturePose()
        {
            for (int i = 0; i < _joints.Length; i++)
            {
                var t = _joints[i];
                _cancelled[i] = new PoseKey { Point = t.localPosition, Turn = t.localRotation, Size = t.localScale };
            }
        }

        void ReturnToStride(float now)
        {
            float elapsed = now - _unwind;
            float duration = _travel != null ? _travel.ReturnDuration : .16f;
            if (elapsed < 0 || elapsed >= duration) return;
            if (_travel == null) MixPose(Mathf.SmoothStep(0, 1, elapsed / duration));
            else
            {
                for (int i = 0; i < _joints.Length; i++)
                {
                    var joint = _joints[i];
                    var source = _cancelled[i];
                    float t = _travel.ReturnWeight(i, elapsed);
                    joint.SetLocalPositionAndRotation(Vector3.LerpUnclamped(source.Point, joint.localPosition, t),
                        Quaternion.SlerpUnclamped(source.Turn, joint.localRotation, t));
                    joint.localScale = Vector3.LerpUnclamped(source.Size, joint.localScale, t);
                }
            }
            if (_travel != null && elapsed > 0) ClearReturnFloor();
            Pose = "Cancel";
        }

        void MixPose(float t)
        {
            for (int i = 0; i < _joints.Length; i++)
            {
                var joint = _joints[i];
                var source = _cancelled[i];
                joint.SetLocalPositionAndRotation(Vector3.LerpUnclamped(source.Point, joint.localPosition, t),
                    Quaternion.SlerpUnclamped(source.Turn, joint.localRotation, t));
                joint.localScale = Vector3.LerpUnclamped(source.Size, joint.localScale, t);
            }
        }

        void Feet(float now, bool dead, bool calm, bool cut)
        {
            if (dead || calm || cut)
            {
                _unwind = -20;
                _phase = 0;
                ResetPlantMotion();
                return;
            }
            float speed = _velocity.magnitude;
            if (_travel != null)
            {
                var soles = _travel.Legs;
                if (_step != null && soles != null && soles.Length > 0 && (speed > .13f || _plantBlend > 0))
                {
                    var q = Quaternion.Euler(0, 90 + Heading * Mathf.Rad2Deg, 0);
                    var local = Quaternion.Inverse(q) * _velocity;
                    float weight = Mathf.InverseLerp(.13f, .85f, speed);
                    float limit = TurnLimit(now, speed);
                    var plantDirection = PlantDirection(now, local);
                    weight = Mathf.Max(weight, _plantBlend);
                    // Preserve the authored braced stance around the confirmed contact.
                    if (_arm != null && _released && _paintFrame >= 0)
                    {
                        float distance = (_paintFrame - _release * 30) / 4f;
                        weight *= 1 - StrikeBrace * Mathf.Exp(-distance * distance);
                    }
                    if (speed > .13f)
                        _travel.Apply(_joints, local, _phase, weight, Pose == _step.key);
                    var ground = _face.worldToLocalMatrix;
                    var up = _face.up;
                    float cycle = Mathf.Repeat(_plantPhase / Mathf.Max(.001f, _step.duration), 1);
                    var direction = plantDirection.normalized;
                    for (int i = 0; i < soles.Length; i++)
                    {
                        float height = _plants == null || !_plants[i].supported
                            ? _travel.Height(i, plantDirection, _plantPhase)
                            : PlantSole(i, soles[i], direction, cycle, weight);
                        var offset = TurnOffset(i, now, limit, height, weight, up);
                        GroundFoot(soles[i], ground, height, weight, up, offset);
                    }
                }
                else ResetPlantMotion();
                ReturnToStride(now);
                return;
            }
            var legs = _field.info.soles;
            if (_step != null && _rest != null && legs != null && legs.Length != 0 && speed > .13f)
            {
                // Rotate the movement part of a joint around ground up. Never turn the creature's
                // stance, torso or weapon through that angle. Walk backwards without crossing legs.
                var q = Quaternion.Euler(0, 90 + Heading * Mathf.Rad2Deg, 0);
                var local = Quaternion.Inverse(q) * _velocity;
                var yaw = Quaternion.LookRotation(local, Vector3.up);
                var ground = _face.worldToLocalMatrix;
                float weight = Mathf.InverseLerp(.13f, .85f, speed);
                float cursor = Mathf.Repeat(_phase, _step.duration) * 30;
                int key = Mathf.Min((int)cursor, _step.frames - 2);
                float u = Mathf.Clamp01(cursor - key);
                foreach (var leg in legs)
                {
                    foreach (int index in leg.joints)
                    {
                        var joint = _joints[index];
                        _field.StepJoint(_rest.first, _step.first + key, index, u, out var delta, out var rotation);
                        var axis = Quaternion.Inverse(joint.parent.rotation) * _face.rotation;
                        var direction = axis * yaw * Quaternion.Inverse(axis);
                        var baseTurn = _field.Rest(_rest.first, index);
                        var target = direction * rotation * Quaternion.Inverse(direction) * baseTurn;
                        joint.localRotation = Quaternion.Slerp(joint.localRotation, target, weight);
                        if (index == leg.joints[0])
                            joint.localPosition += (direction * delta - (Pose == _step.key ? delta : Vector3.zero)) * weight;
                    }
                    float targetHeight = Mathf.LerpUnclamped(leg.floor[key], leg.floor[key + 1], u);
                    GroundFoot(leg, ground, targetHeight, weight, _face.up, Vector3.zero);
                }
            }
            ReturnToStride(now);
        }

        void GroundFoot(FieldRig.Leg leg, Matrix4x4 ground, float height, float weight, Vector3 up, Vector3 offset)
        {
            float lowest = float.PositiveInfinity;
            foreach (var probe in leg.probes)
            {
                // Only the downward-facing extremal vertices of each boot, paw or claw can touch.
                var m = ground * _joints[probe.bone].localToWorldMatrix;
                foreach (Vector3 p in probe.points)
                    lowest = Mathf.Min(lowest, m.m10 * p.x + m.m11 * p.y + m.m12 * p.z + m.m13);
            }
            float d = height - lowest;
            var hip = _joints[leg.joints[0]];
            hip.position += up * Mathf.Clamp(d * (lowest < 0 ? 1 : weight), -.14f, .17f) + offset;
        }
    }
}
