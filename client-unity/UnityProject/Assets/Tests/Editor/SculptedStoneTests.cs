using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net.Protocol;
using Unity.Collections;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedStoneTests
    {
        const BindingFlags Hidden = BindingFlags.NonPublic | BindingFlags.Instance;

        [Test]
        public void PaintedMineralsAndOpeningsCompileForTheWeb()
        {
            var shader = Resources.Load<Shader>("Relief/Stone");
            Assert.IsNotNull(shader);
            var compiler = typeof(RegionShaderWebCompileEditModeTests).GetMethod(
                "FragmentErrorsOnWeb", BindingFlags.NonPublic | BindingFlags.Static);
            Assert.IsNotNull(compiler);
            var errors = (string[])compiler.Invoke(null, new object[] { shader, Array.Empty<string>() });
            Assert.IsEmpty(errors, string.Join("\n", errors));
        }

        [Test]
        public void FourJoinedChunksKeepGlobalCoordinatesAcrossTheCrossing()
        {
            using var world = new RegionRelief();
            var type = typeof(RegionRelief);
            void Field(string name, object value) => type.GetField(name, Hidden).SetValue(world, value);
            type.GetProperty("Root").SetValue(world, new GameObject("Four chunks"));
            var tiles = new byte[32 * 32];
            var regions = new byte[tiles.Length];
            int written = 0;
            for (int y = 13; y < 19; y++)
            for (int x = 13; x < 19; x++)
            {
                tiles[y * 32 + x] = x % 2 == 0 ? MapBlob.Wall : MapBlob.Low;
                regions[y * 32 + x] = (byte)(y - 12);
                written++;
            }
            Field("_map", new MapBlob(32, 32, tiles, new byte[tiles.Length], regions));
            Field("_w", 32);
            Field("_h", 32);
            Field("_fitted", new bool[tiles.Length]);
            Field("_site", new bool[tiles.Length]);
            Field("_shade", new byte[tiles.Length * 9]);
            type.GetMethod("ReadLibrary", Hidden).Invoke(world, null);
            type.GetMethod("Masonry", Hidden).Invoke(world, new object[] { null });
            var walls = world.Root.GetComponentsInChildren<MeshFilter>();
            Assert.AreEqual(4, walls.Length);
            var seen = new bool[tiles.Length];
            foreach (var filter in walls)
            {
                using var data = MeshUtility.AcquireReadOnlyMeshData(filter.sharedMesh);
                using var keys = new NativeArray<Vector2>(data[0].vertexCount, Allocator.Temp);
                using var points = new NativeArray<Vector3>(keys.Length, Allocator.Temp);
                data[0].GetUVs(0, keys);
                data[0].GetVertices(points);
                for (int i = 0; i < keys.Length; i++)
                {
                    var cell = -keys[i];
                    int x = (int)cell.x, y = (int)cell.y;
                    var point = filter.transform.TransformPoint(new Vector3(points[i].x, 0, points[i].z));
                    var centre = ArenaView.WorldPoint(cell.x * 32, cell.y * 32);
                    if (Mathf.Abs(point.x - centre.x) > .501f ||
                        Mathf.Abs(point.y - centre.y) > .501f * ArenaView.GroundSquash ||
                        cell.x != x + .5f || cell.y != y + .5f || tiles[32 * y + x] == 0)
                        Assert.Fail("Unexpected wall position or owner " + point + ", " + cell);
                    seen[32 * y + x] = true;
                }
            }
            Assert.AreEqual(written, seen.Count(v => v));
        }

        [Test]
        public void ShadowOfTheRemovedStoneClearsWithoutRemovingOtherContactPaint()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null ||
                !SystemInfo.supports2DArrayTextures || !SystemInfo.SupportsTextureFormat(TextureFormat.R8)) return;
            var tiles = new byte[400];
            tiles[188] = MapBlob.Wall;
            tiles[189] = MapBlob.Low;
            var map = new MapBlob(20, 20, tiles, new byte[400],
                Enumerable.Repeat((byte)4, 400).ToArray(), MapBlob.GroundTerrainMap);
            var parent = new GameObject("Shadow test");
            RegionGround ground = null;
            RegionRelief world = null;
            try
            {
                ground = RegionGround.CreateRelief(parent.transform, map, 1);
                world = RegionRelief.Create(parent.transform, map, ground);
                var wash = (Texture2D)ground.Material.GetTexture("_Contact");
                var rest = (byte[])typeof(RegionRelief).GetField("_withoutStone", Hidden).GetValue(world);
                var full = (byte[])wash.GetRawTextureData().Clone();
                Assert.IsFalse(full.SequenceEqual(rest));
                var first = map.WithDestroyedTerrain(new uint[] { 188 });
                Assert.IsTrue(world.Refresh(first));
                var one = (byte[])wash.GetRawTextureData().Clone();
                Assert.IsFalse(one.SequenceEqual(rest));
                Assert.IsFalse(one.SequenceEqual(full));
                uint previous = wash.updateCount;
                Assert.IsTrue(world.Refresh(first));
                Assert.AreEqual(previous, wash.updateCount);
                var both = map.WithDestroyedTerrain(new uint[] { 188, 189 });
                Assert.IsTrue(world.Refresh(both));
                Assert.IsTrue(rest.SequenceEqual(wash.GetRawTextureData()));
                Assert.IsTrue(world.Refresh(first));
                Assert.IsTrue(one.SequenceEqual(wash.GetRawTextureData()));
                Assert.IsTrue(world.Refresh(map));
                Assert.IsTrue(full.SequenceEqual(wash.GetRawTextureData()));
            }
            finally
            {
                world?.Dispose();
                ground?.Dispose();
                Object.DestroyImmediate(parent);
            }
        }
    }
}
