using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;

namespace Roguehalla.Client
{
    /// <summary>Loads the position, normal and pigment streams of the requested scenery meshes.</summary>
    public sealed partial class RegionRelief
    {
        // RHG1, little-endian. Load only requested templates. Each entry has local
        // bounds, normalised positions, normals, pigment, brush tags and triangles.
        const int RecordBytes = 14;

        sealed class Entry
        {
            internal string Id;
            internal int Offset, Count, Indices;
            internal byte Family;
            internal Vector3 Low, Step;
            internal Mesh Mesh;
        }

        readonly Dictionary<string, Entry> _book = new Dictionary<string, Entry>(StringComparer.Ordinal);
        readonly Dictionary<string, List<Entry>> _groups = new Dictionary<string, List<Entry>>(StringComparer.Ordinal);
        byte[] _raw;

        void ReadLibrary()
        {
            var data = Resources.Load<TextAsset>("Relief/Relief");
            if (!data) throw new InvalidOperationException("Missing relief library");
            _raw = data.bytes;
            Resources.UnloadAsset(data);
            if (_raw.Length < 8 || BitConverter.ToInt32(_raw, 0) != 0x31474852)
                throw new InvalidOperationException("Relief library header");
            int records = BitConverter.ToInt32(_raw, 4), p = 8;
            if (records < 1 || records > 4096) throw new InvalidOperationException("Relief record count");
            for (int m = 0; m < records; m++)
            {
                Require(p, 2);
                int len = _raw[p++];
                var entry = new Entry { Family = _raw[p++] };
                Require(p, len + 32);
                string id = Encoding.ASCII.GetString(_raw, p, len);
                p += len;
                int split = id.IndexOf('/');
                if (split < 1 || entry.Family > 4) throw new InvalidOperationException("Relief entry");
                string key = id.Substring(0, split);
                entry.Id = id;
                entry.Low = BoundsPoint(p);
                entry.Step = (BoundsPoint(p + 12) - entry.Low) / 65535f;
                entry.Count = BitConverter.ToInt32(_raw, p + 24);
                entry.Indices = BitConverter.ToInt32(_raw, p + 28);
                if (entry.Count < 3 || entry.Count >= 65536 || entry.Indices < 3 ||
                    entry.Indices > 1200000 || entry.Indices % 3 != 0)
                    throw new InvalidOperationException("Relief size " + id);
                p += 32;
                entry.Offset = p;
                int size = entry.Count * RecordBytes + entry.Indices * 2;
                Require(p, size);
                p += size;
                _book.Add(id, entry);
                if (!_groups.TryGetValue(key, out var list)) _groups.Add(key, list = new List<Entry>());
                list.Add(entry);
            }
            if (p != _raw.Length) throw new InvalidOperationException("Trailing relief bytes");
        }

        void Require(int start, int count)
        {
            if (count < 0 || start < 0 || start > _raw.Length - count)
                throw new InvalidOperationException("Truncated relief data");
        }

        Vector3 BoundsPoint(int p)
        {
            return new Vector3(BitConverter.ToSingle(_raw, p), BitConverter.ToSingle(_raw, p + 4),
                BitConverter.ToSingle(_raw, p + 8));
        }

        int Word(int p) => _raw[p] | _raw[p + 1] << 8;

        // The four natural banks share the same geometry family. The material needs
        // distinct pigment recipes on both a joined crown and a newly exposed side.
        static byte Mineral(Entry entry)
        {
            if (entry.Id.StartsWith("Natural/Basalt/", StringComparison.Ordinal)) return 5;
            if (entry.Id.StartsWith("Natural/Ruin/", StringComparison.Ordinal)) return 6;
            if (entry.Id.StartsWith("Natural/Glacier/", StringComparison.Ordinal)) return 7;
            if (entry.Id.StartsWith("Natural/Sandstone/", StringComparison.Ordinal)) return 8;
            return entry.Family;
        }

        Mesh Template(Entry entry)
        {
            if (entry.Mesh) return entry.Mesh;
            int count = entry.Count;
            var points = new Vector3[count];
            var normals = new Vector3[count];
            var paint = new Color32[count];
            // Unjoined wall pieces are pooled returns. They belong to the surviving
            // neighbour and get hidden by Refresh when that neighbour also opens.
            bool wall = entry.Id.StartsWith("Stone/", StringComparison.Ordinal) ||
                entry.Id.StartsWith("Natural/", StringComparison.Ordinal);
            // Mark only fitted masonry, leaving shared roof, door and decorative
            // effects independent. Their original brush weights stay in the fraction.
            bool partition = entry.Id.StartsWith("Grand/Inner_", StringComparison.Ordinal) ||
                entry.Id.EndsWith("/Walls0", StringComparison.Ordinal);
            byte pigment = Mineral(entry);
            var pen = new Vector2[count];
            var triangles = new ushort[entry.Indices];
            int p = entry.Offset;
            for (int i = 0; i < count; i++, p += RecordBytes)
            {
                points[i] = new Vector3(
                    entry.Low.x + Word(p) * entry.Step.x,
                    entry.Low.y + Word(p + 2) * entry.Step.y,
                    entry.Low.z + Word(p + 4) * entry.Step.z);
                normals[i] = new Vector3(unchecked((sbyte)_raw[p + 6]) / 127f,
                    unchecked((sbyte)_raw[p + 7]) / 127f, unchecked((sbyte)_raw[p + 8]) / 127f);
                paint[i] = new Color32(_raw[p + 9], _raw[p + 10], _raw[p + 11], pigment);
                pen[i] = wall ? new Vector2(-1, 0) :
                    new Vector2((partition ? 2 : 0) + _raw[p + 12] / 255f, _raw[p + 13] / 255f);
            }
            for (int i = 0; i < triangles.Length; i++, p += 2)
            {
                ushort n = (ushort)Word(p);
                if (n >= count) throw new InvalidOperationException("Invalid index in " + entry.Id);
                triangles[i] = n;
            }
            var mesh = Own(new Mesh { name = entry.Id });
            mesh.vertices = points;
            mesh.normals = normals;
            SrgbMeshColors.Upload(mesh, paint, new Color[count], count);
            mesh.uv = pen;
            mesh.SetTriangles(triangles, 0);
            var bounds = mesh.bounds;
            bounds.Expand(pigment > 4 ? .72f : .31f);
            mesh.bounds = bounds;
            if (entry.Family != 2 && entry.Family != 4) mesh.UploadMeshData(true);
            entry.Mesh = mesh;
            return mesh;
        }

        void CloseLibrary()
        {
            // Temporary cap and side templates are already combined in spatial chunks.
            foreach (string group in new[] { "Stone", "Natural" })
                if (_groups.TryGetValue(group, out var stones))
                    foreach (var entry in stones)
                        if (entry.Mesh && !_reveals.ContainsKey(entry.Id)) RegionUtil.Kill(entry.Mesh);
            _book.Clear();
            _groups.Clear();
            _raw = null;
        }

        // Local X and Z measure tiles. The orthographic view projects south down
        // the screen, with exactly the same scale as ArenaView.WorldPoint.
        static readonly Quaternion Pitch = Quaternion.AngleAxis(
            Mathf.Asin(ArenaView.GroundSquash) * Mathf.Rad2Deg, Vector3.right);
        static Quaternion Direction(int turn) => Quaternion.Euler(0, -90 * (turn & 3), 0);
        static Vector3 Foot(float x, float y) => new Vector3(x, -ArenaView.GroundSquash * y, 0);

        MeshRenderer Show(Mesh mesh, Vector3 foot, Quaternion turn, Vector3 scale, Material material)
        {
            var root = new GameObject(mesh.name);
            var tr = root.transform;
            tr.SetParent(Root.transform, false);
            tr.localPosition = foot;
            tr.localRotation = Pitch * turn;
            tr.localScale = scale;
            var filter = root.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            var r = root.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            r.sortingOrder = 1100;
            r.allowOcclusionWhenDynamic = false;
            RendererCount++;
            if (material == _stone || material == _outlet) _stones.Add(r);
            Cast(mesh.name, r, filter);
            TrackAmbience(mesh, r, turn, scale);
            TrackGlowSite(mesh.name, r, foot, turn, scale);
            return r;
        }
    }
}
