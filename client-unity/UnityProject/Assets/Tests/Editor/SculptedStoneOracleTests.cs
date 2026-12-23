using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net.Protocol;
using Unity.Collections;
using UnityEditor;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedStoneOracleTests
    {
        [Test]
        public void EveryTriangleRetainsTheTileThatCanRemoveItDownToTheBottomEdge()
        {
            // Assemble just the rampart so this also exercises the mesh on a null render device.
            var tiles = new byte[64];
            tiles[27] = MapBlob.Wall;
            tiles[28] = MapBlob.Low;
            // Built stone. The natural rock of the five regions is one landform with its own tests (WorldRockTests).
            var map = new MapBlob(8, 8, tiles, new byte[64], new byte[64]);
            using var world = new RegionRelief();
            var type = typeof(RegionRelief);
            const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Instance;
            void Field(string name, object value) => type.GetField(name, flags).SetValue(world, value);
            type.GetProperty("Root").SetValue(world, new GameObject("Glacier ownership"));
            Field("_map", map);
            Field("_w", 8);
            Field("_h", 8);
            Field("_fitted", new bool[64]);
            Field("_site", new bool[64]);
            Field("_shade", new byte[64 * 9]);
            type.GetMethod("ReadLibrary", flags).Invoke(world, null);
            type.GetMethod("Masonry", flags).Invoke(world, new object[] { null });
            var chunk = world.Root.GetComponentInChildren<MeshFilter>().sharedMesh;
            using var data = MeshUtility.AcquireReadOnlyMeshData(chunk);
            using var keys = new NativeArray<Vector2>(data[0].vertexCount, Allocator.Temp);
            using var positions = new NativeArray<Vector3>(keys.Length, Allocator.Temp);
            data[0].GetUVs(0, keys);
            data[0].GetVertices(positions);
            int high = 0, low = 0, bases = 0;
            for (int i = 0; i < keys.Length; ++i)
            {
                // The negative UV pair identifies the source cell centre even at a shared edge.
                var cell = -keys[i];
                if (cell == new Vector2(3.5f, 3.5f)) high++;
                else if (cell == new Vector2(4.5f, 3.5f)) low++;
                else Assert.Fail("Wall has no unambiguous source cell at vertex " + i + " (" + keys[i] + ")");
                var v = positions[i];
                Assert.LessOrEqual(Mathf.Abs(v.x - cell.x), .501f);
                Assert.LessOrEqual(Mathf.Abs(v.z - cell.y), .501f);
                if (v.y < .069f) bases++;
            }
            Assert.Greater(high, 20);
            Assert.Greater(low, 20);
            Assert.Greater(bases, 4);
            var indices = data[0].GetIndexData<ushort>();
            for (int i = 0; i < indices.Length; i += 3)
            {
                Assert.AreEqual(keys[indices[i]], keys[indices[i + 1]]);
                Assert.AreEqual(keys[indices[i]], keys[indices[i + 2]]);
            }
        }
    }
}
