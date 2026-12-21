using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Small pose-only sidecars for visible creatures. The rig owns geometry and the actor owns position.</summary>
    internal sealed class CreatureTravel
    {
        [Serializable] sealed class Timing { public float delay, duration; }
        [Serializable] sealed class FloorTrack { public float[] values; }
        [Serializable] internal sealed class Clearance { public int pivot; public FieldRig.Support[] probes; }
        [Serializable] sealed class Index
        {
            public string id, sourceSha256;
            public string[] nodes;
            public int frames, mark;
            public float[] approach;
            public int[] bones;
            public FieldRig.Leg[] legs;
            public Timing[] cancel;
            public FloorTrack[] floors;
            public Clearance clearance;
        }

        static readonly Dictionary<string, CreatureTravel> Cache = new Dictionary<string, CreatureTravel>(StringComparer.Ordinal);
        readonly Index _index;
        readonly float[] _keys;
        internal FieldRig.Leg[] Legs => _index.legs;
        internal Clearance ReturnClearance => _index.clearance;

        // End before the fourth 20 Hz sample while preserving the authored delays between joints.
        readonly float _returnRate;
        readonly int _longArc;
        internal float ReturnDuration { get; }

        CreatureTravel(Index index, float[] keys)
        {
            _index = index;
            _keys = keys;
            float end = 0;
            foreach (var t in index.cancel) end = Mathf.Max(end, t.delay + t.duration);
            ReturnDuration = Mathf.Min(end, .185f);
            _returnRate = end / ReturnDuration;
            // Four windups turn one joint so far that its short, eased track can whip through
            // 60 degrees per frame. Use the full remaining time for this joint alone.
            string joint = index.id switch
            {
                "Executioner" => "Cleaver grip",
                "Pardoner" => "Elbow -1",
                "RotMonk" => "Elbow -1",
                "FrostbowSentry" => "Draw forearm",
                _ => null
            };
            _longArc = joint == null || index.nodes == null ? -1 : Array.IndexOf(index.nodes, joint);
        }

        internal static CreatureTravel Load(FieldRig.Index rig)
        {
            if (rig?.nodes == null || string.IsNullOrEmpty(rig.id)) return null;
            if (Cache.TryGetValue(rig.id, out var known)) return Matches(known, rig) ? known : null;
            var asset = Resources.Load<TextAsset>("CreatureTransitions/" + rig.id);
            if (!asset) { Cache[rig.id] = null; return null; }
            try
            {
                var bytes = asset.bytes;
                using var stream = new MemoryStream(bytes, false);
                using var reader = new BinaryReader(stream);
                if (reader.ReadUInt32() != 0x31434852) throw new InvalidDataException();
                int size = reader.ReadInt32();
                if (size < 2 || size > bytes.Length - 8) throw new InvalidDataException();
                var index = JsonUtility.FromJson<Index>(Encoding.UTF8.GetString(reader.ReadBytes(size)));
                if (index?.bones == null || index.frames < 2 || index.frames > 256 ||
                    index.bones.Length > rig.nodes.Length || stream.Length - stream.Position !=
                    (long)4 * 4 * index.frames * index.bones.Length * 7) throw new InvalidDataException();
                var keys = new float[checked(4 * index.frames * index.bones.Length * 7)];
                Buffer.BlockCopy(bytes, (int)stream.Position, keys, 0, keys.Length * 4);
                // Unity expands a JSON null into a default inline object with an empty probe array.
                if (index.clearance?.pivot == 0 && (index.clearance.probes?.Length ?? 0) == 0) index.clearance = null;
                if (!Valid(index, keys, rig.nodes.Length)) throw new InvalidDataException();
                var result = new CreatureTravel(index, keys);
                if (!Matches(result, rig)) throw new InvalidDataException();
                Cache[rig.id] = result;
                return result;
            }
            catch (Exception ex) when (ex is IOException || ex is InvalidDataException ||
                ex is ArgumentException || ex is OverflowException)
            {
                Cache[rig.id] = null;
                return null;
            }
            finally { Resources.UnloadAsset(asset); }
        }

        static bool Matches(CreatureTravel travel, FieldRig.Index rig)
        {
            if (travel == null || travel._index.id != rig.id || travel._index.nodes == null ||
                travel._index.nodes.Length != rig.nodes.Length || travel._index.cancel == null ||
                travel._index.cancel.Length != rig.nodes.Length || travel._index.legs == null ||
                travel._index.floors == null || travel._index.floors.Length != 4 * travel._index.legs.Length) return false;
            if (travel._index.mark != 0 && travel._index.mark != rig.releaseFrame) return false;
            foreach (var floor in travel._index.floors)
                if (floor?.values == null || floor.values.Length != travel._index.frames) return false;
            for (int i = 0; i < rig.nodes.Length; i++) if (travel._index.nodes[i] != rig.nodes[i]) return false;
            foreach (int bone in travel._index.bones) if (bone < 0 || bone >= rig.nodes.Length) return false;
            return true;
        }

        int Offset(int direction, int frame, int bone) =>
            ((direction * _index.frames + frame) * _index.bones.Length + bone) * 7;
        Vector3 Point(int i) => new Vector3(_keys[i], _keys[i + 1], _keys[i + 2]);
        Quaternion Turn(int i) => new Quaternion(_keys[i + 3], _keys[i + 4], _keys[i + 5], _keys[i + 6]);

        void Sample(int direction, int frame, float u, int bone, out Vector3 shift, out Quaternion turn)
        {
            int a = Offset(direction, frame, bone);
            // The final authored key closes the cycle.
            int b = Offset(direction, frame + 1, bone);
            shift = Vector3.LerpUnclamped(Point(a), Point(b), u);
            turn = Quaternion.SlerpUnclamped(Turn(a), Turn(b), u);
        }

        internal void Apply(Transform[] joints, Vector3 localVelocity, float phase, float weight, bool sampledMove)
        {
            if (_index.bones.Length == 0 || localVelocity.sqrMagnitude < .000001f) return;
            float angle = Mathf.Repeat(Mathf.Atan2(localVelocity.x, localVelocity.z) * Mathf.Rad2Deg / 90f, 4);
            // A tiny negative lateral component can round Repeat to exactly four.
            if (angle >= 4) angle = 0;
            int d = Mathf.FloorToInt(angle), next = (d + 1) % 4;
            float blend = angle - d;
            float cursor = Mathf.Repeat(phase * 30, _index.frames - 1);
            int f = Mathf.Min(Mathf.FloorToInt(cursor), _index.frames - 2);
            float u = cursor - f;
            for (int n = 0; n < _index.bones.Length; n++)
            {
                var joint = joints[_index.bones[n]];
                Sample(d, f, u, n, out var pa, out var qa);
                Sample(next, f, u, n, out var pb, out var qb);
                var shift = Vector3.LerpUnclamped(pa, pb, blend);
                if (sampledMove)
                {
                    Sample(0, f, u, n, out var original, out _);
                    shift -= original;
                }
                joint.localPosition += shift * weight;
                joint.localRotation = Quaternion.Slerp(joint.localRotation, Quaternion.Slerp(qa, qb, blend), weight);
            }
        }

        // Consult the four authored directional curves once when a sole is fitted.
        // The intersection of their ranges also works for oblique travel. At run
        // time the actual presented joint must still cross both thresholds.
        internal bool SoleBand(int leg, out float touch, out float lift)
        {
            touch = lift = 0;
            if ((uint)leg >= (uint)_index.legs.Length) return false;
            float rest = 0, peak = float.PositiveInfinity;
            for (int i = leg; i < _index.floors.Length; i += _index.legs.Length)
            {
                float bottom = float.PositiveInfinity, top = float.NegativeInfinity;
                foreach (float y in _index.floors[i].values)
                {
                    bottom = Mathf.Min(bottom, y);
                    top = Mathf.Max(top, y);
                }
                rest = Mathf.Max(rest, bottom);
                peak = Mathf.Min(peak, top);
            }
            // A dragging plate may have as little as 6 mm of lift. Require a
            // measurable swing and never treat a hovering mesh as grounded.
            float travel = peak - rest;
            if (travel < .004f || rest >= .044f || float.IsInfinity(peak)) return false;
            touch = Mathf.Min(.045f, rest + .23f * travel);
            lift = Mathf.Min(.075f, rest + .64f * travel);
            return lift > touch + .0015f;
        }

        internal float Height(int leg, Vector3 localVelocity, float phase)
        {
            float angle = Mathf.Repeat(Mathf.Atan2(localVelocity.x, localVelocity.z) * Mathf.Rad2Deg / 90f, 4);
            // A tiny negative lateral component can round Repeat to exactly four.
            if (angle >= 4) angle = 0;
            int d = Mathf.FloorToInt(angle), next = (d + 1) % 4;
            float cursor = Mathf.Repeat(phase * 30, _index.frames - 1);
            int f = Mathf.Min(Mathf.FloorToInt(cursor), _index.frames - 2);
            float u = cursor - f;
            int count = _index.legs.Length;
            var a = _index.floors[d * count + leg].values;
            var b = _index.floors[next * count + leg].values;
            return Mathf.Lerp(Mathf.Lerp(a[f], a[f + 1], u), Mathf.Lerp(b[f], b[f + 1], u), angle - d);
        }

        internal float ReturnWeight(int bone, float elapsed)
        {
            var t = _index.cancel[bone];
            if (bone != _longArc)
                return Mathf.SmoothStep(0, 1, Mathf.Clamp01((elapsed * _returnRate - t.delay) / t.duration));

            // Honour the authored offset. Accelerate briefly, coast, then brake to rest
            // at the same cancellation deadline. Normalise by the area under the speed curve.
            float start = t.delay / _returnRate;
            float p = Mathf.Clamp01((elapsed - start) / (ReturnDuration - start));
            const float ramp = .12f, area = 1f - ramp;
            if (p < ramp) return p * p / (2 * ramp * area);
            if (p > area) return 1 - (1 - p) * (1 - p) / (2 * ramp * area);
            return (p - .5f * ramp) / area;
        }

        // Knots come from the peak displacement of the skinned mesh over each sixteenth
        // of a key. Hold just short of the strike until a confirmed cue selects it.
        const int Samples = 49;
        internal float Approach(float seconds, int variant)
        {
            if (_index.mark <= 1) return seconds;
            float u = Mathf.Clamp01(seconds * 30 / (_index.mark - 1)) * (Samples - 1);
            int tick = Mathf.Min((int)u, Samples - 2);
            int a = variant * Samples + tick;
            return Mathf.Lerp(_index.approach[a], _index.approach[a + 1], u - tick) / 30;
        }

        static bool ValidApproach(Index index)
        {
            var path = index.approach;
            if (index.mark == 0) return path == null || path.Length == 0;
            if (index.mark < 2 || index.mark > 255 || path == null || path.Length != Samples * 3) return false;
            for (int i = 0; i < path.Length; i++)
            {
                if (!Finite(path[i]) || path[i] >= index.mark) return false;
                if (i % Samples == 0 ? path[i] != 0 : path[i] <= path[i - 1]) return false;
            }
            return true;
        }

        static bool Finite(float n) => !float.IsNaN(n) && !float.IsInfinity(n);

        static bool Valid(Index index, float[] keys, int count)
        {
            bool Bone(int k) => k >= 0 && k < count;
            bool Probes(FieldRig.Support[] probes)
            {
                if (probes == null || probes.Length == 0) return false;
                foreach (var probe in probes)
                {
                    if (probe?.points == null || probe.points.Length == 0 || !Bone(probe.bone)) return false;
                    foreach (var v in probe.points)
                        if (!Finite(v.x) || !Finite(v.y) || !Finite(v.z)) return false;
                }
                return true;
            }

            if (!ValidApproach(index)) return false;
            if (index.legs == null || index.cancel == null || index.cancel.Length != count || index.floors == null)
                return false;
            foreach (var t in index.cancel)
                if (t == null || !Finite(t.duration) || t.duration <= 0 || t.duration > 1 ||
                    !Finite(t.delay) || t.delay < 0 || t.delay > 1) return false;
            foreach (var foot in index.legs)
            {
                if (foot?.joints == null || foot.joints.Length == 0 || !Probes(foot.probes)) return false;
                foreach (int joint in foot.joints) if (!Bone(joint)) return false;
            }
            var free = index.clearance;
            if (free != null && (!Bone(free.pivot) || !Probes(free.probes))) return false;
            foreach (var floor in index.floors)
            {
                if (floor?.values == null || floor.values.Length != index.frames) return false;
                foreach (float y in floor.values) if (!Finite(y)) return false;
            }
            foreach (float k in keys) if (!Finite(k)) return false;
            for (int i = 0; i < keys.Length; i += 7)
            {
                float s = 0;
                for (int j = 3; j < 7; j++) s += keys[i + j] * keys[i + j];
                if (Mathf.Abs(s - 1) > .002f) return false;
            }
            return true;
        }
    }
}
