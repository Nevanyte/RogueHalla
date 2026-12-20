// The practice finish belongs only to the matching public practice room.
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net.Protocol;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedCourtOracleTests
    {
        [Test]
        public void OnlyTheDeliveredPracticeRoomCanTakeTheWash()
        {
            byte[] tiles = new byte[48 * 32];
            for (int j = 0; j < tiles.Length; ++j)
            {
                int x = j % 48, y = j / 48;
                bool post = x % 12 == 6 && y % 10 >= 4 && y % 10 <= 6;
                if (x == 0 || x == 47 || y == 0 || y == 31 || post) tiles[j] = MapBlob.Wall;
                else if (x == 24 && y >= 12 && y <= 19) tiles[j] = MapBlob.Low;
            }
            var type = typeof(RegionRelief).GetMethod("AcceptsCourt", BindingFlags.NonPublic | BindingFlags.Static);
            Assert.That(type, Is.Not.Null, "Missing practice-only finish selection");
            bool Accept(MapBlob map, bool training) => (bool)type.Invoke(null, new object[] { map, training });
            var practice = new MapBlob(48, 32, tiles);
            Assert.That(Accept(practice, true), Is.True);
            Assert.That(Accept(practice, false), Is.False);
            Assert.That(Accept(null, true), Is.False);
            var missingPost = (byte[])tiles.Clone();
            missingPost[48 * 5 + 6] = MapBlob.Floor;
            Assert.That(Accept(new MapBlob(48, 32, missingPost), true), Is.False);
            var regional = new MapBlob(48, 32, tiles, new byte[tiles.Length], new byte[tiles.Length]);
            Assert.That(Accept(regional, true), Is.False);
            CollectionAssert.AreEqual(tiles, practice.Tiles);
        }

        [TestCase("Relief/Landscape")]
        [TestCase("Relief/Stone")]
        public void RegionalMaterialsKeepTheirDefaultFinish(string key)
        {
            var shader = Resources.Load<Shader>(key);
            Assert.That(shader, Is.Not.Null);
            var material = new Material(shader);
            try
            {
                Assert.That(material.HasProperty("_PracticeCourt"), Is.True, key);
                Assert.That(material.GetFloat("_PracticeCourt"), Is.Zero);
            }
            finally { Object.DestroyImmediate(material); }
        }
    }
}
