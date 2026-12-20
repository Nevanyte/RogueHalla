using System.Collections.Generic;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>One-time construction of the small quest models. Each has a fixed
    /// support and a separately pivoted part, with the same enamel and contour
    /// treatment as the other field objects. Units are tiles, Y is up.</summary>
    internal sealed partial class QuestCarving
    {
        const int Coal = 0x252041, Iron = 0x56567d, Edge = 0xadb7d3,
            Wood = 0x7c443b, Rust = 0xb55533, Brass = 0xea9b43, Gold = 0xffce68,
            Light = 0xfff3c6, Pearl = 0xfff8e6, Ruby = 0xe1324e, Flame = 0xff6434,
            Dusk = 0x683570, Lilac = 0xd99cfa, Moss = 0x318264, Acid = 0xb4eb57,
            Teal = 0x178e91, Jade = 0x59e4bc, Pine = 0x154454, Blue = 0x3881c4, Ice = 0x87edff;

        internal readonly string Stand, Token;
        internal readonly Vector3 Joint;
        internal readonly Motion Movement;
        internal enum Motion { Hover, Rock, Turn, Wave, Balance, Breathe, Flame, Bell, Gate, Orbit }

        QuestCarving(FieldBook book, string key, Cut support, Cut moving, Vector3 joint, Motion movement)
        {
            Stand = "Quest stand " + key;
            Token = "Quest token " + key;
            Joint = joint;
            Movement = movement;
            book.Add(Stand, support.Finish(Stand));
            book.Add(Token, moving.Finish(Token));
        }

        static Vector3 V(float x, float y, float z = 0) => new Vector3(x, y, z);

        // Flat facets with a joined ink shell. Adjacent faces share only the shell
        // normal, so a ridged roof keeps its hard edges in the light.
        sealed partial class Cut
        {
            readonly List<Vector3> _points = new List<Vector3>();
            readonly List<Vector3> _normals = new List<Vector3>();
            readonly List<int> _triangles = new List<int>();
            readonly List<Color32> _tints = new List<Color32>();
            readonly Dictionary<Vector3, Vector3> _shell = new Dictionary<Vector3, Vector3>();

            void Corner(Vector3 p, Vector3 n, int color)
            {
                _shell.TryGetValue(p, out var joined);
                _shell[p] = joined + n;
                _points.Add(p);
                _normals.Add(n);
                _tints.Add(new Color32((byte)(color >> 16), (byte)(color >> 8), (byte)color,
                    color == Light || color == Ice || color == Jade ? (byte)225 : (byte)32));
            }

            void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 inside, int color)
            {
                var cross = Vector3.Cross(b - a, c - a);
                if (cross.sqrMagnitude < 1e-11f) return;
                if (Vector3.Dot(cross, a - inside) < 0)
                {
                    (b, c) = (c, b);
                    cross = -cross;
                }
                int start = _points.Count;
                var n = cross.normalized;
                Corner(a, n, color); Corner(b, n, color); Corner(c, n, color);
                _triangles.Add(start); _triangles.Add(start + 1); _triangles.Add(start + 2);
            }

            void Side(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 inside, int color)
            {
                Face(a, b, c, inside, color);
                Face(a, c, d, inside, color);
            }

            // Tapered round or square shaft along any segment.
            public void Shaft(Vector3 a, Vector3 b, float foot, float tip, int color, int sides = 7)
            {
                var axis = (b - a).normalized;
                var u = Vector3.Cross(axis, Mathf.Abs(axis.z) > .9f ? Vector3.up : Vector3.forward).normalized;
                var v = Vector3.Cross(axis, u);
                var middle = (a + b) * .5f;
                Vector3 Ring(int i)
                {
                    float t = (i % sides + .5f) * (2 * Mathf.PI / sides);
                    return u * Mathf.Cos(t) + v * Mathf.Sin(t);
                }
                var from = Ring(0);
                for (int i = 1; i <= sides; i++)
                {
                    var to = Ring(i);
                    var p = a + from * foot; var q = a + to * foot;
                    var r = b + to * tip; var s = b + from * tip;
                    Side(p, q, r, s, middle, color);
                    Face(a, p, q, middle, color); Face(b, r, s, middle, color);
                    from = to;
                }
            }

            public void Rod(Vector3 a, Vector3 b, float width, int color, int sides = 6) =>
                Shaft(a, b, width, width, color, sides);

            public void Lathe(float bottom, float top, float r0, float r1, int color, int sides = 8) =>
                Shaft(V(0, bottom), V(0, top), r0, r1, color, sides);

            public void Gem(Vector3 center, Vector3 radii, int color, int sides = 7)
            {
                Vector3 Point(int i, float height, float scale)
                {
                    float t = (i % sides) * (2 * Mathf.PI / sides);
                    return center + V(Mathf.Cos(t) * radii.x * scale, height * radii.y, Mathf.Sin(t) * radii.z * scale);
                }
                var top = center + Vector3.up * radii.y;
                var bottom = center - Vector3.up * radii.y;
                for (int i = 0; i < sides; i++)
                {
                    var a = Point(i, -.4f, .88f); var b = Point(i + 1, -.4f, .88f);
                    var c = Point(i + 1, .31f, 1); var d = Point(i, .31f, 1);
                    Face(bottom, a, b, center, color);
                    Side(a, b, c, d, center, color);
                    Face(top, c, d, center, color);
                }
            }

            public void Box(Vector3 center, Vector3 size, int color, float roll = 0)
            {
                var rotation = Quaternion.AngleAxis(roll, Vector3.forward);
                Vector3 At(int i, int layer)
                {
                    var dx = i == 0 || i == 3 ? -1 : 1;
                    return center + rotation * V(dx * size.x, (i < 2 ? -1 : 1) * size.y, layer * size.z) * .5f;
                }
                for (int i = 0; i < 4; i++)
                {
                    int j = (i + 1) % 4;
                    Side(At(i, -1), At(i, 1), At(j, 1), At(j, -1), center, color);
                }
                foreach (int z in new[] { -1, 1 }) Side(At(0, z), At(1, z), At(2, z), At(3, z), center, color);
            }

            public void Arc(Vector3 center, float radius, float width, int color, float start = 0, float span = 360, float tilt = 0)
            {
                var q = Quaternion.AngleAxis(tilt, Vector3.right);
                Vector3 P(float degrees)
                {
                    float t = degrees * Mathf.Deg2Rad;
                    return center + q * V(Mathf.Cos(t), Mathf.Sin(t)) * radius;
                }
                int count = Mathf.Max(3, Mathf.CeilToInt(Mathf.Abs(span) / 24));
                var from = P(start);
                for (int i = 1; i <= count; i++)
                {
                    var to = P(start + span * i / count);
                    Rod(from, to, width, color, 5);
                    from = to;
                }
            }

            public Mesh Finish(string key)
            {
                int count = _points.Count;
                for (int i = 0; i < count; i++)
                {
                    var point = _points[i];
                    _points.Add(point);
                    _normals.Add(_shell[point].normalized);
                    _tints.Add(new Color32(0, 0, 0, 255));
                    _triangles.Add(_triangles[i] + count);
                }
                var mesh = new Mesh { name = key };
                mesh.SetVertices(_points);
                mesh.SetNormals(_normals);
                SrgbMeshColors.Upload(mesh, _tints.ToArray(), new Color[count * 2], count * 2);
                mesh.SetTriangles(_triangles, 0);
                mesh.UploadMeshData(true);
                return mesh;
            }
        }
    }
}
