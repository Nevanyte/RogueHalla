using System;
using System.Linq;
using NUnit.Framework;
using Roguehalla.Net.Protocol;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedLandmarkTests
    {
        // From rh-sim's cave.txt, only the wall plane and the three mouth cells.
        static readonly string[] Cave = {
            "#############################",
            "###..#####........#####...###",
            "##.....##...........##.....##",
            "#...........................#",
            "#...........................#",
            "#...........................#",
            "#.........................###",
            "#........................####",
            "#........................####",
            "#.....###................####",
            "#.....####................###",
            "#.....###...................#",
            "#...........................#",
            "###.........................#",
            "####.................###....#",
            "####................####....#",
            "####.................###....#",
            "###.........................#",
            "#......###................###",
            "#......###................###",
            "###....###................###",
            "###................###......#",
            "###................###......#",
            "###................###......#",
            "#.....................#.....#",
            "#...........................#",
            "##.........................##",
            "###.......................###",
            "#############DDD#############"
        };

        // Small test room with a dry approach. Dense delivered rocks are deliberate.
        // Include a real bush, which must remain legible even on the approach.
        const int Width = 39;
        static MapBlob Cavern(int turn, bool declared = true)
        {
            var tiles = new byte[Width * Width];
            var bushes = new byte[tiles.Length];
            var floors = new byte[tiles.Length];
            var region = Enumerable.Repeat((byte)4, tiles.Length).ToArray();
            var entries = new System.Collections.Generic.List<MapTile>();
            var props = new System.Collections.Generic.List<MapProp>();
            for (int y = 0; y < Cave.Length; y++)
            for (int x = 0; x < Cave[y].Length; x++)
            {
                var p = Tile(x + 5, y + 5, turn);
                if (Cave[y][x] == '#') tiles[p.Y * Width + p.X] = MapBlob.Wall;
                if (Cave[y][x] == 'D' && declared) entries.Add(p);
            }
            for (int x = 18; x <= 20; x++)
            for (int y = 34; y <= 35; y++)
            {
                var p = Tile(x, y, turn);
                props.Add(new MapProp(36, (ushort)(32 * p.X + 16), (ushort)(32 * p.Y + 16), 0, 0));
            }
            var shrub = Tile(20, 34, turn);
            bushes[shrub.Y * Width + shrub.X] = 1;
            var anchor = new MapAnchor(4, MapBlob.AnchorKindCave, Tile(19, 12, turn),
                new MapRect(5, 5, 29, 29), 4, entries.ToArray());
            return new MapBlob(Width, Width, tiles, floors, region, MapBlob.GroundTerrainMap)
                .WithPublic(null, null, bushes, props.OrderBy(a => a.Y).ThenBy(a => a.X).ToArray(),
                    null, null, new[] { anchor });
        }

        static MapTile Tile(int x, int y, int turn)
        {
            if ((turn & 4) != 0) x = Width - 1 - x;
            for (int n = 0; n < (turn & 3); n++) (x, y) = (Width - 1 - y, x);
            return new MapTile((ushort)x, (ushort)y);
        }

        [Test]
        public void RecognitionNeedsTheCompleteCavePlanOnEveryBearing()
        {
            for (int turn = 0; turn < 8; turn++)
            {
                var map = Cavern(turn);
                var site = RegionRelief.Layout(map).Single();
                Assert.AreEqual("Rime", site.Name);
                Assert.AreEqual(turn, site.Turn);
                var door = map.Anchors.Single().Entrance;
                Assert.AreEqual(3, door.Length);
                foreach (var p in door)
                {
                    int index = p.Y * Width + p.X;
                    Assert.AreEqual(MapBlob.Floor, map.Tiles[index]);
                    map.Tiles[index] = MapBlob.Low;
                    Assert.IsEmpty(RegionRelief.Layout(map));
                    map.Tiles[index] = MapBlob.Floor;
                }
            }
        }

        [Test]
        public void ShrineBasesHaveIndependentNamesAndUnchangedFullHeightColumns()
        {
            var data = Resources.Load<TextAsset>("Relief/Relief").bytes;
            int records = BitConverter.ToInt32(data, 4);
            int piers = 0, walls = 0;
            for (int k = 0, p = 8; k < records; k++)
            {
                int len = data[p];
                var name = System.Text.Encoding.ASCII.GetString(data, p + 2, len);
                p += len + 2;
                if (name.StartsWith("Sanctum/Pier_", StringComparison.Ordinal)) piers++;
                if (name.StartsWith("Sanctum/Shrine_WallBase_", StringComparison.Ordinal))
                {
                    walls++;
                    Assert.LessOrEqual(BitConverter.ToSingle(data, p + 4), .01f);
                    Assert.That(BitConverter.ToSingle(data, p + 16), Is.InRange(.95f, 1.5f));
                }
                p += 32 + 14 * BitConverter.ToInt32(data, p + 24) + 2 * BitConverter.ToInt32(data, p + 28);
            }
            Assert.AreEqual(32, piers);
            Assert.AreEqual(11, walls);
        }

        [Test]
        public void FreestandingRootsHaveUprightWoodAtEverySwampStump()
        {
            // Three separated stumps on the marsh plane of bog.txt. A reed or a
            // leaf in another record cannot pass in place of the load-bearing roots.
            var data = Resources.Load<TextAsset>("Relief/Relief").bytes;
            int records = BitConverter.ToInt32(data, 4);
            var wood = new int[29, 29];
            for (int k = 0, p = 8; k < records; k++)
            {
                int len = data[p];
                var key = System.Text.Encoding.ASCII.GetString(data, p + 2, len);
                p += len + 2;
                int count = BitConverter.ToInt32(data, p + 24);
                if (key == "Warren/FittedToe")
                {
                    float Read(int start, int axis)
                    {
                        float a = BitConverter.ToSingle(data, p + axis * 4);
                        float b = BitConverter.ToSingle(data, p + 12 + axis * 4);
                        return a + BitConverter.ToUInt16(data, start + axis * 2) * (b - a) / 65535f;
                    }
                    for (int i = 0; i < count; i++)
                    {
                        int start = p + 32 + i * 14;
                        if (Read(start, 1) < .35f) continue;
                        int x = Mathf.FloorToInt(Read(start, 0) + 14.5f);
                        int y = Mathf.FloorToInt(Read(start, 2) + 14.5f);
                        wood[x, y]++;
                    }
                }
                p += 32 + count * 14 + 2 * BitConverter.ToInt32(data, p + 28);
            }
            foreach (var start in new[] { (6, 23), (19, 24), (22, 16) })
            for (int x = start.Item1; x < start.Item1 + 2; x++)
            for (int y = start.Item2; y < start.Item2 + 3; y++)
                Assert.GreaterOrEqual(wood[x, y], 3, $"Bare stump cell [{x}, {y}]");
        }

        static int Observe(MapBlob map)
        {
            var before = (byte[])map.Tiles.Clone();
            var root = new GameObject("Cave approach");
            try
            {
                using var ground = RegionGround.CreateRelief(root.transform, map, 1);
                using var scene = RegionRelief.Create(root.transform, map, ground);
                Assert.AreEqual(1, scene.Bushes);
                Assert.AreEqual(1, scene.Anchors);
                Assert.Zero(scene.Unresolved);
                var parts = scene.Root.GetComponentsInChildren<MeshRenderer>(true);
                Assert.IsFalse(parts.Any(r => r.name == "Rime/MouthShade"));
                Assert.IsTrue(parts.Any(r => r.name == "Rime/FrostIceShoulders"));
                Assert.IsEmpty(scene.Root.GetComponentsInChildren<Collider>(true));
                CollectionAssert.AreEqual(before, map.Tiles);
                return parts.Count(r => r.name == "Prop/frost.rock");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void ApproachClearsDecorativeRocksAndRetainsConcealment()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null || !SystemInfo.supports2DArrayTextures ||
                !SystemInfo.SupportsTextureFormat(TextureFormat.R8)) return;
            int outside = 0;
            for (int turn = 0; turn < 8; turn++)
            {
                outside += Observe(Cavern(turn, false));
                Assert.Zero(Observe(Cavern(turn)), "Mouth rocks on turn " + turn);
            }
            Assert.Positive(outside, "The control must actually place loose rock");
        }
    }
}
