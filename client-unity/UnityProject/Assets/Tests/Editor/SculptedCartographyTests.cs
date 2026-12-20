using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net.Protocol;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Roguehalla.Client.Tests
{
    /// <summary>Paint, cache and projection invariants of the production map renderer.</summary>
    public sealed class SculptedCartographyTests
    {
        const BindingFlags Lookup = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        readonly List<TerrainRaster.Entry> _held = new List<TerrainRaster.Entry>();
        readonly PropertyInfo _mode = typeof(Bootstrap).GetProperty("UseSculpture", Lookup);
        bool _prior;
        UiTheme _theme;

        [SetUp]
        public void SetUp()
        {
            _prior = (bool)_mode.GetValue(null);
            _mode.SetValue(null, true);
            _theme = UiTheme.Skin();
            TerrainRaster.DropSpare();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var entry in _held) TerrainRaster.Release(entry);
            _held.Clear();
            _mode.SetValue(null, _prior);
            TerrainRaster.DropSpare();
        }

        Texture2D Render(MapBlob map)
        {
            var result = TerrainRaster.Acquire(map, _theme);
            _held.Add(result);
            return result.Texture;
        }

        [Test]
        public void NewStampCellsShareTheBatchAndClassicKeepsItsOriginalShapes()
        {
            var rects = new HashSet<Rect>();
            foreach (MapGlyph g in Enum.GetValues(typeof(MapGlyph))) Assert.IsTrue(rects.Add(MapGlyphs.Uv(g)));
            Assert.AreEqual(12, rects.Count);
            var library = typeof(MapGlyphs).Assembly;
            var stamps = library.GetType("Roguehalla.Client.MapStamp");
            var method = library.GetType("Roguehalla.Client.HubMapInk").GetMethod("Uv", Lookup);
            var fallback = new[] { MapGlyph.Square, MapGlyph.Square, MapGlyph.Plus, MapGlyph.DiamondRing };
            int n = 0;
            foreach (var stamp in Enum.GetValues(stamps))
            {
                _mode.SetValue(null, true);
                var uv = (Rect)method.Invoke(null, new[] { stamp });
                Assert.IsTrue(rects.Add(uv));
                Assert.AreEqual(new Rect(n * .25f, .75f, .25f, .25f), uv);
                _mode.SetValue(null, false);
                Assert.AreEqual(MapGlyphs.Uv(fallback[n++]), method.Invoke(null, new[] { stamp }));
            }
            Assert.AreEqual(16, rects.Count);
            Assert.AreEqual("Map glyph atlas (generated)", MapGlyphs.Texture.name);
        }

        [Test]
        public void SharedBatchAndScreenWorldUseTheSameAxesAtBothScales()
        {
            var map = RasterFixtures.MapA();
            var parent = new GameObject("Screen", typeof(RectTransform), typeof(Canvas));
            try
            {
                parent.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
                var go = new GameObject("Map", typeof(RectTransform));
                go.transform.SetParent(parent.transform, false);
                var surface = go.AddComponent<TacticalMapSurface>();
                surface.LayoutOwnsRect = true;
                surface.Initialize();
                surface.SetMap(map);
                Assert.IsTrue(go.GetComponent<RawImage>().raycastTarget);
                Assert.IsFalse(surface.Marks.raycastTarget);
                Assert.AreSame(MapGlyphs.Texture, surface.Marks.mainTexture);
                foreach (var dim in new[] { 180, 640 })
                {
                    surface.Rect.sizeDelta = new Vector2(dim, dim);
                    surface.SetMarkScale(dim == 180 ? 1f : 1.55f);
                    Canvas.ForceUpdateCanvases();
                    for (int y = 1; y < 16; y += 3)
                        for (int x = 1; x < 16; x += 3)
                        {
                            var local = new Vector3(x / 16f - .5f, .5f - y / 16f) * dim;
                            Vector2 s = RectTransformUtility.WorldToScreenPoint(null, surface.Rect.TransformPoint(local));
                            Assert.IsTrue(surface.ScreenWorld(s, null, out var point));
                            Assert.Less(Vector2.Distance(point, new Vector2(x * 32, y * 32)), .01f);
                        }
                }
            }
            finally { Object.DestroyImmediate(parent); }
        }

        [Test]
        public void DestroyingLowCoverRepaintsOnlyNineTilesAndMatchesAFreshMap()
        {
            var basis = RasterFixtures.MapA();
            var terrain = new byte[256];
            terrain[11 * 16 + 11] = 2;
            var map = new MapBlob(16, 16, basis.Tiles, terrain, basis.Regions, MapBlob.GroundTerrainAll);
            var old = Render(map);
            var after = map.WithDestroyedTerrain(new[] { RasterFixtures.Cell(11, 11) });
            var builds = TerrainRaster.DerivedBuilds;
            var next = Render(after);
            Assert.AreEqual(builds + 1, TerrainRaster.DerivedBuilds);
            Assert.AreEqual(9 * 8 * 8, TerrainRaster.LastDerivedTexels);
            Assert.AreNotSame(old, next);
            Assert.IsNull(RasterFixtures.Differs(next, after, _theme));
            Assert.IsNull(RasterFixtures.Differs(old, map, _theme));
        }

        [Test]
        public void SurfaceOnlyChangesRespectTheRoomModeAndReuseUntouchedTiles()
        {
            var terrain = new byte[256];
            var tiles = new byte[256];
            MapBlob Ground(byte mode) => new MapBlob(16, 16, tiles, (byte[])terrain.Clone(), null, mode);
            var none = Render(Ground(MapBlob.GroundTerrainOff));
            terrain[219] = 6;
            var muted = Render(Ground(MapBlob.GroundTerrainOff));
            Assert.IsNull(RasterFixtures.FirstDifference(none.GetPixels32(), muted.GetPixels32()));
            var visible = Render(Ground(MapBlob.GroundTerrainMap));
            Assert.IsNotNull(RasterFixtures.FirstDifference(muted.GetPixels32(), visible.GetPixels32()));
            terrain[219] = 5;
            var changed = Ground(MapBlob.GroundTerrainMap);
            var other = Render(changed);
            Assert.AreEqual(8 * 8, TerrainRaster.LastDerivedTexels);
            Assert.IsNotNull(RasterFixtures.FirstDifference(visible.GetPixels32(), other.GetPixels32()));
            Assert.IsNull(RasterFixtures.Differs(other, changed, _theme));
        }

        [Test]
        public void LandmarksChangeOnlySuppliedWallPigmentAndTheClassicCacheIsIsolated()
        {
            MapBlob Stamp(MapBlob source) => source.WithPublic(null, null, null, null, null, null,
                new[] { new MapAnchor(4, MapBlob.AnchorKindCave, new MapTile(4, 4),
                    new Roguehalla.Net.Protocol.MapRect(2, 2, 6, 6), 8, null) });
            var bare = new MapBlob(16, 16, new byte[256]);
            var floor = Render(bare);
            var markedFloor = Render(Stamp(bare));
            Assert.IsNull(RasterFixtures.FirstDifference(floor.GetPixels32(), markedFloor.GetPixels32()));
            var map = RasterFixtures.MapA();
            var walls = Render(map);
            var painted = Render(Stamp(map));
            Assert.IsNotNull(RasterFixtures.FirstDifference(walls.GetPixels32(), painted.GetPixels32()));
            Assert.AreSame(painted, Render(Stamp(RasterFixtures.MapA())));
            _mode.SetValue(null, false);
            var classic = Render(map);
            Assert.AreNotSame(walls, classic);
            Assert.IsNotNull(RasterFixtures.FirstDifference(walls.GetPixels32(), classic.GetPixels32()));
            Assert.AreSame(classic, Render(Stamp(map)));
        }
    }
}
