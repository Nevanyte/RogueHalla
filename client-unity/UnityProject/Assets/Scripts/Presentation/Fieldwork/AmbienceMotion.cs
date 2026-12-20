using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Reads the small RHA1 rigid-pose bank. The authored sample times are retained.</summary>
    internal sealed class AmbienceMotion
    {
        internal struct Pose
        {
            internal Vector3 Delta, Scale;
            internal Quaternion Turn;
            internal static Pose Rest => new Pose { Delta = Vector3.zero, Turn = Quaternion.identity, Scale = Vector3.one };
        }
        sealed class Track
        {
            internal byte Mode;
            internal float[] Time;
            internal Pose[] Poses;
        }
        readonly Dictionary<string, Track> _tracks = new Dictionary<string, Track>(StringComparer.Ordinal);

        internal AmbienceMotion(byte[] data)
        {
            int at = 0;
            void Check(int n)
            {
                if (n < 0 || at > data.Length - n) throw new InvalidOperationException("Short ambience motion");
            }
            int Byte() { Check(1); return data[at++]; }
            int Word() { Check(2); int n = data[at] | data[at + 1] << 8; at += 2; return n; }
            int Int() { Check(4); int n = BitConverter.ToInt32(data, at); at += 4; return n; }
            float Float() { Check(4); float n = BitConverter.ToSingle(data, at); at += 4; return n; }
            string Key() { int n = Byte(); Check(n); string s = Encoding.ASCII.GetString(data, at, n); at += n; return s; }
            Vector3 Vec() => new Vector3(Float(), Float(), Float());
            if (Int() != 0x31414852) throw new InvalidOperationException("Ambience motion header");
            int count = Int();
            if (count < 1 || count > 1024) throw new InvalidOperationException("Ambience motion count");
            for (int i = 0; i < count; i++)
            {
                string key = Key(); Key(); byte mode = (byte)Byte(); int n = Word();
                if ((mode != 1 && mode != 2) || n < 2 || n > 4096) throw new InvalidOperationException("Ambience track");
                var t = new Track { Mode = mode, Time = new float[n], Poses = new Pose[n] };
                for (int j = 0; j < n; j++)
                {
                    t.Time[j] = Float();
                    if (j > 0 && t.Time[j] <= t.Time[j - 1]) throw new InvalidOperationException("Ambience time");
                    var d = Vec(); var q = new Quaternion(Float(), Float(), Float(), Float()); var s = Vec();
                    t.Poses[j] = new Pose { Delta = d, Turn = q, Scale = s };
                }
                _tracks.Add(key, t);
            }
            if (at != data.Length) throw new InvalidOperationException("Trailing ambience motion");
        }

        internal bool Has(string key) => _tracks.ContainsKey(key);
        internal float Duration(string key)
        {
            if (!_tracks.TryGetValue(key, out var t)) return 0;
            return t.Time[t.Time.Length - 1] - t.Time[0];
        }
        internal Pose Sample(string key, float seconds, bool reduced)
        {
            if (reduced || !_tracks.TryGetValue(key, out var t)) return Pose.Rest;
            float first = t.Time[0], last = t.Time[t.Time.Length - 1], span = last - first;
            float elapsed = Mathf.Max(0, seconds);
            float time = first + (t.Mode == 1 ? Mathf.Repeat(elapsed, span) : Mathf.Min(elapsed, span));
            int lo = 0, hi = t.Time.Length - 1;
            while (hi - lo > 1) { int m = (lo + hi) / 2; if (t.Time[m] <= time) lo = m; else hi = m; }
            float f = Mathf.InverseLerp(t.Time[lo], t.Time[hi], time);
            var a = t.Poses[lo]; var b = t.Poses[hi];
            return new Pose { Delta = Vector3.Lerp(a.Delta, b.Delta, f),
                Turn = Quaternion.Slerp(a.Turn, b.Turn, f), Scale = Vector3.Lerp(a.Scale, b.Scale, f) };
        }
        internal static AmbienceMotion Load()
        {
            var asset = Resources.Load<TextAsset>("Fieldwork/AmbienceMotion");
            if (!asset) throw new InvalidOperationException("Missing ambience motion");
            byte[] data = asset.bytes;
            Resources.UnloadAsset(asset);
            return new AmbienceMotion(data);
        }
    }
}
