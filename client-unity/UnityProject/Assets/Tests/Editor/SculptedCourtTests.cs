using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net.Protocol;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedCourtTests
    {
        const BindingFlags Internal = BindingFlags.NonPublic | BindingFlags.Static;
        static MapBlob Practice()
        {
            var tiles = new byte[1536];
            for (int x = 0; x < 48; x++)
                tiles[x] = tiles[31 * 48 + x] = MapBlob.Wall;
            for (int y = 1; y < 31; y++)
                tiles[y * 48] = tiles[y * 48 + 47] = MapBlob.Wall;
            for (int y = 4; y <= 24; y += 10)
            for (int x = 6; x <= 42; x += 12)
            for (int i = 0; i < 3; i++)
                tiles[(y + i) * 48 + x] = MapBlob.Wall;
            for (int y = 12; y <= 19; y++) tiles[y * 48 + 24] = MapBlob.Low;
            return new MapBlob(48, 32, tiles);
        }

        [Test]
        public void AlteringAnyCellRestoresTheStandardPaint()
        {
            var method = typeof(RegionRelief).GetMethod("AcceptsCourt", Internal);
            var select = (System.Func<MapBlob, bool, bool>)method.CreateDelegate(typeof(System.Func<MapBlob, bool, bool>));
            var room = Practice();
            Assert.IsTrue(select(room, true));
            var cells = (byte[])room.Tiles.Clone();
            for (int n = 0; n < cells.Length; n++)
            {
                for (byte k = MapBlob.Floor; k <= MapBlob.Low; k++)
                {
                    if (room.Tiles[n] == k) continue;
                    cells[n] = k;
                    Assert.IsFalse(select(new MapBlob(48, 32, cells), true));
                }
                cells[n] = room.Tiles[n];
            }
            Assert.IsFalse(select(new MapBlob(32, 48, cells), true));
            Assert.IsFalse(select(new MapBlob(48, 32, cells, null, null, MapBlob.GroundTerrainAll), true));
            Assert.IsFalse(select(room, false));
        }

        [TestCase("Landscape")]
        [TestCase("Stone")]
        public void PaintImportsCleanly(string key)
        {
            var paint = Resources.Load<Shader>("Relief/" + key);
            Assert.IsNotNull(paint);
            Assert.IsFalse(ShaderUtil.ShaderHasError(paint));
        }

        [Test]
        public void TheCourtCanCloseWithoutRebuildingTheScene()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null ||
                !SystemInfo.supports2DArrayTextures || !SystemInfo.SupportsTextureFormat(TextureFormat.R8)) return;
            var room = Practice();
            var original = (byte[])room.Tiles.Clone();
            var root = new GameObject("Practice floor");
            RegionRelief relief = null;
            RegionGround ground = null;
            try
            {
                ground = RegionGround.CreateRelief(root.transform, room, 1);
                relief = RegionRelief.Create(root.transform, room, ground);
                const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Instance;
                var method = typeof(RegionRelief).GetMethod("SetCourt", flags);
                var stone = (Material)typeof(RegionRelief).GetField("_stone", flags).GetValue(relief);
                int count = root.GetComponentsInChildren<Renderer>(true).Length;
                void Check(MapBlob map, bool training, bool expected)
                {
                    method.Invoke(relief, new object[] { ground, map, training });
                    Assert.AreEqual(expected ? 1 : 0, stone.GetFloat("_PracticeCourt"));
                    Assert.AreEqual(expected ? 1 : 0, ground.Material.GetFloat("_PracticeCourt"));
                    if (expected) Assert.AreSame(ground.Material.GetTexture("_Cell"), stone.GetTexture("_CourtCells"));
                    Assert.AreEqual(200, relief.WallCount);
                    Assert.Zero(root.GetComponentsInChildren<Collider>(true).Length);
                    Assert.AreEqual(count, root.GetComponentsInChildren<Renderer>(true).Length);
                    CollectionAssert.AreEqual(original, room.Tiles);
                }
                Check(room, false, false);
                Check(room, true, true);
                Check(room, true, true);
                var replacement = (byte[])room.Tiles.Clone();
                replacement[12 * 48 + 24] = MapBlob.Floor;
                Check(new MapBlob(48, 32, replacement), true, false);
                Check(room, true, true);
                Check(null, false, false);
                Check(room, false, false);
            }
            finally
            {
                relief?.Dispose();
                ground?.Dispose();
                Object.DestroyImmediate(root);
            }
        }
    }
}
