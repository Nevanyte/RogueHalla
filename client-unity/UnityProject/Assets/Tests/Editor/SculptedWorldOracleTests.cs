using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net.Protocol;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedWorldOracleTests
    {
        // Use the complete Forge plan, mirrored east/west. A single closed door is
        // enough to invalidate it. A bounding rectangle test cannot distinguish these rooms.
        static MapBlob Room(bool closed)
        {
            string[] rows = {
                "###..####", "#.......#", "#.......#", "#..###..#",
                "#..###...", "#........", "#########"
            };
            var tiles = new byte[16 * 16];
            for (int y = 0; y < rows.Length; ++y)
            for (int x = 0; x < rows[y].Length; ++x)
                if (rows[y][x] == '#') tiles[16 * (3 + y) + 2 + 8 - x] = MapBlob.Wall;
            if (closed) tiles[16 * 7 + 2] = MapBlob.Wall;
            return new MapBlob(16, 16, tiles, new byte[tiles.Length],
                Enumerable.Repeat((byte)RegionId.Fire, tiles.Length).ToArray());
        }

        [Test]
        public void AChangedDoorInTheSameBoundingBoxRejectsTheLandmark()
        {
            var type = typeof(RegionGround).Assembly.GetType("Roguehalla.Client.RegionRelief");
            Assert.NotNull(type, "The 3D scenery must fit to the supplied room");
            var match = type.GetMethod("Layout", BindingFlags.Static | BindingFlags.Public);
            Assert.NotNull(match);
            object[] Fits(MapBlob map) => ((System.Collections.IEnumerable)match.Invoke(null, new object[] { map }))
                .Cast<object>().ToArray();
            var open = Room(false);
            var before = (byte[])open.Tiles.Clone();
            var sites = Fits(open);
            Assert.AreEqual(1, sites.Length);
            var site = sites[0];
            Assert.AreEqual("Forge", site.GetType().GetProperty("Name").GetValue(site));
            Assert.AreEqual(4, site.GetType().GetProperty("Turn").GetValue(site));
            Assert.AreEqual(2, site.GetType().GetField("X").GetValue(site));
            Assert.AreEqual(3, site.GetType().GetField("Y").GetValue(site));
            CollectionAssert.AreEqual(before, open.Tiles);
            Assert.AreEqual(0, Fits(Room(true)).Length);
        }
    }
}
