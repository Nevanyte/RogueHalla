using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net.Protocol;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    /// <summary>Actual tactical terrain raster on small public maps.</summary>
    public sealed class SculptedGatesTests
    {
        const BindingFlags Flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        PropertyInfo mode;
        bool prior;
        UiTheme theme;

        [SetUp] public void Setup()
        {
            mode = typeof(Bootstrap).GetProperty("UseSculpture", Flags);
            prior = (bool)mode.GetValue(null);
            mode.SetValue(null, true);
            theme = UiTheme.Skin();
            TerrainRaster.DropSpare();
        }
        [TearDown] public void Teardown()
        {
            mode.SetValue(null, prior);
            TerrainRaster.DropSpare();
        }
        static MapBlob Base(byte[] terrain = null, byte[] tiles = null)
        {
            return new MapBlob(16, 16, tiles ?? new byte[256], terrain, null, MapBlob.GroundTerrainAll);
        }
        static MapBlob Entrance(MapBlob m, ushort x)
        {
            var anchor = new MapAnchor(4, MapBlob.AnchorKindCave, new MapTile(4, 4),
                new Roguehalla.Net.Protocol.MapRect(2, 2, 6, 6), 8, new[] { new MapTile(x, 6) });
            return m.WithPublic(null, null, null, null, null, null, new[] { anchor });
        }
        static MapBlob Gate(MapBlob m, ushort x)
        {
            var gate = new MapGate(2, new[] { new MapTile(x, 8) });
            return m.WithPublic(null, new MapColiseum(2, 2, 10, 10, new[] { gate }), null, null, null);
        }
        Color32[] Pixels(MapBlob m)
        {
            var e = TerrainRaster.Acquire(m, theme);
            try { return e.Texture.GetPixels32(); }
            finally { TerrainRaster.Release(e); }
        }
        // Texture rows are bottom-up. Only the indicated public tile may change.
        static void OnlyTile(Color32[] a, Color32[] b, int x, int y, bool expectChange)
        {
            int k = TerrainRaster.TexelsFor(16, 16), width = 16 * k;
            int changed = 0;
            for (int i = 0; i < a.Length; i++)
            {
                if (a[i].Equals(b[i])) continue;
                int tx = (i % width) / k, ty = (width - 1 - i / width) / k;
                Assert.AreEqual(x, tx); Assert.AreEqual(y, ty); changed++;
            }
            Assert.AreEqual(expectChange, changed > 0);
        }
        [Test] public void CoverAndNonzeroTerrainSuppressThreshold()
        {
            var tiles = new byte[256]; tiles[6 * 16 + 5] = MapBlob.Low;
            var m = Base(null, tiles);
            OnlyTile(Pixels(m), Pixels(Entrance(m, 5)), 5, 6, false);
            var terrain = new byte[256]; terrain[6 * 16 + 5] = 4;
            m = Base(terrain);
            OnlyTile(Pixels(m), Pixels(Entrance(m, 5)), 5, 6, false);
        }
        [Test] public void ChangedPublicEntranceAndGateInvalidateCachedPicture()
        {
            var m = Base();
            var a = Pixels(Entrance(m, 5)); var b = Pixels(Entrance(m, 6));
            CollectionAssert.AreNotEqual(a, b);
            a = Pixels(Gate(m, 5)); b = Pixels(Gate(m, 6));
            CollectionAssert.AreNotEqual(a, b);
        }
        [Test] public void ClassicDoesNotPaintThresholds()
        {
            mode.SetValue(null, false);
            var m = Base();
            CollectionAssert.AreEqual(Pixels(m), Pixels(Entrance(m, 5)));
            CollectionAssert.AreEqual(Pixels(m), Pixels(Gate(m, 7)));
        }
        [Test] public void RevealedFloorMatchesFullRebuild()
        {
            var tiles = new byte[256]; tiles[6 * 16 + 5] = MapBlob.Wall;
            var m = Entrance(Base(null, tiles), 5);
            var before = TerrainRaster.Acquire(m, theme);
            Color32[] result;
            try
            {
                var changed = m.WithDestroyedTerrain(new uint[] { 6 * 16 + 5 });
                var derived = TerrainRaster.Acquire(changed, theme);
                try { result = derived.Texture.GetPixels32(); }
                finally { TerrainRaster.Release(derived); }
            }
            finally { TerrainRaster.Release(before); }
            // Drop the parked picture so the comparison really is a full build.
            TerrainRaster.DropSpare();
            int fullBuilds = TerrainRaster.FullBuilds;
            CollectionAssert.AreEqual(Pixels(Entrance(Base(), 5)), result);
            Assert.Greater(TerrainRaster.FullBuilds, fullBuilds);
        }
    }
}
