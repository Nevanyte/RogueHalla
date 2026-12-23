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
    /// <summary>P-WORLD-LIGHT-1: the sun shadow comes from the shapes that stand on the map.</summary>
    public sealed class WorldShadeOracleTests
    {
        const int Size = 32;
        static readonly string[] Forge = {
            "###..####", "#.......#", "#.......#", "#..###..#",
            "#..###...", "#........", "#########"
        };

        static bool Graphics => SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null &&
            SystemInfo.supports2DArrayTextures && SystemInfo.SupportsTextureFormat(TextureFormat.R8);

        // The forge stands at (3,3), more than five tiles tall. One wall stands alone at (24,6).
        // A second wall stands against the east side of the forge, inside its shadow.
        const int LoneX = 24, LoneY = 6, NearX = 12, NearY = 9;

        static MapBlob Plan()
        {
            var tiles = new byte[Size * Size];
            for (int y = 0; y < Forge.Length; y++)
            for (int x = 0; x < Forge[y].Length; x++)
                if (Forge[y][x] == '#') tiles[(y + 3) * Size + x + 3] = MapBlob.Wall;
            tiles[LoneY * Size + LoneX] = MapBlob.Wall;
            tiles[NearY * Size + NearX] = MapBlob.Wall;
            return new MapBlob(Size, Size, tiles, new byte[tiles.Length],
                Enumerable.Repeat((byte)1, tiles.Length).ToArray(), MapBlob.GroundTerrainMap);
        }

        static void Visit(Action<MapBlob, RegionRelief> inspect)
        {
            if (!Graphics) Assert.Ignore("needs a graphics device");
            var root = new GameObject("World shade test");
            RegionGround ground = null;
            RegionRelief scene = null;
            try
            {
                var map = Plan();
                ground = RegionGround.CreateRelief(root.transform, map, 1);
                scene = RegionRelief.Create(root.transform, map, ground);
                Assert.IsNotNull(scene.SunShade, "the scenery has a shadow picture");
                inspect(map, scene);
            }
            finally
            {
                scene?.Dispose();
                ground?.Dispose();
                Object.DestroyImmediate(root);
            }
        }

        sealed class Picture
        {
            readonly Color[] _pixels; readonly int _w, _h;
            internal Picture(Texture source)
            {
                _w = source.width; _h = source.height;
                var copy = RenderTexture.GetTemporary(_w, _h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
                UnityEngine.Graphics.Blit(source, copy);
                var before = RenderTexture.active; RenderTexture.active = copy;
                var tex = new Texture2D(_w, _h, TextureFormat.RGBA32, false, true);
                tex.ReadPixels(new Rect(0, 0, _w, _h), 0, 0);
                RenderTexture.active = before; RenderTexture.ReleaseTemporary(copy);
                _pixels = tex.GetPixels(); Object.DestroyImmediate(tex);
            }
            // Row 0 of the picture is the north edge of the map, as for every other map texture.
            internal Color At(float x, float y) => _pixels[
                Mathf.Clamp((int)(y / Size * _h), 0, _h - 1) * _w + Mathf.Clamp((int)(x / Size * _w), 0, _w - 1)];
        }

        static float Reach(Picture p, float x, float y) => Reach(p, x, y, WorldSun.RayOf(WorldSun.HomeBearing, 1));

        static float Reach(Picture p, float x, float y, Vector2 ray)
        {
            float far = 0;
            for (float t = .1f; t < 9; t += .1f)
                if (p.At(x + ray.x * t, y + ray.y * t).r > .5f) far = t;
            return far;
        }

        [Test]
        public void ABuildingShadesFurtherThanAWall() => Visit((map, scene) =>
        {
            var p = new Picture(scene.SunShade);
            // Measured from the middle of the last wall tile, along the ray.
            float wall = Reach(p, LoneX + .5f, LoneY + .5f);
            Assert.That(wall, Is.InRange(.8f, 2.2f), "a rock one tile high");
            float forge = Reach(p, 11.5f, 9.5f);
            Assert.Greater(forge, wall + .8f, "a building more than five tiles high");
        });

        [Test]
        public void OpenGroundAndTheSunnySideStayLit() => Visit((map, scene) =>
        {
            var p = new Picture(scene.SunShade);
            // Loose rocks stand here and there. Nearly all of the open quarter is in the sun.
            int lit = 0, seen = 0;
            for (int y = 16; y < 31; y++)
            for (int x = 16; x < 31; x++, seen++)
                if (p.At(x + .5f, y + .5f).r < .02f) lit++;
            Assert.Greater(lit, seen * .8f, "open ground");
            Assert.Less(p.At(LoneX - .35f, LoneY + .5f).r, .1f, "west of the wall");
            Assert.Less(p.At(LoneX + .5f, LoneY - .35f).r, .1f, "north of the wall");
            Assert.Greater(p.At(LoneX + 1.15f, LoneY + .8f).r, .6f, "east of the wall");
        });

        [Test]
        public void StoneIsShadedByItsNeighbourAndNotByItself() => Visit((map, scene) =>
        {
            var p = new Picture(scene.SunShade);
            var lone = p.At(LoneX + .5f, LoneY + .5f);
            Assert.That(lone.a * RegionRelief.ShadeTop, Is.InRange(.8f, 1.5f), "height of a plain wall");
            Assert.Less(lone.g, lone.a, "its own top is in the sun");
            var near = p.At(NearX + .5f, NearY + .5f);
            Assert.Greater(near.g, near.a + .02f, "the building's shadow reaches over this wall");
        });

        [Test]
        public void ADestroyedWallTakesItsShadowAway() => Visit((map, scene) =>
        {
            float x = LoneX + 1.15f, y = LoneY + .8f;
            Assert.Greater(new Picture(scene.SunShade).At(x, y).r, .6f);
            Assert.IsTrue(scene.Refresh(map.WithDestroyedTerrain(new uint[] { LoneY * Size + LoneX })));
            Assert.Less(new Picture(scene.SunShade).At(x, y).r, .02f);
            Assert.IsTrue(scene.Refresh(map));
            Assert.Greater(new Picture(scene.SunShade).At(x, y).r, .6f);
        });

        [Test]
        public void TheShadowTurnsAndLengthensWithTheSun() => Visit((map, scene) =>
        {
            float before = Reach(new Picture(scene.SunShade), LoneX + .5f, LoneY + .5f);
            var low = WorldSun.RayOf(WorldSun.HomeBearing - 12, 1.8f);
            // The part in view turns at once and the rest of the map follows when the sun rests.
            scene.AimSun(low, LoneX, LoneY, 5, 5, 1);
            var near = new Picture(scene.SunShade);
            Assert.Greater(Reach(near, LoneX + .5f, LoneY + .5f, low) * low.magnitude, before + .4f, "in view");
            scene.AimSun(low, LoneX, LoneY, 5, 5, 1);
            Assert.Greater(Reach(new Picture(scene.SunShade), 11.5f, 9.5f, low) * low.magnitude, before + .8f, "the whole map");
        });

        [Test]
        public void OneSunStandsInOnePartOfTheSkyAndEveryRegionHasItsOwnHour()
        {
            var rows = Enumerable.Range(1, 6).Select(i => RegionAtmosphereTable.Get(i).Params).ToArray();
            foreach (var p in rows)
            {
                Assert.LessOrEqual(Mathf.Abs(p.SunBearing - WorldSun.HomeBearing), WorldSun.MaxSwing, "the same part of the sky");
                Assert.That(p.SunReach, Is.InRange(.7f, 1.7f), "a readable shadow length");
                Assert.Greater(p.SunHue.r, p.SunHue.b - .13f, "the light is not bluer than the shade");
                Assert.Greater(p.SkyHue.b, p.SkyHue.r, "shade is cooler than the light");
            }
            for (int i = 0; i < rows.Length; i++)
            for (int j = i + 1; j < rows.Length; j++)
            {
                var a = rows[i]; var b = rows[j];
                float light = Mathf.Abs(a.SunHue.r - b.SunHue.r) + Mathf.Abs(a.SunHue.g - b.SunHue.g) + Mathf.Abs(a.SunHue.b - b.SunHue.b);
                float place = (WorldSun.RayOf(a.SunBearing, a.SunReach) - WorldSun.RayOf(b.SunBearing, b.SunReach)).magnitude;
                Assert.Greater(light + place, .12f, "regions " + (i + 1) + " and " + (j + 1) + " differ");
            }
            // Crossing a border passes through the hours between, never through a jump.
            var half = AtmosphereParams.Lerp(rows[0], rows[4], .5f);
            Assert.That(half.SunBearing, Is.EqualTo((rows[0].SunBearing + rows[4].SunBearing) / 2).Within(.01f));
            Assert.That(half.SunReach, Is.EqualTo((rows[0].SunReach + rows[4].SunReach) / 2).Within(.01f));
        }

        [Test]
        public void ReceiversCompileForTheWeb()
        {
            var compiler = typeof(RegionShaderWebCompileEditModeTests).GetMethod(
                "FragmentErrorsOnWeb", BindingFlags.NonPublic | BindingFlags.Static);
            foreach (string name in new[] { "Relief/WorldShade", "Relief/Stone", "Relief/Landscape", "Sculpture/Figure" })
            {
                var shader = Resources.Load<Shader>(name);
                Assert.IsNotNull(shader, name);
                var errors = (string[])compiler.Invoke(null, new object[] { shader, Array.Empty<string>() });
                Assert.IsEmpty(errors, name + "\n" + string.Join("\n", errors));
            }
        }
    }
}
