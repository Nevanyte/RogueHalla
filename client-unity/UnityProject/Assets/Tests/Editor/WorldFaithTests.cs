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
    /// <summary>The church and temple pieces of LORE.md section 6, as the client builds them.</summary>
    public sealed class WorldFaithTests
    {
        const int Margin = 8, Plan = 29, Size = 45;
        const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

        static T Read<T>(object item, string field) => (T)item.GetType().GetField(field, Hidden).GetValue(item);

        static MapBlob Church(int turn)
        {
            var field = typeof(RegionRelief).GetField("Signatures", BindingFlags.Static | BindingFlags.NonPublic);
            var plan = ((IList)field.GetValue(null))[MapBlob.AnchorKindChurch - 1];
            var shape = Read<IList>(plan, "Variants").Cast<object>().Single(v => Read<int>(v, "Turn") == turn);
            var pattern = Read<string>(shape, "Pattern");
            var tiles = new byte[Size * Size];
            for (int i = 0; i < pattern.Length; i++)
                tiles[(Margin + i / Plan) * Size + Margin + i % Plan] =
                    pattern[i] == '#' ? MapBlob.Wall : pattern[i] == '+' ? MapBlob.Low : MapBlob.Floor;
            var map = new MapBlob(Size, Size, tiles, new byte[tiles.Length],
                Enumerable.Repeat((byte)2, tiles.Length).ToArray(), MapBlob.GroundTerrainAll);
            var church = new MapAnchor(2, MapBlob.AnchorKindChurch, new MapTile(22, 22),
                new Roguehalla.Net.Protocol.MapRect(Margin, Margin, Plan, Plan), 4, null);
            return map.WithPublic(null, null, null, null, null, null, new[] { church });
        }

        [TestCase(0, "Gallows/SideFront")]
        [TestCase(1, "Gallows/SideEast")]
        [TestCase(2, "Gallows/SideRear")]
        [TestCase(3, "Gallows/SideWest")]
        public void TheWallBeforeTheCameraLiftsWithTheRoofAndTheOthersStand(int turn, string near)
        {
            var map = Church(turn);
            Assert.AreEqual(turn, RegionRelief.Layout(map).Single(s => s.Name == "Gallows").Turn);
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null || !SystemInfo.supports2DArrayTextures ||
                !SystemInfo.SupportsTextureFormat(TextureFormat.R8)) Assert.Ignore("Needs a graphics device");
            var root = new GameObject("Church");
            try
            {
                var layout = TempleLayout.For(map);
                using var ground = RegionGround.CreateRelief(root.transform, map, 1, layout, PlagueGround.Build(map));
                using var room = RegionRelief.Create(root.transform, map, ground, layout);
                var parts = root.GetComponentsInChildren<MeshRenderer>(true)
                    .Where(r => r.name.StartsWith("Gallows/")).ToDictionary(r => r.name);
                foreach (var name in new[] { "Nave", "Dial", "LongShadow", "DoorSigns", "Accounts", "InteriorTree", "LastRecord", "Vestry" })
                    Assert.IsTrue(parts["Gallows/" + name].enabled, name);
                Assert.IsTrue(parts.Values.All(p => p.enabled));

                // The room's middle lies 4.5 tiles behind the plan's.
                var way = Quaternion.Euler(0, -90 * turn, 0) * new Vector3(0, 0, -4.5f);
                var inside = ArenaView.WorldPoint((22.5f + way.x) * 32, (22.5f + way.z) * 32);
                for (int i = 0; i < 12; i++) { room.NoteActor(inside); room.Tick(1f / 30f); }
                foreach (var side in new[] { "Front", "Rear", "East", "West" })
                    Assert.AreEqual("Gallows/Side" + side != near, parts["Gallows/Side" + side].enabled, side);
                Assert.AreEqual(near != "Gallows/SideRear", parts["Gallows/LastRecord"].enabled);
                Assert.IsFalse(parts["Gallows/CoverRoof"].enabled);
                Assert.IsTrue(parts["Gallows/Vestry"].enabled);
                Assert.IsEmpty(root.GetComponentsInChildren<Collider>(true));

                var sites = ((IEnumerable)typeof(RegionRelief).GetProperty("GlowSites", Hidden).GetValue(room)).Cast<object>();
                Assert.AreEqual(2, sites.Count(s => Read<float>(Read<object>(s, "Own"), "Radius") > 0), "ember and dial");
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void OnlyTheChurchHasTheSteadyLight()
        {
            var room = new RegionRelief();
            typeof(RegionRelief).GetMethod("ReadLibrary", Hidden).Invoke(room, null);
            var template = typeof(RegionRelief).GetMethod("Template", Hidden);
            var lit = new System.Collections.Generic.List<string>();
            foreach (DictionaryEntry pair in (IDictionary)typeof(RegionRelief).GetField("_book", Hidden).GetValue(room))
            {
                string id = (string)pair.Key;
                if (!id.StartsWith("Gallows/") && !id.StartsWith("Sanctum/")) continue;
                // On the temple steps the tags are places in a drawing, not light.
                if (id == "Sanctum/Bases") continue;
                var mesh = (Mesh)template.Invoke(room, new[] { pair.Value });
                if (mesh.uv.Any(t => t.y > .5f && t.y < .775f)) lit.Add(id);
                Object.DestroyImmediate(mesh);
            }
            CollectionAssert.AreEquivalent(new[] { "Accounts", "Dial", "DoorSigns", "InteriorTree", "LastRecord", "LongShadow",
                "SideFront", "SideRear", "SideEast", "SideWest" }.Select(n => "Gallows/" + n), lit);
        }
    }
}
