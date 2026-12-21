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
            internal float offset, duty, baseHeight, liftHeight, upper, lower;
            internal Transform pad;
            internal Vector3 localPad, previous, shift;
            internal float shiftedAt;
            internal bool down;
            internal bool supported;
        }

        SoleAnchor[] _plants;
        Vector3 _lastTravel;
        float _lastBearing;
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
            joint.localRotation = weight >= 1 ? target : Quaternion.Slerp(joint.localRotation, target, weight);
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
                    a.upper = Vector3.Distance(a.hip, a.knee);
                    a.lower = Vector3.Distance(a.knee, a.ankle);
                }
                float low = float.PositiveInfinity;
                foreach (var probe in legs[i].probes)
                    foreach (var p in probe.points)
                    {
                        var local = _face.InverseTransformPoint(_joints[probe.bone].TransformPoint(p));
                        if (local.y >= low) continue;
                        low = local.y; a.tip = local;
                        a.pad = _joints[probe.bone]; a.localPad = p;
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

        // A sharp turn can carry an already planted foot sideways as the
        // torso changes heading. Leave ordinary strides and long frames alone.
        float TurnLimit(float now, float speed)
        {
            if (_plants == null) return 0;
            float dt = now - _plantAt;
            var direction = speed > .13f ? _velocity / speed : _lastTravel;
            bool reset = _plantAt < 0 || dt < 0 || dt > .12f || _opacity < .99f || _hidden < .99f;
            if (reset)
                for (int i = 0; i < _plants.Length; i++) _plants[i].down = false;
            bool turn = !reset && dt > .0001f &&
                (Vector3.Dot(direction, _lastTravel) < .82f ||
                 Mathf.Abs(Mathf.DeltaAngle(_lastBearing, Heading * Mathf.Rad2Deg)) > 25);
            _lastTravel = direction;
            _lastBearing = Heading * Mathf.Rad2Deg;
            // Allow a normal step even at low display rates. The correction
            // itself never exceeds six hundredths of a world unit.
            return turn ? Mathf.Max(.125f, 4 * dt) : 0;
        }

        // Track the same point on the sole across the turn. Limit only
        // excess tangential travel. Never borrow height or move the body.
        Vector3 TurnOffset(int index, float now, float limit, float height, float weight, Vector3 up)
        {
            if (_plants == null || !_plants[index].supported) return Vector3.zero;
            ref var a = ref _plants[index];
            bool wasDown = a.down;
            a.down = weight > 1 - StrikeBrace && height <= a.baseHeight + .012f && _opacity >= .99f && _hidden >= .99f;
            if (!a.down) return Vector3.zero;
            var point = a.pad.TransformPoint(a.localPad);
            if (!wasDown) a.shift = Vector3.zero;
            else if (limit > 0)
            {
                var delta = Vector3.ProjectOnPlane(a.previous - point, up);
                a.shift = Vector3.ClampMagnitude(delta - Vector3.ClampMagnitude(delta, limit), .06f);
                a.shiftedAt = now;
            }
            float age = now - a.shiftedAt;
            // Give the authored release key its full stance, even when a
            // prior turn is still easing away under a fresh strike.
            float carry = Mathf.InverseLerp(1 - StrikeBrace, 1, weight);
            var offset = age >= .1f ? Vector3.zero : a.shift * (carry * Mathf.SmoothStep(1, 0, age / .1f));
            a.previous = point + offset;
            return offset;
        }

        float PlantSole(int index, FieldRig.Leg leg, Vector3 direction, float cycle, float weight)
        {
            ref var a = ref _plants[index];
            float p = Mathf.Repeat(cycle + a.offset, 1);
            float swing = Mathf.Clamp01((p - a.duty) / (1 - a.duty));
            float ease = swing * swing * (3 - 2 * swing);
            float stride = _strideLength;
            float along = stride * (a.duty * .5f - p + ease);
            float lift = 16 * swing * swing * (1 - swing) * (1 - swing);
            var goal = direction * along;
            goal.y = lift * a.liftHeight;
            float height = a.baseHeight + goal.y;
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
                return height;
            }
            var knee = _joints[chain[1]];
            var ankle = _joints[chain[2]];
            float upper = a.upper, lower = a.lower;
            if (upper < .001f || lower < .001f) return height;
            var start = a.hip + .48f * (origin - a.hip);
            start.y = a.hip.y + .018f * lift - .017f;
            var end = a.ankle + goal;
            var axis = end - start;
            if (axis.sqrMagnitude < .000001f) return height;
            float size = Mathf.Clamp(axis.magnitude, Mathf.Abs(upper - lower) + .0001f, upper + lower - .001f);
            axis.Normalize();
            float alongBone = (upper * upper - lower * lower + size * size) / (2 * size);
            var pole = a.knee - (a.hip + a.ankle) * .5f;
            pole = Vector3.ProjectOnPlane(pole, axis).normalized;
            if (pole.sqrMagnitude < .01f) return height;
            var mid = start + axis * alongBone + pole * Mathf.Sqrt(Mathf.Max(0, upper * upper - alongBone * alongBone));
            end = start + axis * size;
            var upperTurn = Quaternion.FromToRotation(a.knee - a.hip, mid - start) * a.hipTurn;
            var lowerTurn = Quaternion.FromToRotation(a.ankle - a.knee, end - mid) * a.kneeTurn;
            hip.position = _face.TransformPoint(Vector3.Lerp(origin, start, weight));
            SetFaceTurn(hip, upperTurn, weight);
            SetFaceTurn(knee, lowerTurn, weight);
            SetFaceTurn(ankle, a.ankleTurn, weight);
            return height;
        }
    }
}
