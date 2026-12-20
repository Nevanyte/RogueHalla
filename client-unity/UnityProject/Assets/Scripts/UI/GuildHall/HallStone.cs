using System;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace Roguehalla.Client
{
    /// <summary>The walkable Guild Hall is a top-left pixel plan. Render it in the
    /// same orthographic space and true vertex depth as the arena figures.</summary>
    internal static class HallStone
    {
        [Serializable] sealed class Layout
        {
            public int schemaVersion;
            public Group[] groups;
        }
        [Serializable] sealed class Group
        {
            public string asset;
            public int vertexOffset, vertexCount, indexOffset, indexCount;
        }

        internal const float Tile = 32;
        internal static Vector3 Point(Vector2 seat) =>
            new Vector3((seat.x - 448) / Tile, (288 - seat.y) / Tile, 0);

        static Vector3 Carve(float u, float v, float height)
        {
            var point = Point(new Vector2(u, v));
            // One room pixel down has the same depth as in Figure.shader.
            // The floor shares the figure's foot plane. Higher surfaces come forward.
            float rise = .68f * height / Tile;
            point.z = 17 + point.y * .80228f - rise * 1.24645f;
            point.y += rise;
            return point;
        }

        // Split the one conditional doorway so it follows the training offer without
        // changing the rest of the hall. Material colours are painted into the source.
        public static void Open(byte[] bank, string text, out Mesh hall, out Mesh door)
        {
            var layout = JsonUtility.FromJson<Layout>(text);
            if (layout == null || layout.schemaVersion != 1 || layout.groups?.Length != 41)
                throw new InvalidDataException("Guild Hall groups");
            using var stream = new MemoryStream(bank, false);
            using var read = new BinaryReader(stream);
            hall = Cut(read, layout.groups, false);
            try { door = Cut(read, layout.groups, true); }
            catch { SculptureCache.Free(hall); throw; }
        }

        static Mesh Cut(BinaryReader read, Group[] src, bool training)
        {
            int n = 0, t = 0;
            foreach (var g in src)
            {
                if ((g.asset == "Training") != training) continue;
                if (g.vertexCount < 1 || g.vertexCount > 65535 - n ||
                    g.indexCount < 3 || g.indexCount % 3 != 0 || g.indexCount > 300000 - t)
                    throw new InvalidDataException("Guild Hall dimensions");
                n += g.vertexCount;
                t += g.indexCount;
            }
            if (n == 0) throw new InvalidDataException("Missing Guild Hall surface");
            var points = new Vector3[n];
            var colours = new Color[n];
            var triangles = new int[t];
            int start = 0, j = 0;
            foreach (var g in src)
            {
                if ((g.asset == "Training") != training) continue;
                read.BaseStream.Position = g.vertexOffset;
                for (int i = 0; i < g.vertexCount; i++)
                {
                    var p = Carve(read.ReadSingle(), read.ReadSingle(), read.ReadSingle());
                    if (!(p.sqrMagnitude < 2000)) throw new InvalidDataException("Guild Hall vertex");
                    points[start + i] = p;
                    colours[start + i] = SrgbMeshColors.ToLinear(
                        new Color32(read.ReadByte(), read.ReadByte(), read.ReadByte(), read.ReadByte()));
                }
                read.BaseStream.Position = g.indexOffset;
                for (int i = 0; i < g.indexCount; i++)
                {
                    int local = read.ReadUInt16();
                    if (local >= g.vertexCount) throw new InvalidDataException("Guild Hall index");
                    triangles[j++] = start + local;
                }
                start += g.vertexCount;
            }
            var mesh = new Mesh { name = training ? "Training door" : "Guild Hall" };
            mesh.vertices = points;
            SrgbMeshColors.UploadLinear(mesh, colours);
            mesh.triangles = triangles;
            mesh.UploadMeshData(true);
            return mesh;
        }

        public static MeshRenderer Install(Transform parent, Mesh source, Material pigment)
        {
            var go = new GameObject(source.name) { layer = parent.gameObject.layer };
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = source;
            var skin = go.AddComponent<MeshRenderer>();
            skin.sharedMaterial = pigment;
            skin.shadowCastingMode = ShadowCastingMode.Off;
            skin.receiveShadows = false;
            return skin;
        }
    }
}
