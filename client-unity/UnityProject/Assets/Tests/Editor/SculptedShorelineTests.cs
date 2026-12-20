using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net.Protocol;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedShorelineTests
    {
        [Test]
        public void HardContactCoresSurviveBothBlurAndAPaintedOverride()
        {
            const int w = 11, h = 7, n = w * h;
            const int size = RegionGround.RegionTexelsPerTile;
            byte[] tiles = Enumerable.Repeat((byte)MapBlob.Floor, n).ToArray();
            var terrain = new byte[n];
            var regions = Enumerable.Repeat((byte)RegionId.Plague, n).ToArray();
            terrain[2] = (byte)TerrainKind.Bog;
            regions[3] = (byte)RegionId.Fire;
            var map = new MapBlob(w, h, tiles, terrain, regions, MapBlob.GroundTerrainAll);
            var fen = PlagueGround.Build(map);
            for (int i = 0; i < n; i++)
                if (fen.Kind[i] != 0) fen.Kind[i] = (byte)(i % 3 + 1);
            var variants = new byte[n];
            variants[3 * w + 4] = 7; variants[3 * w + 5] = 8;
            typeof(PlagueGround).GetField("_paintedVariants", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(fen, variants);
            var make = typeof(RegionGround).GetMethod("BankColours", BindingFlags.Static | BindingFlags.NonPublic);
            var colour = (Color32[])make.Invoke(null, new object[] { fen, variants });
            var old = fen.Bake(size, variants);
            Assert.AreEqual(size * size * n, colour.Length);
            for (int i = 0; i < colour.Length; i++)
            {
                int x = (i % (w * size)) / size, y = i / (w * size * size);
                var art = colour[i];
                Assert.AreEqual(old[i].r, art.r);
                Assert.AreEqual(old[i].g, art.g);
                if (!fen.TryGet(x, y, RegionId.Plague, out var surface))
                {
                    Assert.AreEqual(default(Color32), art);
                    continue;
                }
                Assert.AreEqual(surface == SurfaceKind.ShallowWater ? 255 : 0, art.b);
                Assert.AreEqual(surface == SurfaceKind.Grass ? 255 : 0, art.a);
            }
            Assert.AreEqual(0, colour[2 * size].b);
            Assert.AreEqual(0, colour[3 * size].a);
            Assert.AreEqual(255, colour[(3 * w * size + 4) * size].b);
            Assert.AreEqual(0, colour[(3 * w * size + 5) * size].b);
        }

        [Test]
        public void NoAdditionalTextureReadOrDriftingWaterline()
        {
            string wash = File.ReadAllText(Path.Combine(Application.dataPath, "Resources", "Relief", "Landscape.shader"));
            Assert.AreEqual(1, wash.Split(new[] { "SAMPLE_TEXTURE2D_LOD(_Reeds," }, System.StringSplitOptions.None).Length - 1);
            StringAssert.Contains("at+clamp(washDrift,-.181,.181)*_World.xy", wash);
            StringAssert.Contains("saturate(a.b*flow*wetMask)", wash);
            StringAssert.Contains("lift*_RhInkClock.z", wash);
            StringAssert.Contains("softEdge=4.*reeds.b*(1.-reeds.b)", wash);
            StringAssert.Contains("poolCover=lerp(reeds.r,reeds.b,.80)", wash);
        }

        [Test]
        public void EvenOppositeNeighbourWashesKeepCellCentresDistinct()
        {
            for (int i = 0; i <= 100; i++)
            for (int j = -10; j <= 10; j++)
            {
                float soft = i * .01f, drift = .067f * .42f * j / 10;
                float ink = Mathf.Lerp(soft, 0, .80f) + 4 * soft * (1 - soft) * .10f + drift;
                float wet = Mathf.Lerp(soft, 1, .80f) - 4 * soft * (1 - soft) * .10f + drift;
                float Flow(float mask) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.15f, .84f, mask));
                Assert.Less(Flow(ink), .075f);
                Assert.Greater(Flow(wet), .925f);
            }
        }
    }
}
