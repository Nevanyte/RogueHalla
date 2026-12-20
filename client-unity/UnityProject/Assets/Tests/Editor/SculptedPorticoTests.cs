using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net.Protocol;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedPorticoTests
    {
        const int Margin = 8, Size = 53;

        static T Read<T>(object item, string field)
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            return (T)item.GetType().GetField(field, flags).GetValue(item);
        }

        // Stamp the actual rotated plan into a small, otherwise open, public room.
        static MapBlob Hall(int turn)
        {
            var field = typeof(RegionRelief).GetField("Signatures", BindingFlags.Static | BindingFlags.NonPublic);
            var plan = ((IList)field.GetValue(null))[MapBlob.AnchorKindHall - 1];
            var shape = Read<IList>(plan, "Variants").Cast<object>().Single(v => Read<int>(v, "Turn") == turn);
            var pattern = Read<string>(shape, "Pattern");
            Assert.AreEqual(37, Read<int>(shape, "Width"));
            Assert.AreEqual(37, Read<int>(shape, "Height"));
            var tiles = new byte[Size * Size];
            for (int i = 0; i < pattern.Length; i++)
            {
                int index = (Margin + i / 37) * Size + Margin + i % 37;
                tiles[index] = pattern[i] == '#' ? MapBlob.Wall : pattern[i] == '+' ? MapBlob.Low : MapBlob.Floor;
            }
            var map = new MapBlob(Size, Size, tiles, new byte[tiles.Length],
                Enumerable.Repeat((byte)5, tiles.Length).ToArray(), MapBlob.GroundTerrainAll);
            var box = new Roguehalla.Net.Protocol.MapRect(Margin, Margin, 37, 37);
            var hall = new MapAnchor(5, MapBlob.AnchorKindHall, new MapTile(26, 26), box, 4, null);
            return map.WithPublic(null, null, null, null, null, null, new[] { hall });
        }

        static MeshRenderer CheckStep(GameObject root, int hidden)
        {
            var models = root.GetComponentsInChildren<MeshRenderer>(true);
            var plinth = models.Single(r => r.name == "Sanctum/Bases");
            Assert.IsTrue(plinth.enabled);
            var block = new MaterialPropertyBlock();
            foreach (var draw in models)
            {
                draw.GetPropertyBlock(block);
                Assert.AreEqual(draw == plinth ? 1f : 0f, block.GetFloat("_TempleBase"), draw.name);
            }
            Assert.AreEqual(0f, plinth.sharedMaterial.GetFloat("_TempleBase"));
            var pillars = models.Where(r => r.name.StartsWith("Sanctum/Pier_")).ToArray();
            Assert.AreEqual(32, pillars.Length);
            Assert.AreEqual(hidden, pillars.Count(p => !p.enabled));
            return plinth;
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void OnePierAndItsUpperStepsClearTogetherWithoutChangingGroundOrCollision(int turn)
        {
            var map = Hall(turn);
            var site = RegionRelief.Layout(map).Single(s => s.Name == "Sanctum");
            Assert.AreEqual(turn, site.Turn);
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null || !SystemInfo.supports2DArrayTextures ||
                !SystemInfo.SupportsTextureFormat(TextureFormat.R8)) return;
            var tiles = (byte[])map.Tiles.Clone();
            var root = new GameObject("Portico");
            try
            {
                var layout = TempleLayout.For(map);
                using var ground = RegionGround.CreateRelief(root.transform, map, 1, layout, PlagueGround.Build(map));
                using var room = RegionRelief.Create(root.transform, map, ground, layout);
                var model = CheckStep(root, 0);
                var feet = (Texture2D)model.sharedMaterial.GetTexture("_Footing");
                var people = (Texture2D)model.sharedMaterial.GetTexture("_People");
                var before = (byte[])feet.GetRawTextureData().Clone();
                int index = Size * Margin + Margin + 1;
                Assert.AreEqual(255, before[index]);
                Assert.AreEqual(0, before[index - Size]);
                var point = ArenaView.WorldPoint((index % Size + .5f) * 32, (index / Size - .5f) * 32);
                for (int i = 0; i < 12; i++)
                {
                    room.NoteActor(point);
                    room.Tick(1f / 30f);
                }
                Assert.IsTrue(people.GetRawTextureData().Any(v => v != 0));
                Assert.AreSame(model, CheckStep(root, 1));
                for (int i = 0; i < 14; i++) room.Tick(1f / 30f);
                Assert.IsFalse(people.GetRawTextureData().Any(v => v != 0));
                CollectionAssert.AreEqual(before, feet.GetRawTextureData());
                Assert.AreSame(model, CheckStep(root, 0));
                CollectionAssert.AreEqual(tiles, map.Tiles);
                Assert.IsEmpty(root.GetComponentsInChildren<Collider>(true));
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
}
