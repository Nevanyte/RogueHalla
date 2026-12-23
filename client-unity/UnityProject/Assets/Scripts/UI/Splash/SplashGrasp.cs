using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>The splash's own copy of a champion's body, with hands that close. The game's rig moves all fingers with one joint and
    /// has none for the thumb, so in a match a weapon lies in an open hand; at the size of the splash that shows. Here each finger is
    /// bent round the handle once, in the resting mesh, and rides on the hand. The champion's file and clips stay as they are.</summary>
    internal sealed class SplashGrasp : IDisposable
    {
        /// <summary>Where a closed hand holds a handle, in the space of its hand joint: y runs along the handle to the thumb's side,
        /// x away from the wrist.</summary>
        internal struct Hold { internal bool Closed; internal Vector3 At; internal Quaternion Turn; }

        internal readonly Mesh Body;
        /// <summary>One texel for each vertex of the body: how freely that point of hair or cloth hangs.</summary>
        internal readonly Texture2D Loose;
        internal Hold Right, Left;

        readonly float _stretch;
        Vector3[] _at, _facing; BoneWeight[] _weights; int[] _triangles; Matrix4x4[] _bind;

        internal SplashGrasp(byte[] bytes, Transform[] joints, float handle, float stretch, bool right, bool left)
        {
            _stretch = stretch;
            using var input = new BinaryReader(new MemoryStream(bytes, false));
            input.ReadUInt32(); input.ReadBytes(input.ReadInt32());
            while (true)
            {
                input.ReadString(); int socket = input.ReadInt32(); input.ReadBytes(12);
                int n = input.ReadInt32(), count = input.ReadInt32();
                if (socket != -1) { input.ReadBytes(22 * n + 2 * count); continue; }
                Read(input, n, count, joints.Length, out var pigment, out var tags);
                if (right) Right = Close(joints, "R", handle);
                if (left) Left = Close(joints, "L", handle);
                Body = new Mesh { name = "Splash body", hideFlags = HideFlags.HideAndDontSave, vertices = _at, normals = _facing, triangles = _triangles };
                SrgbMeshColors.Upload(Body, pigment, new Color[n]);
                Body.SetUVs(0, tags); Body.bindposes = _bind; Body.boneWeights = _weights; Body.UploadMeshData(true);
                Loose = Weigh(joints);
                _at = _facing = null; _weights = null; _triangles = null; _bind = null;
                return;
            }
        }

        static Vector3 Triple(BinaryReader r) => new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());

        void Read(BinaryReader r, int n, int count, int joints, out Color32[] pigment, out List<Vector4> tags)
        {
            _at = new Vector3[n]; _facing = new Vector3[n]; pigment = new Color32[n]; tags = new List<Vector4>(n); _triangles = new int[count]; _weights = new BoneWeight[n]; _bind = new Matrix4x4[joints];
            for (int k = 0; k < n; k++) _at[k] = Triple(r);
            for (int k = 0; k < n; k++) _facing[k] = new Vector3(r.ReadSByte(), r.ReadSByte(), r.ReadSByte()).normalized;
            for (int k = 0; k < n; k++) pigment[k] = new Color32(r.ReadByte(), r.ReadByte(), r.ReadByte(), 255);
            for (int k = 0; k < n; k++) tags.Add(new Vector4(r.ReadByte(), r.ReadByte(), r.ReadByte(), r.ReadByte()) / 255f);
            for (int k = 0; k < count; k++) _triangles[k] = r.ReadUInt16();
            for (int k = 0; k < n; k++)
            {
                var w = new BoneWeight { boneIndex0 = r.ReadByte(), boneIndex1 = r.ReadByte(), boneIndex2 = r.ReadByte(), boneIndex3 = r.ReadByte(), weight0 = r.ReadUInt16(), weight1 = r.ReadUInt16(), weight2 = r.ReadUInt16(), weight3 = r.ReadUInt16() };
                float sum = w.weight0 + w.weight1 + w.weight2 + w.weight3;
                w.weight0 /= sum; w.weight1 /= sum; w.weight2 /= sum; w.weight3 /= sum; _weights[k] = w;
            }
            for (int j = 0; j < joints; j++) for (int k = 0; k < 16; k++) _bind[j][k] = r.ReadSingle();
        }

        static float Share(BoneWeight w, int bone) => (w.boneIndex0 == bone ? w.weight0 : 0) + (w.boneIndex1 == bone ? w.weight1 : 0) + (w.boneIndex2 == bone ? w.weight2 : 0) + (w.boneIndex3 == bone ? w.weight3 : 0);

        /// <summary>One finger, thumb or palm: a closed shell of its own in every champion's mesh.</summary>
        sealed class Shell
        {
            const int Rings = 7;
            internal readonly List<int> Points = new List<int>();
            internal float Finger; internal Vector3 Middle, Base, Way; internal float Length, Thick;
            readonly Vector3[] _line = new Vector3[Rings];

            // Its axis from the wrist outward, and the line through the middle of its rings.
            internal void Measure(Vector3[] at)
            {
                foreach (int v in Points) Middle += at[v] / Points.Count;
                Way = Middle.normalized;
                for (int k = 0; k < 24; k++)
                {
                    var next = Vector3.zero;
                    foreach (int v in Points) { var d = at[v] - Middle; next += d * Vector3.Dot(d, Way); }
                    Way = next.normalized;
                }
                if (Vector3.Dot(Way, Middle) < 0) Way = -Way;
                float low = float.MaxValue, high = float.MinValue;
                foreach (int v in Points) { float s = Vector3.Dot(at[v] - Middle, Way); low = Mathf.Min(low, s); high = Mathf.Max(high, s); }
                Base = Middle + Way * low; Length = high - low;
                var count = new int[Rings]; var sum = new Vector3[Rings];
                foreach (int v in Points)
                {
                    int k = Mathf.Clamp((int)(Along(at[v]) * Rings), 0, Rings - 1);
                    count[k]++; sum[k] += at[v] - Base - Way * Vector3.Dot(at[v] - Base, Way);
                }
                for (int k = 0; k < Rings; k++) _line[k] = count[k] > 2 ? sum[k] / count[k] : k > 0 ? _line[k - 1] : Vector3.zero;
                foreach (int v in Points) Thick = Mathf.Max(Thick, (at[v] - Centre(Along(at[v]))).magnitude);
            }

            internal float Along(Vector3 p) => Vector3.Dot(p - Base, Way) / Length;
            internal Vector3 Centre(float s)
            {
                float f = Mathf.Clamp(s * Rings - .5f, 0, Rings - 1); int k = Mathf.Min((int)f, Rings - 2);
                return Base + Way * (s * Length) + Vector3.Lerp(_line[k], _line[k + 1], f - k);
            }
        }

        Hold Close(Transform[] joints, string side, float handle)
        {
            int hand = Array.FindIndex(joints, j => j.name == "Hand." + side), fingers = Array.FindIndex(joints, j => j.name == "Fingers." + side), grip = Array.FindIndex(joints, j => j.name == "Grip." + side);
            if (fingers < 0) return default;
            var local = new Vector3[_at.Length];
            var own = new Dictionary<int, int>(); var spots = new Dictionary<Vector3, int>(); var root = new List<int>();
            int Top(int i) { while (root[i] != i) i = root[i] = root[root[i]]; return i; }
            for (int v = 0; v < _at.Length; v++)
            {
                if (Share(_weights[v], hand) + Share(_weights[v], fingers) < .5f) continue;
                local[v] = _bind[hand].MultiplyPoint3x4(_at[v]);
                if (!spots.TryGetValue(_at[v], out int spot)) { spots[_at[v]] = spot = root.Count; root.Add(spot); }
                own[v] = spot;
            }
            for (int t = 0; t < _triangles.Length; t += 3)
                if (own.TryGetValue(_triangles[t], out int a) && own.TryGetValue(_triangles[t + 1], out int b) && own.TryGetValue(_triangles[t + 2], out int c)) { root[Top(b)] = Top(a); root[Top(c)] = Top(a); }
            var shells = new Dictionary<int, Shell>();
            foreach (var pair in own)
            {
                int top = Top(pair.Value);
                if (!shells.TryGetValue(top, out var shell)) shells[top] = shell = new Shell();
                shell.Points.Add(pair.Key); shell.Finger += Share(_weights[pair.Key], fingers);
            }
            var row = new List<Shell>(); Shell palm = null, thumb = null;
            foreach (var shell in shells.Values)
            {
                shell.Measure(local); shell.Finger /= shell.Points.Count;
                if (shell.Middle.magnitude > .2f) continue;   // a jewel on the sleeve
                if (shell.Finger > .6f) row.Add(shell);
                else if (palm == null || shell.Middle.magnitude < palm.Middle.magnitude) { thumb = palm; palm = shell; }
                else thumb = shell;
            }
            if (row.Count != 4 || thumb == null) return default;
            row.Sort((p, q) => (p.Base - thumb.Middle).sqrMagnitude.CompareTo((q.Base - thumb.Middle).sqrMagnitude));

            // Across the knuckles to the first finger, out along the fingers, and up from the palm toward what it holds.
            Vector3 across = (row[0].Base - row[3].Base).normalized, forward = Vector3.zero, knuckles = Vector3.zero;
            float thick = 0;
            foreach (var finger in row) { forward += finger.Centre(.35f) - finger.Centre(.05f); knuckles += finger.Centre(.12f) * .25f; thick += finger.Thick * .25f; }
            forward = Vector3.ProjectOnPlane(forward, across).normalized;
            var up = Vector3.Cross(forward, across);
            if (Vector3.Dot(up, joints[grip].localPosition - palm.Middle) < 0) up = -up;
            float near = handle + thick * .85f; var centre = knuckles + up * (handle + thick * 1.25f) + forward * (thick * .35f);

            foreach (var finger in row) Wrap(finger, local, hand, centre, across, forward, up, near, Vector3.Dot(finger.Centre(.12f) - centre, across));
            Wrap(thumb, local, hand, centre, across, -forward, up, handle + thumb.Thick * .8f, Vector3.Dot(row[0].Centre(.12f) - centre, across) + thick * .6f);
            foreach (var pair in own) _weights[pair.Key] = new BoneWeight { boneIndex0 = hand, weight0 = 1 };
            return new Hold { Closed = true, At = centre, Turn = Quaternion.LookRotation(Vector3.Cross(forward, across), across) };
        }

        // Lays a finger round the handle: its root stays in the palm, then it goes in to the handle's surface and round it for its own length.
        void Wrap(Shell finger, Vector3[] local, int hand, Vector3 centre, Vector3 across, Vector3 forward, Vector3 up, float near, float beside)
        {
            const int Steps = 48, Rooted = 9;
            var line = new Vector3[Steps + 1]; var outward = new Vector3[Steps + 1];
            Vector3 root = Vector3.ProjectOnPlane(finger.Centre(Rooted / (float)Steps) - centre, across);
            float angle = Mathf.Atan2(Vector3.Dot(root, forward), -Vector3.Dot(root, up)), far = root.magnitude, from = Vector3.Dot(finger.Centre(Rooted / (float)Steps) - centre, across);
            for (int i = 0; i <= Steps; i++)
            {
                float s = (i - Rooted) / (float)(Steps - Rooted), r = Mathf.Lerp(far, near, Mathf.SmoothStep(0, 1, s / .36f));
                outward[i] = -up * Mathf.Cos(angle) + forward * Mathf.Sin(angle);
                line[i] = centre + across * Mathf.Lerp(from, beside, Mathf.SmoothStep(0, 1, s / .55f)) + outward[i] * r;
                if (i < Rooted) line[i] = finger.Centre(i / (float)Steps); else angle += finger.Length * _stretch / Steps / r;
            }
            var home = _bind[hand].inverse;
            foreach (int v in finger.Points)
            {
                float s = Mathf.Clamp01(finger.Along(local[v])), f = s * Steps; int k = Mathf.Min((int)f, Steps - 1); f -= k;
                Vector3 way = (finger.Centre(Mathf.Min(1, s + .08f)) - finger.Centre(Mathf.Max(0, s - .08f))).normalized, belly = Vector3.ProjectOnPlane(up, way).normalized, side = Vector3.Cross(belly, way);
                Vector3 way2 = (line[k + 1] - line[k]).normalized, belly2 = Vector3.ProjectOnPlane(-Vector3.Lerp(outward[k], outward[k + 1], f), way2).normalized, side2 = Vector3.Cross(belly2, way2);
                Vector3 off = local[v] - finger.Centre(s), facing = _bind[hand].MultiplyVector(_facing[v]);
                Vector3 Turn(Vector3 d) => way2 * Vector3.Dot(d, way) + belly2 * Vector3.Dot(d, belly) + side2 * Vector3.Dot(d, side);
                _at[v] = home.MultiplyPoint3x4(Vector3.Lerp(line[k], line[k + 1], f) + Turn(off));
                _facing[v] = home.MultiplyVector(Turn(facing)).normalized;
            }
        }

        Texture2D Weigh(Transform[] joints)
        {
            var free = Array.ConvertAll(joints, j => j.name == "Hem" || j.name == "Locks" || j.name == "Train" ? 1 : j.name == "Tunic" ? .35f : j.name.StartsWith("Bell") ? .5f : 0);
            var loose = new Color32[256 * Mathf.CeilToInt(_weights.Length / 256f)];
            for (int v = 0; v < _weights.Length; v++)
            {
                var w = _weights[v];
                loose[v] = new Color32((byte)Mathf.RoundToInt(255 * (free[w.boneIndex0] * w.weight0 + free[w.boneIndex1] * w.weight1 + free[w.boneIndex2] * w.weight2 + free[w.boneIndex3] * w.weight3)), 0, 0, 255);
            }
            var map = new Texture2D(256, loose.Length / 256, TextureFormat.RGBA32, false, true) { name = "Splash loose cloth", filterMode = FilterMode.Point, hideFlags = HideFlags.HideAndDontSave };
            map.SetPixels32(loose); map.Apply(false, true);
            return map;
        }

        public void Dispose() { SculptureCache.Free(Body); SculptureCache.Free(Loose); }
    }
}
