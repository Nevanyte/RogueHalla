using System.Collections.Generic;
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
    public sealed class SculptedFootholdTests
    {
        const BindingFlags Hidden = BindingFlags.NonPublic | BindingFlags.Instance;
        static readonly System.Type Type = typeof(RegionRelief);
        static T Read<T>(RegionRelief room, string key) => (T)Type.GetField(key, Hidden).GetValue(room);
        static void Write(RegionRelief room, string key, object value) => Type.GetField(key, Hidden).SetValue(room, value);

        [Test]
        public void LowAndHighTilesStaySolidAndGateThresholdsRemainIndependent()
        {
            var tiles = new byte[48];
            tiles[7] = tiles[13] = MapBlob.Wall;
            tiles[8] = MapBlob.Low;
            var before = (byte[])tiles.Clone();
            var map = new MapBlob(8, 6, tiles);
            using var room = new RegionRelief();
            Write(room, "_w", 8);
            Write(room, "_h", 6);
            var gates = Read<HashSet<int>>(room, "_gateCells");
            gates.Add(13);
            gates.Add(14);
            var mat = new Material(Resources.Load<Shader>("Relief/Stone"));
            Write(room, "_stone", mat);
            var mark = Type.GetMethod("MarkFooting", Hidden);
            try
            {
                mark.Invoke(room, new object[] { map });
                var tex = Read<Texture2D>(room, "_footing");
                Assert.AreSame(tex, mat.GetTexture("_Footing"));
                Assert.That(tex.filterMode, Is.EqualTo(FilterMode.Point));
                Assert.That(tex.wrapMode, Is.EqualTo(TextureWrapMode.Clamp));
                Assert.That(tex.format, Is.EqualTo(TextureFormat.R8));
                Assert.That(tex.mipmapCount, Is.EqualTo(1));
                var bytes = tex.GetRawTextureData<byte>();
                Assert.That(bytes.Length, Is.EqualTo(48));
                for (int i = 0; i < bytes.Length; i++)
                {
                    int want = i == 13 || i == 14 ? 127 : i == 7 || i == 8 ? 255 : 0;
                    Assert.AreEqual(want, bytes[i], "cell " + i);
                }
                var scratch = Read<byte[]>(room, "_surface");
                var floor = new MapBlob(8, 6, new byte[48]);
                mark.Invoke(room, new object[] { floor });
                Assert.AreSame(tex, Read<Texture2D>(room, "_footing"));
                Assert.AreSame(scratch, Read<byte[]>(room, "_surface"));
                Assert.AreEqual(0, tex.GetRawTextureData<byte>()[7]);
                Assert.AreEqual(127, tex.GetRawTextureData<byte>()[13]);
                mark.Invoke(room, new object[] { map });
                Assert.AreEqual(255, tex.GetRawTextureData<byte>()[7]);
                CollectionAssert.AreEqual(before, tiles);
            }
            finally { Object.DestroyImmediate(mat); }
        }

        [Test]
        public void DividersAndBuildingWallsKeepTheirBrushDataSeparateFromRoofsAndGates()
        {
            using var room = new RegionRelief();
            Type.GetMethod("ReadLibrary", Hidden).Invoke(room, null);
            var table = Read<System.Collections.IDictionary>(room, "_book");
            int dividers = 0, others = 0, buildings = 0, wicks = 0;
            foreach (string key in table.Keys)
            {
                bool building = key.EndsWith("/Walls0");
                if (!key.StartsWith("Grand/") && !key.StartsWith("Pillar/") && !building &&
                    !key.EndsWith("/CoverRoof0")) continue;
                var mesh = (Mesh)Type.GetMethod("Template", Hidden).Invoke(room, new[] { table[key] });
                bool divider = key.StartsWith("Grand/Inner_");
                if (divider) dividers++;
                else if (building) buildings++;
                else others++;
                using var data = MeshUtility.AcquireReadOnlyMeshData(mesh);
                using var pen = new NativeArray<Vector2>(data[0].vertexCount, Allocator.Temp);
                data[0].GetUVs(0, pen);
                int marked = 0;
                for (int i = 0; i < pen.Length; i++)
                {
                    if (pen[i].x > 1.5f) marked++;
                    if (building && pen[i].y > .8f) wicks++;
                }
                Assert.AreEqual(divider || building ? pen.Length : 0, marked, key);
            }
            Assert.AreEqual(4, dividers);
            Assert.Greater(others, 30);
            Assert.AreEqual(5, buildings);
            Assert.Greater(wicks, 0);
        }

        [Test]
        public void MaskFollowsConfirmedBreachesAndClearsAbsentActors()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null || !SystemInfo.supports2DArrayTextures ||
                !SystemInfo.SupportsTextureFormat(TextureFormat.R8)) return;
            var tiles = new byte[400];
            for (int x = 4; x <= 16; x++) tiles[180 + x] = MapBlob.Wall;
            var map = new MapBlob(20, 20, tiles, new byte[400],
                Enumerable.Repeat((byte)1, 400).ToArray(), MapBlob.GroundTerrainMap);
            var root = new GameObject("Foothold test");
            try
            {
                using var ground = RegionGround.CreateRelief(root.transform, map, 1);
                using var room = RegionRelief.Create(root.transform, map, ground);
                var cells = Read<Texture2D>(room, "_footing");
                var visible = Read<Texture2D>(room, "_clear");
                Assert.AreEqual(255, cells.GetRawTextureData<byte>()[190]);
                room.NoteActor(ArenaView.WorldPoint(10.5f * 32, 8.5f * 32));
                room.Tick(.05f);
                Assert.IsTrue(visible.GetRawTextureData().Any(v => v != 0));
                room.Tick(.05f);
                Assert.IsFalse(visible.GetRawTextureData().Any(v => v != 0));
                Assert.IsTrue(room.Refresh(map.WithDestroyedTerrain(new uint[] { 190 })));
                Assert.AreSame(cells, Read<Texture2D>(room, "_footing"));
                Assert.AreEqual(0, cells.GetRawTextureData<byte>()[190]);
                Assert.AreEqual(255, cells.GetRawTextureData<byte>()[191]);
                Assert.IsTrue(room.Refresh(map));
                Assert.AreEqual(255, cells.GetRawTextureData<byte>()[190]);
                Assert.IsFalse(ShaderUtil.ShaderHasError(Resources.Load<Shader>("Relief/Stone")));
                Assert.IsEmpty(root.GetComponentsInChildren<Collider>(true));
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
}
