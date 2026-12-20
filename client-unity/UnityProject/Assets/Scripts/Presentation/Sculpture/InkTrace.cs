using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>
    /// Baked poses of one real socket. Samples are in the fighter's local frame and contain no
    /// world position. A packed path lets a late release draw its lead-in even on the first frame.
    /// </summary>
    internal sealed class InkTrace
    {
        internal readonly string Body;
        internal readonly string Action;
        internal readonly int Joint, Mark;
        readonly Vector3 _pivot;
        readonly Vector3[] _keys;
        internal int Samples => _keys.Length;
        internal Vector3 Pivot => _pivot;

        internal InkTrace(BinaryReader r)
        {
            Body = r.ReadString();
            Action = r.ReadString();
            Joint = r.ReadByte();
            Mark = r.ReadByte();
            int count = r.ReadByte();
            if (Mark < 1 || count <= Mark || count > 90 || Body.Length == 0 || Action.Length == 0)
                throw new InvalidDataException("Attack path header");
            _pivot = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
            if (!(_pivot.sqrMagnitude < 100)) throw new InvalidDataException("Weapon pivot");
            _keys = new Vector3[count];
            for (int i = 0; i < count; i++)
            {
                float x = r.ReadInt16(), y = r.ReadInt16(), z = r.ReadInt16();
                _keys[i] = new Vector3(z, -x, y) / 4096f;
            }
        }

        internal Vector3 Socket(Transform basis, Transform joint)
        {
            var v = basis.InverseTransformPoint(joint.TransformPoint(_pivot));
            return new Vector3(v.z, -v.x, v.y);
        }

        internal Vector3 Sample(float frame) => Along(frame, null);

        internal Vector3 Along(float frame, Vector3[] prefix)
        {
            Vector3 Key(int index) => prefix != null && index < prefix.Length ? prefix[index] : _keys[index];
            if (frame <= 0) return Key(0);
            int last = _keys.Length - 1;
            if (frame >= last) return Key(last);
            int i = (int)frame;
            var a = Key(Mathf.Max(0, i - 1));
            var b = Key(i);
            var c = Key(i + 1);
            var d = Key(Mathf.Min(i + 2, last));
            float t = frame - i;
            return b + .5f * t * (c - a + t * (2 * a - 5 * b + 4 * c - d + t * (3 * (b - c) + d - a)));
        }
    }

    /// <summary>One small pose table for the presentation, shared across pooled figures.</summary>
    internal sealed class InkTraces
    {
        readonly Dictionary<string, Dictionary<string, InkTrace>> _bodies = new();

        internal InkTraces()
        {
            var asset = Resources.Load<TextAsset>("Sculpture/Ink/Traces");
            if (!asset) return;
            try
            {
                using var r = new BinaryReader(new MemoryStream(asset.bytes, false));
                if (r.ReadUInt32() != 0x31305450) throw new InvalidDataException("Attack path signature");
                int count = r.ReadInt32();
                if (count < 1 || count > 2048) throw new InvalidDataException("Attack path count");
                for (int i = 0; i < count; i++)
                {
                    var path = new InkTrace(r);
                    if (!_bodies.TryGetValue(path.Body, out var tracks)) _bodies[path.Body] = tracks = new();
                    tracks.Add(path.Action, path);
                }
                if (r.BaseStream.Position != r.BaseStream.Length) throw new InvalidDataException("Attack path length");
            }
            finally { Resources.UnloadAsset(asset); }
        }

        internal InkTrace Find(string body, string action)
            => action != null && _bodies.TryGetValue(body, out var map) && map.TryGetValue(action, out var ink) ? ink : null;
    }
}
