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
        // A second wall stands two tiles south-east of the forge, inside its shadow.
        const int LoneX = 24, LoneY = 6, NearX = 13, NearY = 9;

        static MapBlob Plan()
        {
            var tiles = new byte[Size * Size];
            for (int y = 0; y < Forge.Length; y++)
            for (int x = 0; x < Forge[y].Length; x++)
                if (Forge[y][x] == '#') tiles[(y + 3) * Size + x + 3] = MapBlob.Wall;
            tiles[LoneY * Size + LoneX] = MapBlob.Wall;
            tiles[NearY * Size + NearX] = MapBlob.Wall;
            return new MapBlob(Size, Size, tiles, new byte[tiles.Length],
                Enumerable.Repeat((byte)5, tiles.Length).ToArray(), MapBlob.GroundTerrainMap);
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

        static float Reach(Picture p, float x, float y)
        {
            float far = 0;
            for (float t = .1f; t < 9; t += .1f)
                if (p.At(x + RegionRelief.SunRay.x * t, y + RegionRelief.SunRay.y * t).r > .5f) far = t;
            return far;
        }

        [Test]
        public void ABuildingShadesFurtherThanAWall() => Visit((map, scene) =>
        {
            var p = new Picture(scene.SunShade);
            float wall = Reach(p, LoneX + 1.02f, LoneY + 1.02f);
            Assert.That(wall, Is.InRange(.25f, 1.6f), "a wall one tile high");
            // South-east corner of the forge.
            float forge = Reach(p, 12.02f, 10.02f);
            Assert.Greater(forge, wall + .8f, "a building more than five tiles high");
        });

        [Test]
        public void OpenGroundAndTheSunnySideStayLit() => Visit((map, scene) =>
        {
            var p = new Picture(scene.SunShade);
            Assert.Less(p.At(20.5f, 24.5f).r, .02f, "open ground");
            Assert.Less(p.At(LoneX - .35f, LoneY + .5f).r, .1f, "west of the wall");
            Assert.Less(p.At(LoneX + .5f, LoneY - .35f).r, .1f, "north of the wall");
            Assert.Greater(p.At(LoneX + 1.25f, LoneY + .85f).r, .6f, "east of the wall");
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
            float x = LoneX + 1.25f, y = LoneY + .85f;
            Assert.Greater(new Picture(scene.SunShade).At(x, y).r, .6f);
            Assert.IsTrue(scene.Refresh(map.WithDestroyedTerrain(new uint[] { LoneY * Size + LoneX })));
            Assert.Less(new Picture(scene.SunShade).At(x, y).r, .02f);
            Assert.IsTrue(scene.Refresh(map));
            Assert.Greater(new Picture(scene.SunShade).At(x, y).r, .6f);
        });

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
