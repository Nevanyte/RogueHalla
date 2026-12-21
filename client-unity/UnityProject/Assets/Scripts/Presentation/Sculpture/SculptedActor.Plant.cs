using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Follow the observed path under the actor. Resolve legs in the facing plane without moving the root.</summary>
    internal sealed partial class SculptedActor
    {
        struct SoleAnchor
        {
            internal Vector3 hip, knee, ankle, tip;
            internal Quaternion hipTurn, kneeTurn, ankleTurn;
            internal float offset, duty, baseHeight, liftHeight;
            internal bool supported;
        }

        SoleAnchor[] _plants;
        Vector3 _plantAxis;
        float _plantAt = -1, _plantPhase, _plantBlend, _strideLength = 1.3f;

        void ResetPlantMotion() { _plantAt = -1; _plantBlend = 0; }

        // A reversal retraces the current stride. Keep the heading in world space
        // while the facing changes, and turn it at a bounded rate.
        Vector3 PlantDirection(float now, Vector3 local)
        {
            var wanted = local.sqrMagnitude > .0169f ? _face.TransformDirection(local.normalized) : _plantAxis;
            if (_plantAt < 0 || now < _plantAt || now - _plantAt > .12f)
            {
                _plantAxis = wanted;
                _plantPhase = _phase;
                _plantBlend = Mathf.InverseLerp(.13f, .85f, local.magnitude);
            }
            else
            {
                float dt = Mathf.Clamp(now - _plantAt, 0, .12f);
                _plantBlend = Mathf.MoveTowards(_plantBlend, Mathf.InverseLerp(.13f, .85f, local.magnitude), dt / .14f);
                if (local.sqrMagnitude > .0169f)
                {
                    float sign = Vector3.Dot(_plantAxis, wanted) < 0 ? -1 : 1;
                    _plantAxis = Vector3.RotateTowards(_plantAxis, wanted * sign, 5.5f * dt, 0).normalized;
                    _plantPhase = Mathf.Repeat(_plantPhase + sign * dt * local.magnitude / _strideLength * _step.duration, _step.duration);
                }
            }
            _plantAt = now;
            return _face.InverseTransformDirection(_plantAxis);
        }

        Vector3 InFace(Transform joint) => _face.InverseTransformPoint(joint.position);
        Quaternion FaceTurn(Transform joint) => Quaternion.Inverse(_face.rotation) * joint.rotation;

        void SetFaceTurn(Transform joint, Quaternion turn, float weight)
        {
            var target = Quaternion.Inverse(joint.parent.rotation) * _face.rotation * turn;
            joint.localRotation = Quaternion.Slerp(joint.localRotation, target, weight);
        }

        // Capture the idle chain and the support centre before any movement is sampled.
        void InitPlants()
        {
            var legs = _travel?.Legs;
            if (legs == null || legs.Length == 0 || _step == null || _step.duration <= 0) return;
            _plants = new SoleAnchor[legs.Length];
            float centre = 0, hipHeight = 0;
            foreach (var leg in legs)
            {
                var hip = InFace(_joints[leg.joints[0]]);
                centre += hip.z / legs.Length;
                hipHeight += hip.y / legs.Length;
            }
            _strideLength = Mathf.Clamp(1.67f * hipHeight + .245f, .86f, 1.71f);
            for (int i = 0; i < legs.Length; i++)
            {
                var chain = legs[i].joints;
                if (chain.Length != 1 && chain.Length != 3) continue;
                ref var a = ref _plants[i];
                var hip = _joints[chain[0]];
                var ankle = _joints[chain[chain.Length - 1]];
                a.hip = InFace(hip); a.hipTurn = FaceTurn(hip);
                a.ankle = InFace(ankle); a.ankleTurn = FaceTurn(ankle);
                if (chain.Length == 3)
                {
                    a.knee = InFace(_joints[chain[1]]);
                    a.kneeTurn = FaceTurn(_joints[chain[1]]);
                }
                float low = float.PositiveInfinity;
                foreach (var probe in legs[i].probes)
                    foreach (var p in probe.points)
                    {
                        var local = _face.InverseTransformPoint(_joints[probe.bone].TransformPoint(p));
                        if (local.y >= low) continue;
                        low = local.y; a.tip = local;
                    }
                if (float.IsInfinity(low) || !_travel.SoleBand(i, out float touch, out _)) continue;
                a.offset = (a.hip.x < 0 ? 0 : .5f) +
                    (legs.Length == 4 && a.hip.z > centre ? .54f : 0);
                a.duty = chain.Length == 3 ? .31f : .34f;
                if (a.hip.y < .53f) a.duty = .305f;
                a.baseHeight = Mathf.Min(touch * .65f, Mathf.Max(.003f, low));
                a.liftHeight = Mathf.Clamp(.15f * a.hip.y + .012f, .054f, .139f);
                a.supported = true;
            }
        }

        float PlantHeight(int index, Vector3 direction)
        {
            if (_plants == null || !_plants[index].supported) return _travel.Height(index, direction, _plantPhase);
            var a = _plants[index];
            float p = Mathf.Repeat(_plantPhase / Mathf.Max(.001f, _step.duration) + a.offset, 1);
            float swing = Mathf.Clamp01((p - a.duty) / (1 - a.duty));
            float lift = 16 * swing * swing * (1 - swing) * (1 - swing);
            return a.baseHeight + lift * a.liftHeight;
        }

        void PlantSole(int index, FieldRig.Leg leg, Vector3 velocity, float weight)
        {
            if (_plants == null || !_plants[index].supported) return;
            var a = _plants[index];
            float cycle = Mathf.Repeat(_plantPhase / Mathf.Max(.001f, _step.duration), 1);
            float p = Mathf.Repeat(cycle + a.offset, 1);
            float swing = Mathf.Clamp01((p - a.duty) / (1 - a.duty));
            float ease = swing * swing * (3 - 2 * swing);
            float stride = _strideLength;
            float along = stride * (a.duty * .5f - p + ease);
            float lift = 16 * swing * swing * (1 - swing) * (1 - swing);
            var goal = velocity.normalized * along;
            goal.y = lift * a.liftHeight;
            var chain = leg.joints;
            var hip = _joints[chain[0]];
            var origin = InFace(hip);
            if (chain.Length == 1)
            {
                var pivot = a.tip - a.hip;
                var target = a.tip + goal - origin;
                target.y = pivot.y;
                if (pivot.sqrMagnitude > .00001f && target.sqrMagnitude > .00001f)
                    SetFaceTurn(hip, Quaternion.FromToRotation(pivot, target) * a.hipTurn, weight);
                var pos = a.hip + .55f * (origin - a.hip);
                pos.y = Mathf.Clamp(origin.y, a.hip.y - .095f, a.hip.y + .13f);
                hip.position = _face.TransformPoint(Vector3.Lerp(origin, pos, weight));
                return;
            }
            var knee = _joints[chain[1]];
            var ankle = _joints[chain[2]];
            float upper = Vector3.Distance(a.hip, a.knee);
            float lower = Vector3.Distance(a.knee, a.ankle);
            if (upper < .001f || lower < .001f) return;
            var start = a.hip + .48f * (origin - a.hip);
            start.y = a.hip.y + .018f * lift - .017f;
            var end = a.ankle + goal;
            var axis = end - start;
            if (axis.sqrMagnitude < .000001f) return;
            float size = Mathf.Clamp(axis.magnitude, Mathf.Abs(upper - lower) + .0001f, upper + lower - .001f);
            axis.Normalize();
            float alongBone = (upper * upper - lower * lower + size * size) / (2 * size);
            var pole = a.knee - (a.hip + a.ankle) * .5f;
            pole = Vector3.ProjectOnPlane(pole, axis).normalized;
            if (pole.sqrMagnitude < .01f) return;
            var mid = start + axis * alongBone + pole * Mathf.Sqrt(Mathf.Max(0, upper * upper - alongBone * alongBone));
            end = start + axis * size;
            var upperTurn = Quaternion.FromToRotation(a.knee - a.hip, mid - start) * a.hipTurn;
            var lowerTurn = Quaternion.FromToRotation(a.ankle - a.knee, end - mid) * a.kneeTurn;
            hip.position = _face.TransformPoint(Vector3.Lerp(origin, start, weight));
            SetFaceTurn(hip, upperTurn, weight);
            SetFaceTurn(knee, lowerTurn, weight);
            SetFaceTurn(ankle, a.ankleTurn, weight);
        }
    }
}
