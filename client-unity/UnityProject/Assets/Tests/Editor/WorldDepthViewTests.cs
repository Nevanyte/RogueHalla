using System;
using System.Linq;
using NUnit.Framework;
using Roguehalla.Net.Protocol;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace Roguehalla.Client.Tests
{
    /// <summary>P-WORLD-DEPTH-1, review notes: a hazard looks like one in a small window and on a map without regions.
    /// The look down into the ground fades out when tiles get small; the lava must stay lava when it does.</summary>
    public sealed class WorldDepthViewTests
    {
        const int Size = 48;
        static bool Lake(int x, int y) => x >= 17 && x < 31 && y >= 17 && y < 31;

        static MapBlob Map(TerrainKind kind, RegionId? region)
        {
            var codes = new byte[Size * Size];
            for (int i = 0; i < codes.Length; i++) if (Lake(i % Size, i / Size)) codes[i] = (byte)kind;
            return new MapBlob(Size, Size, new byte[codes.Length], codes,
                region.HasValue ? Enumerable.Repeat((byte)region.Value, codes.Length).ToArray() : null, MapBlob.GroundTerrainMap);
        }

        // Share of the middle of the lake that fits, seen by a camera of the given height in pixels.
        static float Share(MapBlob map, int height, Func<Color, bool> fits)
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("needs a graphics device");
            var root = new GameObject("Depth view test"); var eye = new GameObject("Eye"); RegionGround ground = null;
            var target = new RenderTexture(height, height, 24, RenderTextureFormat.ARGBHalf); Texture2D copy = null;
            float steps = Shader.GetGlobalFloat("_RhGroundSteps"); var before = RenderTexture.active;
            try
            {
                Shader.SetGlobalFloat("_RhGroundSteps", 10);
                ground = RegionGround.CreateRelief(root.transform, map, 1);
                var camera = eye.AddComponent<Camera>(); eye.AddComponent<UniversalAdditionalCameraData>();
                camera.orthographic = true; camera.orthographicSize = 9; camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = Color.black;
                var middle = ArenaView.WorldPoint(Size * 16f, Size * 16f); eye.transform.position = new Vector3(middle.x, middle.y, -30);
                camera.targetTexture = target; camera.Render(); camera.targetTexture = null;
                RenderTexture.active = target; copy = new Texture2D(height, height, TextureFormat.RGBAFloat, false, true);
                copy.ReadPixels(new Rect(0, 0, height, height), 0, 0);
                int from = height * 3 / 10, n = height * 4 / 10;
                return copy.GetPixels(from, from, n, n).Count(fits) / (float)(n * n);
            }
            finally
            {
                Shader.SetGlobalFloat("_RhGroundSteps", steps); RenderTexture.active = before; ground?.Dispose();
                Object.DestroyImmediate(copy); Object.DestroyImmediate(eye); Object.DestroyImmediate(root); target.Release(); Object.DestroyImmediate(target);
            }
        }

        static bool Hot(Color c) => c.r > .5f && c.g > .12f && c.b < .5f * c.r;

        [Test]
        public void LavaStaysLavaInASmallWindow([Values(280, 330, 400)] int height)
        {
            var map = Map(TerrainKind.Lava, RegionId.Fire);
            float large = Share(map, 900, Hot), small = Share(map, height, Hot);
            TestContext.WriteLine($"hot share: 900 px {large:0.000}, {height} px {small:0.000}");
            Assert.That(large, Is.GreaterThan(.04f), "the lake shows open melt at full size");
            // Before the fix: nothing hot at 280 and 330 pixels, one glowing patch (.94) at 400.
            Assert.That(small, Is.InRange(.6f * large, 1.5f * large), "the melt is as open in a small window");
        }

        [Test]
        public void LavaIsHotOnAMapWithoutRegions()
        {
            float hot = Share(Map(TerrainKind.Lava, null), 900, Hot);
            TestContext.WriteLine($"hot share without regions {hot:0.000}"); Assert.That(hot, Is.GreaterThan(.04f));
        }

        [Test]
        public void ABogIsWaterOnAMapWithoutRegions()
        {
            // Moss is yellow-green: more red than blue. Water and tea are not.
            float moss = Share(Map(TerrainKind.Bog, null), 900, c => c.r > 1.5f * c.b && c.g > .10f);
            TestContext.WriteLine($"moss share without regions {moss:0.000}"); Assert.That(moss, Is.LessThan(.2f));
        }
    }
}
