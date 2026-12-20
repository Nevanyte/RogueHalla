using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net.Protocol;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedFittingsTests
    {
        static readonly Type Selector = typeof(RegionRelief).Assembly.GetType("Roguehalla.Client.FittingSelection", true);
        static MethodInfo Method(string name) => Selector.GetMethod(name, BindingFlags.Static | BindingFlags.NonPublic);

        [TestCase(43, 5, "holy.palm", "HolyAcacia")]
        [TestCase(7, 1, "fire.basalt.ledge", "FireCopperRock")]
        [TestCase(15, 2, "sent.lantern", "SentencedCandelabrum")]
        [TestCase(19, 2, "sent.lantern", "SentencedCandelabrum")]
        public void OnlyDeliveredPublicPropsAndMatchingRegionsAreEligible(int kind, int zone, string key, string label)
        {
            var select = Method("Replacement");
            var item = new RegionProps.Placement { Shipped = true, Kind = (byte)kind };
            string Choice(uint n, int region, string art) =>
                (string)select.Invoke(null, new object[] { art, item, region, n });
            for (uint i = 0; i < 16; i++)
                Assert.That(Choice(i, zone, key), Is.EqualTo(i % 4 == 0 ? "Gap/" + label : null));
            Assert.IsNull(Choice(0, 0, key));
            Assert.IsNull(Choice(0, zone, "plague.bush"));
            item.ConcealmentCell = true;
            Assert.IsNull(Choice(0, zone, key));
            item.ConcealmentCell = false;
            item.TransitionDetail = true;
            Assert.IsNull(Choice(0, zone, key));
            item.TransitionDetail = false;
            item.Flags = MapBlob.PropFlagLegacy;
            Assert.IsNull(Choice(0, zone, key));
            item.Flags = 0;
            item.Shipped = false;
            Assert.IsNull(Choice(0, zone, key));
        }

        [Test]
        public void ProjectedCornersRemainInsideTheReservationAtEveryMirroredAngle()
        {
            var project = Method("Projection");
            float g = ArenaView.GroundSquash;
            var pitch = Quaternion.AngleAxis(Mathf.Asin(g) * Mathf.Rad2Deg, Vector3.right);
            var low = new Vector3(-.76f, -.12f, -.37f);
            var high = new Vector3(.71f, 1.49f, .42f);
            foreach (float flip in new[] { -1f, 1f })
            for (int n = -21; n <= 21; n += 3)
            {
                var size = new Vector3(.97f * flip, .84f, .89f);
                var turn = Quaternion.Euler(0, n, 0);
                var area = (Rect)project.Invoke(null, new object[] { low, high, turn, size, 8.3f, 10.1f });
                var matrix = Matrix4x4.TRS(new Vector3(8.3f, -10.1f * g), pitch * turn, size);
                foreach (float x in new[] { low.x, high.x })
                foreach (float y in new[] { low.y, 0, high.y })
                foreach (float z in new[] { low.z, high.z })
                {
                    var p = matrix.MultiplyPoint3x4(new Vector3(x, y, z));
                    Assert.That(p.x, Is.InRange(area.xMin - .0001f, area.xMax + .0001f));
                    Assert.That(-p.y / g, Is.InRange(area.yMin - .0001f, area.yMax + .0001f));
                }
            }
        }

        [Test]
        public void GroundDetailRespectsAllNineTilesAndConcealmentAtTheCorner()
        {
            var clear = Method("Clear");
            var tile = new byte[30];
            var bush = new byte[30];
            var terrain = new byte[30];
            bool Fits(int left = 1, int bottom = 4) =>
                (bool)clear.Invoke(null, new object[] { tile, terrain, bush, 6, 5, left, 2, 3, bottom });
            Assert.IsTrue(Fits());
            Assert.IsFalse(Fits(-1));
            Assert.IsFalse(Fits(1, 5));
            Assert.IsFalse(Fits(4));
            foreach (var plane in new[] { tile, bush, terrain })
            for (int y = 2; y <= 4; y++)
            for (int x = 1; x <= 3; x++)
            {
                plane[y * 6 + x] = 1;
                Assert.IsFalse(Fits());
                plane[y * 6 + x] = 0;
            }
            terrain = new byte[29];
            Assert.IsFalse(Fits());
        }

        [Test]
        public void MissingMeshRetainsTheOriginalAndCannotTurnIntoAnExtraObject()
        {
            var type = typeof(RegionRelief);
            var flags = BindingFlags.Instance | BindingFlags.NonPublic;
            var entry = type.GetNestedType("Entry", BindingFlags.NonPublic);
            var parent = Activator.CreateInstance(entry, true);
            var room = Activator.CreateInstance(type, true);
            var item = new RegionProps.Placement { Shipped = true, Kind = 43, Ty = 4 };
            var choose = type.GetMethod("FittedDetail", flags);
            for (int x = 2; x < 28; x++)
            {
                item.Tx = x;
                var kept = choose.Invoke(room, new object[] { parent, "holy.palm", item, 5,
                    Quaternion.identity, Vector3.one, null });
                Assert.AreSame(parent, kept);
            }
        }

        [Test]
        public void DeliveryProducesRealMeshesWithoutChangingCellsOrConcealment()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null || !SystemInfo.supports2DArrayTextures ||
                !SystemInfo.SupportsTextureFormat(TextureFormat.R8)) return;
            const int width = 36;
            var props = Enumerable.Range(0, 100).Select(i => new MapProp(43, (ushort)((3 + i % 10 * 3) * 32 + 16),
                (ushort)((3 + i / 10 * 3) * 32 + 16), 1, MapBlob.PropFlagTall)).ToArray();
            var bush = new byte[width * width];
            bush[6 * width + 6] = 1;
            var map = new MapBlob(width, width, new byte[bush.Length], new byte[bush.Length],
                Enumerable.Repeat((byte)5, bush.Length).ToArray(), MapBlob.GroundTerrainMap)
                .WithPublic(null, null, bush, props, null);
            var root = new GameObject("Public palms");
            RegionGround ground = null;
            RegionRelief room = null;
            try
            {
                ground = RegionGround.CreateRelief(root.transform, map, 1);
                room = RegionRelief.Create(root.transform, map, ground);
                var trees = room.Root.GetComponentsInChildren<MeshFilter>()
                    .Where(f => f.sharedMesh.name == "Gap/HolyAcacia").ToArray();
                Assert.That(trees.Length, Is.InRange(1, 45));
                foreach (var f in trees)
                {
                    float x = f.transform.localPosition.x, y = -f.transform.localPosition.y / ArenaView.GroundSquash;
                    Assert.IsTrue(props.Any(p => Mathf.Abs(x * 32 - p.X) < .001f && Mathf.Abs(y * 32 - p.Y) < .001f));
                    Assert.IsFalse(Mathf.Abs(x - 6.5f) < .001f && Mathf.Abs(y - 6.5f) < .001f);
                }
                Assert.IsFalse(root.GetComponentsInChildren<Collider>(true).Any());
                Assert.IsFalse(root.GetComponentsInChildren<Collider2D>(true).Any());
                Assert.AreEqual(1, room.Bushes);
                Assert.AreEqual(0, room.Unresolved);
                Assert.IsTrue(map.Tiles.All(t => t == 0));
            }
            finally
            {
                room?.Dispose();
                ground?.Dispose();
                Object.DestroyImmediate(root);
            }
        }
    }
}
