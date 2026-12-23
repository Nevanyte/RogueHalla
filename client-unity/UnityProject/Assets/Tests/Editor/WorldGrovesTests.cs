using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Roguehalla.Net.Protocol;
using Roguehalla.Net.Ui;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Roguehalla.Client.Tests
{
    /// <summary>P-WORLD-GROVES-1: trees, rocks and plants the server laid in groups are drawn as groups.</summary>
    public sealed class WorldGrovesTests
    {
        const int Size = 64;
        static readonly Vector2Int[] Clump = { new(0, 0), new(1, 0), new(-1, 1), new(1, 2), new(-2, -1), new(2, -2), new(-3, 1) };

        static byte Kind(string name)
        {
            for (byte k = 1; k <= MapBlob.MaxPropKind; k++) if (DecorationKinds.TryGet(k, out var kind) && kind.Name == name) return k;
            Assert.Fail(name); return 0;
        }

        static RegionProps.Placement At(int x, int y) => new RegionProps.Placement { Art = "frost.pine", X = x + .5f, Y = y + .5f, Tx = x, Ty = y, Scale = 1, Shipped = true };

        // Sorted by row and column, as the wire sends them: the group's own order is gone.
        static List<RegionProps.Placement> Sorted(IEnumerable<Vector2Int> tiles) => tiles.OrderBy(t => t.y).ThenBy(t => t.x).Select(t => At(t.x, t.y)).ToList();

        [Test]
        public void AGroupIsReadFromClosenessAndRankedFromItsMiddle()
        {
            var tiles = Clump.Select(c => c + new Vector2Int(20, 20)).ToList();
            tiles.Add(new Vector2Int(40, 20));
            for (int y = 0; y < 5; y++) for (int x = 0; x < 6; x++) tiles.Add(new Vector2Int(30 + 2 * x, 40 + 2 * y));
            var props = Sorted(tiles); var read = SceneryGroups.Read(props, i => true);
            Assert.That(read.Length, Is.EqualTo(props.Count));
            var grove = Enumerable.Range(0, props.Count).Where(i => props[i].Tx < 26 && props[i].Ty < 26).ToArray();
            Assert.That(grove.Length, Is.EqualTo(7));
            Assert.That(grove.Select(i => read[i].Count), Is.All.EqualTo(7)); Assert.That(grove.All(i => read[i].Grouped));
            Assert.That(grove.Select(i => read[i].Rank).Min(), Is.EqualTo(0).Within(.001f));
            Assert.That(grove.Select(i => read[i].Rank).Max(), Is.EqualTo(1).Within(.001f));
            var middle = new Vector2((float)grove.Average(i => props[i].X), (float)grove.Average(i => props[i].Y));
            var near = grove.OrderBy(i => (new Vector2(props[i].X, props[i].Y) - middle).sqrMagnitude).ToArray();
            for (int i = 1; i < near.Length; i++) Assert.That(read[near[i]].Rank, Is.GreaterThanOrEqualTo(read[near[i - 1]].Rank - .001f));
            int alone = props.FindIndex(p => p.Tx == 40 && p.Ty == 20);
            Assert.That(read[alone].Count, Is.EqualTo(1)); Assert.That(read[alone].Grouped, Is.False);
            int carpet = props.FindIndex(p => p.Ty == 40);
            Assert.That(read[carpet].Count, Is.EqualTo(30)); Assert.That(read[carpet].Grouped, Is.False, "an even carpet is no group");
        }

        [Test]
        public void ARefusedPropLinksNothing()
        {
            var props = Sorted(new[] { new Vector2Int(10, 10), new Vector2Int(12, 10), new Vector2Int(14, 10), new Vector2Int(16, 10), new Vector2Int(18, 10) });
            var read = SceneryGroups.Read(props, i => i != 2);
            Assert.That(read.Select(m => m.Count), Is.EqualTo(new[] { 2, 2, 1, 2, 2 }));
        }

        [Test]
        public void TheMiddleStandsTallAndTheRimLow()
        {
            for (int k = 0; k < 40; k++)
            {
                Assert.That(SceneryGroups.Size(new SceneryGroups.Member { Count = 7, Rank = 0 }, k, 3), Is.InRange(1.02f, 1.16f));
                Assert.That(SceneryGroups.Size(new SceneryGroups.Member { Count = 7, Rank = 1 }, k, 3), Is.InRange(.70f, .86f));
                Assert.That(SceneryGroups.Size(new SceneryGroups.Member { Count = 1 }, k, 3), Is.InRange(.8f, .98f), "as before");
            }
        }

        [TestCase("plague.bush")]
        [TestCase("holy.shrub")]
        [TestCase("holy.hedge")]
        public void GreeneryThatHidesNobodyStaysSmallerThanABushThatDoes(string kind)
        {
            for (int count = 1; count <= 9; count += 4)
            for (int tile = 0; tile < 200; tile++)
                Assert.Less(SceneryGroups.Size(kind, new SceneryGroups.Member { Count = count, Rank = tile % 3 * .5f }, tile, 7 * tile), .9f, "a hiding bush is drawn at 1");
            Assert.Greater(SceneryGroups.Size("frost.pine", new SceneryGroups.Member { Count = 9, Rank = 0 }, 3, 4), 1f, "trees keep their tall middle");
        }

        [TestCase(.58f)]
        [TestCase(.81f)]
        public void ThinningLeavesPatchesNotSpeckle(float share)
        {
            const int n = 96; int kept = 0, same = 0;
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                bool here = SceneryGroups.Patch(x + .5f, y + .5f, share); if (here) kept++;
                if (here == SceneryGroups.Patch(x + 1.5f, y + .5f, share)) same++;
            }
            Assert.That(kept / (float)(n * n), Is.InRange(share - .09f, share + .09f), "share of the ground kept");
            Assert.That(same / (float)(n * n), Is.GreaterThan(.84f), "neighbours agree"); // even speckle: .51 and .69
        }

        [TestCase("frost.drift")]
        [TestCase("frost.snowbank")]
        [TestCase("frost.flurry")]
        [TestCase("fire.ash")]
        [TestCase("fire.ashheap")]
        public void DriftsLieAlongTheWind(string kind)
        {
            foreach (int step in new[] { 0, 3, 7, 10 })
            {
                var way = new Vector2(Mathf.Cos(step * Mathf.PI / 8), Mathf.Sin(step * Mathf.PI / 8));
                for (int k = 0; k < 12; k++)
                {
                    // The model's long side is its x axis; z runs south.
                    var side = Quaternion.Euler(0, SceneryGroups.Turn(kind, k, 5, way), 0) * Vector3.right;
                    Assert.That(Mathf.Abs(side.x * way.x + side.z * way.y), Is.GreaterThan(Mathf.Cos(16 * Mathf.Deg2Rad)), step + " " + k);
                }
            }
        }

        [Test]
        public void GravesStandStraightAndStonesLieAnyhow()
        {
            float Widest(string kind) => Enumerable.Range(0, 200).Max(k => Mathf.Abs(SceneryGroups.Turn(kind, k, 5, Vector2.right)));
            foreach (string kind in new[] { "sent.tomb", "sent.cross", "sent.slab", "sent.grave" }) Assert.That(Widest(kind), Is.InRange(.5f, 6), kind);
            foreach (string kind in new[] { "frost.pine", "plague.tree", "holy.palm" }) Assert.That(Widest(kind), Is.InRange(15, 22), kind);
            foreach (string kind in new[] { "fire.rocks", "fire.boulder", "frost.rock" }) Assert.That(Widest(kind), Is.InRange(40, 65), kind);
        }

        static RegionRelief Build(GameObject root, IEnumerable<Vector2Int> tiles, out RegionGround ground)
        {
            byte pine = Kind("frost.pine");
            var props = tiles.OrderBy(t => t.y).ThenBy(t => t.x).Select(t => new MapProp(pine, (ushort)(t.x * 32 + 16), (ushort)(t.y * 32 + 16), 0, MapBlob.PropFlagTall)).ToArray();
            var map = new MapBlob(Size, Size, new byte[Size * Size], new byte[Size * Size], Enumerable.Repeat((byte)RegionId.Frost, Size * Size).ToArray(),
                MapBlob.GroundTerrainMap).WithPublic(new MapCamp[0], null, null, props, null);
            ground = RegionGround.CreateRelief(root.transform, map, 1);
            return RegionRelief.Create(root.transform, map, ground);
        }

        static int Drawn(IEnumerable<Vector2Int> tiles)
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("needs a graphics device");
            var root = new GameObject("Groves"); RegionGround ground = null; RegionRelief scene = null;
            try { scene = Build(root, tiles, out ground); return scene.DressCount; }
            finally { scene?.Dispose(); ground?.Dispose(); Object.DestroyImmediate(root); }
        }

        [Test]
        public void EveryMemberOfAGroupIsDrawn()
        {
            var tiles = new List<Vector2Int>();
            for (int y = 0; y < 4; y++) for (int x = 0; x < 4; x++) tiles.AddRange(Clump.Select(c => c + new Vector2Int(10 + 13 * x, 10 + 13 * y)));
            Assert.That(Drawn(tiles), Is.EqualTo(tiles.Count), "sixteen groves of seven");
        }

        [Test]
        public void PropsStandingAloneAreStillThinned()
        {
            var tiles = new List<Vector2Int>();
            for (int y = 0; y < 14; y++) for (int x = 0; x < 14; x++) tiles.Add(new Vector2Int(4 + 4 * x, 4 + 4 * y));
            Assert.That(Drawn(tiles) / (float)tiles.Count, Is.InRange(.70f, .92f));
        }
    }
}
