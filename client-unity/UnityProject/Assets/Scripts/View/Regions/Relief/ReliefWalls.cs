using System.Collections.Generic;
using Roguehalla.Net.Protocol;
using UnityEngine;
using UnityEngine.Rendering;

namespace Roguehalla.Client
{
    /// <summary>Joins exposed faces and crowns in tile chunks using public wall heights.</summary>
    public sealed partial class RegionRelief
    {
        const int Span = 16;
        static readonly int[] StepX = { 0, 1, 0, -1 };
        static readonly int[] StepY = { -1, 0, 1, 0 };
        static readonly string[] StoneKeys =
        {
            "Stone/Limestone/", "Stone/Basalt/", "Stone/Timber/", "Stone/Ruin/",
            "Stone/Glacier/", "Stone/Sandstone/", "Stone/Temple/"
        };

        int Rank(int x, int y)
        {
            if (x < 0 || y < 0 || x >= _w || y >= _h) return 2;
            int i = y * _w + x;
            if (_gateCells.Contains(i)) return 0;
            var kind = _terrain == null ? TerrainKind.None : (TerrainKind)_terrain[i];
            if (kind == TerrainKind.Lava || kind == TerrainKind.Crevasse) return 0;
            switch (_map.Tiles[i])
            {
                case MapBlob.Wall: return 2;
                case MapBlob.Low: return 1;
                default: return 0;
            }
        }

        static int Pattern(int x, int y)
        {
            unchecked
            {
                uint value = ((uint)(x + 41) * 73856093u) ^ ((uint)(y + 71) * 19349663u)
                    ^ ((uint)(x * y + 3) * 83492791u);
                return (int)(value % 6u);
            }
        }

        // Keep the pre-wall contact wash. After an opening, repaint only surviving
        // stone into a reusable buffer so grass and neighbouring shadows keep their shape.
        readonly List<int> _wallContacts = new List<int>();
        byte[] _withoutStone, _underStone;
        Material _contactReceiver;

        void PaintWallContacts()
        {
            System.Buffer.BlockCopy(_withoutStone, 0, _underStone, 0, _withoutStone.Length);
            foreach (int i in _wallContacts)
            {
                if (_cut[i] != 0) continue;
                float strength = _naturalRank[i] == 2 ? 1f : .64f;
                Stamp(_underStone, i % _w + .64f, i / _w + .62f, 1.1f, 1.05f, strength);
            }
        }

        void Masonry(TempleLayout temple)
        {
            PrepareNatural(temple);
            var batch = new List<CombineInstance>(512);
            // Wall templates have no brush animation. Store the negative centre of
            // the owning public tile in that channel, including the faces on a seam.
            // This survives the join and costs no extra vertex stream or draw calls.
            var owners = new List<Vector2>();
            Vector2 source = Vector2.zero;
            int vertices = 0;
            void Add(string key, Vector3 corner, int turn, float height)
            {
                Mesh mesh = Template(_book[key]);
                var rotation = Direction(turn);
                var half = new Vector3(.5f, 0, .5f);
                var offset = corner + half - rotation * half;
                batch.Add(new CombineInstance
                {
                    mesh = mesh, transform = Matrix4x4.TRS(offset, rotation, new Vector3(1, height, 1))
                });
                vertices += mesh.vertexCount;
                while (owners.Count < vertices) owners.Add(source);
            }

            for (int row = 0; row < _h; row += Span)
            for (int col = 0; col < _w; col += Span)
            {
                batch.Clear();
                owners.Clear();
                vertices = 0;
                for (int y = row; y < Mathf.Min(row + Span, _h); y++)
                for (int x = col; x < Mathf.Min(col + Span, _w); x++)
                {
                    int i = y * _w + x;
                    if (_fitted[i]) continue;
                    int height = Rank(x, y);
                    if (height == 0) continue;
                    WallCount++;
                    int region = _map.Regions == null ? 0 : _map.Regions[i];
                    var style = _terrain != null && _terrain[i] == (byte)TerrainKind.Fence ?
                        WallStyle.Timber : RegionThemes.Get(region).Wall;
                    if (temple != null && temple.Found && temple.Contains(x, y) && height == 2)
                        style = WallStyle.Temple;
                    bool natural = _naturalStyle[i] != 0;
                    string prefix = natural ? NaturalPrefix(i) : StoneKeys[(int)style];
                    source = new Vector2(-x - .5f, -y - .5f);
                    Vector3 corner = new Vector3(x - col, 0, y - row);
                    int mask = 0;
                    for (int side = 0; side < 4; side++)
                    {
                        int other = Rank(x + StepX[side], y + StepY[side]);
                        if (other >= height) continue;
                        mask |= 1 << side;
                        string face = other == 1 ? "HighToLowLip" : height == 2 ? "FaceHigh" : "FaceLow";
                        Add(prefix + face, corner, (side + 2) & 3, 1);
                    }
                    string cap;
                    if (natural)
                    {
                        int edges = NaturalSelection.Edges(x, y, mask);
                        cap = _naturalCore[i] ? "Core_0_" + edges.ToString("X") + "_0" :
                            "Cap_" + mask.ToString("X") + "_" + edges.ToString("X") + "_" + NaturalSelection.Variant(x, y);
                    }
                    else cap = "Cap_" + "0123456789ABCDEF"[mask] + "_" + Pattern(x, y);
                    Add(prefix + cap, corner, 0, height == 2 ? 1f : .44f / 1.07f);
                    _wallContacts.Add(i);
                }
                if (batch.Count == 0) continue;
                var mesh = Own(new Mesh { name = "Rampart " + col + " " + row });
                if (vertices > 65534) mesh.indexFormat = IndexFormat.UInt32;
                mesh.CombineMeshes(batch.ToArray(), true, true);
                if (mesh.vertexCount != owners.Count)
                    throw new System.InvalidOperationException("Joined wall lost a source vertex");
                mesh.SetUVs(0, owners);
                var bounds = mesh.bounds;
                // Allow for the maximum projected upper ridge while culling at the camera edge.
                bounds.Expand(.72f);
                mesh.bounds = bounds;
                mesh.UploadMeshData(true);
                Show(mesh, Foot(col, row), Quaternion.identity, Vector3.one, _stone);
            }
        }
    }
}
