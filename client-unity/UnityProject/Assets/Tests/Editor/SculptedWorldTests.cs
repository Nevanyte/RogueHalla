using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using Object = UnityEngine.Object;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedWorldTests
    {
        static readonly string[] Forge = {
            "###..####", "#.......#", "#.......#", "#..###..#",
            "#..###...", "#........", "#########"
        };

        static MapBlob Plan(int turn = 0, bool bushes = false, int zone = 1)
        {
            var tiles = new byte[20 * 20];
            var regions = Enumerable.Repeat((byte)zone, tiles.Length).ToArray();
            var plane = new byte[tiles.Length];
            // Rotate by transposing rows explicitly. Test orientation independently
            // of the client transform, with the origin touching the north map edge.
            string[] mask = Forge;
            if ((turn & 4) != 0) mask = mask.Select(s => new string(s.Reverse().ToArray())).ToArray();
            for (int k = 0; k < (turn & 3); k++)
                mask = Enumerable.Range(0, mask[0].Length)
                    .Select(x => new string(mask.Reverse().Select(s => s[x]).ToArray())).ToArray();
            for (int y = 0; y < mask.Length; y++)
            for (int x = 0; x < mask[y].Length; x++)
                if (mask[y][x] == '#') tiles[y * 20 + 4 + x] = MapBlob.Wall;
            var map = new MapBlob(20, 20, tiles, plane, regions, MapBlob.GroundTerrainMap);
            if (!bushes) return map;
            var shrub = new byte[400];
            shrub[0] = shrub[3 * 20 + 3] = shrub[399] = 1;
            return map.WithPublic(null, null, shrub, null, null);
        }

        static bool Graphics => SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null &&
            SystemInfo.supports2DArrayTextures && SystemInfo.SupportsTextureFormat(TextureFormat.R8);

        static void Visit(MapBlob map, Action<RegionGround, RegionRelief> inspect)
        {
            var root = new GameObject("Fitted structure test");
            RegionGround ground = null;
            RegionRelief scene = null;
            try
            {
                ground = RegionGround.CreateRelief(root.transform, map, 1);
                scene = RegionRelief.Create(root.transform, map, ground);
                inspect(ground, scene);
            }
            finally
            {
                scene?.Dispose();
                ground?.Dispose();
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void EightTurnsAtMapBoundaryPreserveEveryDoorAndBlocker()
        {
            for (int turn = 0; turn < 8; turn++)
            {
                var map = Plan(turn);
                var before = (byte[])map.Tiles.Clone();
                var site = RegionRelief.Layout(map).Single();
                Assert.AreEqual(turn, site.Turn);
                Assert.AreEqual("Forge", site.Name);
                Assert.AreEqual(4, site.X);
                Assert.Zero(site.Y);
                Assert.AreEqual(turn % 2 == 0 ? 9 : 7, site.Width);
                Assert.AreEqual(turn % 2 == 0 ? 7 : 9, site.Height);
                CollectionAssert.AreEqual(before, map.Tiles);
                var low = Plan(turn);
                low.Tiles[Array.IndexOf(low.Tiles, MapBlob.Wall)] = MapBlob.Low;
                Assert.IsEmpty(RegionRelief.Layout(low), "A shot-permeable wall changes the plan");
            }
            Assert.IsEmpty(RegionRelief.Layout(Plan(zone: 4)));
            Assert.IsEmpty(RegionRelief.Layout(new MapBlob(4, 2, new byte[8])));
        }

        [Test]
        public void PackedMaterialAndMeshHeadersBelongToThisRenderer()
        {
            foreach (string shader in new[] { "Stone", "Landscape" })
            {
                var art = Resources.Load<Shader>("Relief/" + shader);
                Assert.NotNull(art);
                Assert.IsFalse(ShaderUtil.ShaderHasError(art), shader);
            }
            var book = Resources.Load<TextAsset>("Relief/Relief");
            Assert.NotNull(book);
            var raw = book.bytes;
            Assert.AreEqual(0x31474852, BitConverter.ToInt32(raw, 0));
            var count = BitConverter.ToInt32(raw, 4);
            var names = new System.Collections.Generic.HashSet<string>();
            int p = 8;
            for (int i = 0; i < count; i++)
            {
                int length = raw[p];
                var key = System.Text.Encoding.ASCII.GetString(raw, p + 2, length);
                Assert.IsTrue(names.Add(key), key);
                p += 2 + length;
                int vertices = BitConverter.ToInt32(raw, p + 24);
                int indices = BitConverter.ToInt32(raw, p + 28);
                Assert.That(vertices, Is.InRange(3, 65535));
                Assert.Zero(indices % 3);
                p += 32 + 14 * vertices + 2 * indices;
            }
            Assert.AreEqual(raw.Length, p);
            foreach (var gate in "NESW") Assert.IsTrue(names.Contains("Grand/Gate_" + gate + "_Shut"));
            Assert.AreEqual(32, names.Count(n => n.StartsWith("Sanctum/Pier_", StringComparison.Ordinal)));
            Assert.IsTrue(names.Contains("Rime/Entrance0"));
            Assert.IsTrue(names.Contains("Gallows/Vestry"));
            Assert.IsTrue(names.Contains("Warren/Interior0"));
            Assert.IsTrue(names.Contains("Scorch/Caldera"));
            foreach (string style in Enum.GetNames(typeof(WallStyle)))
            for (int k = 0; k < 16; k++)
            for (int variant = 0; variant < 6; variant++)
                Assert.IsTrue(names.Contains("Stone/" + style + "/Cap_" + k.ToString("X") + "_" + variant));
            Resources.UnloadAsset(book);
        }

        [Test]
        public void ShownActorsClearRoofsWithoutAffectingBushesOrGeometry()
        {
            var map = Plan(6, true);
            Assert.AreEqual(3, map.Bushes.Count(v => v != 0));
            Assert.AreEqual(1, RegionRelief.Layout(map).Count);
            if (!Graphics) return;
            Visit(map, (ground, scene) =>
            {
                Assert.AreEqual(3, scene.Bushes);
                Assert.Zero(scene.Unresolved);
                Assert.AreEqual(map.Tiles.Count(c => c == MapBlob.Wall), scene.AuthoredWalls);
                Assert.IsEmpty(scene.Root.GetComponentsInChildren<Collider>(true));
                Assert.IsEmpty(scene.Root.GetComponentsInChildren<Collider2D>(true));
                var roof = scene.Root.GetComponentsInChildren<MeshRenderer>().Single(r => r.name.StartsWith("Forge/Cover"));
                Assert.IsTrue(roof.enabled);
                scene.NoteActor(ArenaView.WorldPoint(269, 102));
                scene.Tick(1);
                Assert.IsFalse(roof.enabled);
                scene.Tick(1);
                Assert.IsTrue(roof.enabled);
                Assert.IsTrue(ground.Material.GetTexture("_Contact"));
            });
        }

        [Test]
        public void TheEaveClearsBeforeTheActorReachesTheDoorButTheEmptyCornerStaysVisible()
        {
            if (!Graphics) return;
            Visit(Plan(), (ground, scene) =>
            {
                var roof = scene.Root.GetComponentsInChildren<MeshRenderer>().Single(r => r.name.StartsWith("Forge/Cover"));
                scene.NoteActor(ArenaView.WorldPoint(32 * 8, -48));
                scene.Tick(1);
                Assert.IsFalse(roof.enabled, "approaching the eave from outside the floor plan");
                scene.NoteActor(ArenaView.WorldPoint(32 * 3, -48));
                scene.Tick(1);
                Assert.IsTrue(roof.enabled, "beside the eave");
            });
        }

        [Test]
        public void DestructionOpensOnlyTheAffectedCellAndResetsFromTheOriginal()
        {
            var map = Plan();
            var cut = map.WithDestroyedTerrain(new uint[] { 4 });
            Assert.AreEqual(MapBlob.Wall, map.Tiles[4]);
            Assert.AreEqual(MapBlob.Floor, cut.Tiles[4]);
            Assert.IsEmpty(RegionRelief.Layout(cut));
            if (!Graphics) return;
            Visit(map, (ground, scene) =>
            {
                var same = scene.Root;
                Assert.IsTrue(scene.Refresh(cut));
                Assert.AreSame(same, scene.Root);
                Assert.AreEqual(1, scene.Structures);
                Assert.AreEqual(1, scene.OpenCells);
                var layer = (Texture2D)ground.Material.GetTexture("_Openings");
                var pixels = layer.GetRawTextureData();
                Assert.AreEqual(255, pixels[4]);
                Assert.AreEqual(1, pixels.Count(x => x != 0));
                int size = scene.RendererCount;
                Assert.IsTrue(scene.Refresh(cut));
                Assert.AreEqual(size, scene.RendererCount);
                Assert.IsTrue(scene.Refresh(map));
                Assert.IsTrue(layer.GetRawTextureData().All(x => x == 0));
                Assert.IsFalse(scene.Refresh(Plan(2)));
            });
        }

        [Test]
        public void ActorVisibilityControlsCutawaysOnTheActualArena()
        {
            Assert.Zero(Roguehalla.Net.Ui.Indicators.HiddenAlpha(256, false));
            if (!Graphics) return;
            var root = new GameObject("Painted arena");
            var arena = root.AddComponent<ArenaView>();
            var flags = BindingFlags.Instance | BindingFlags.NonPublic;
            try
            {
                typeof(ArenaView).GetMethod("Awake", flags).Invoke(arena, null);
                arena.EnableSculpture();
                var map = Plan();
                arena.Build(map);
                var scene = (RegionRelief)typeof(ArenaView).GetField("_relief", flags).GetValue(arena);
                Assert.NotNull(scene);
                var roof = scene.Root.GetComponentsInChildren<MeshRenderer>().Single(r => r.name.StartsWith("Forge/Cover"));
                void Note(ActorStatus state, ushort effects, bool local)
                {
                    typeof(ArenaView).GetMethod("NoteReliefActor", flags).Invoke(arena,
                        new object[] { 267f, 114f, state, effects, local });
                    scene.Tick(1);
                }
                Note(ActorStatus.Alive, 256, false);
                Assert.IsTrue(roof.enabled);
                Note(ActorStatus.Mia, 0, false);
                Assert.IsTrue(roof.enabled);
                Note(ActorStatus.Alive, 256, true);
                Assert.IsFalse(roof.enabled);
                arena.Build(map.WithDestroyedTerrain(new uint[] { 4 }));
                Assert.AreEqual(1, scene.OpenCells);
                arena.Build(map);
                Assert.Zero(scene.OpenCells);
            }
            finally
            {
                arena.ReleasePresentation();
                Object.DestroyImmediate(root);
            }
        }
    }
}
