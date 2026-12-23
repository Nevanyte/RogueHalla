using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Roguehalla.Net.Protocol;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Roguehalla.Client.Tests
{
    /// <summary>P-WORLD-DEPTH-1: the painted ground has depth, all of it below the plane the game is played on, and every
    /// hazard still begins on screen where its tiles begin. "Today" in a comment is the flat ground before this packet.</summary>
    public sealed class WorldDepthTests
    {
        const int Size = 72, T = GroundDepth.Texels, Row = Size * T;

        static WashHeights _drawn;
        static WashHeights Drawn
        {
            get
            {
                if (_drawn != null) return _drawn;
                byte[] book = Resources.Load<TextAsset>("Relief/WashBook").bytes;
                return _drawn = new WashHeights(book, 12, BitConverter.ToInt32(book, 4));
            }
        }

        static MapBlob Map(RegionId region, Func<int, int, bool> rock = null, Func<int, int, TerrainKind> ground = null, int size = Size)
        {
            var tiles = new byte[size * size]; var codes = new byte[tiles.Length];
            for (int i = 0; i < tiles.Length; i++)
            {
                if (rock != null && rock(i % size, i / size)) tiles[i] = MapBlob.Wall;
                if (ground != null) codes[i] = (byte)ground(i % size, i / size);
            }
            return new MapBlob((ushort)size, (ushort)size, tiles, codes, Enumerable.Repeat((byte)region, tiles.Length).ToArray(), MapBlob.GroundTerrainMap);
        }

        static Color32[] Banks(MapBlob map) => (Color32[])typeof(GroundEdges).GetMethod("Banks", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)
            .Invoke(null, new object[] { PlagueGround.Build(map) });

        static GroundDepth.Picture Bake(MapBlob map, float[] built = null) => Ready(map, built)();

        // Everything RegionGround has in hand before the ground is carved.
        static Func<GroundDepth.Picture> Ready(MapBlob map, float[] built = null)
        {
            int n = map.W * map.H * T * T;
            var cover = new Color32[n]; var pits = new Color32[n]; built = built ?? new float[map.W * map.H];
            GroundEdges.Terrain(map.Terrain, map.W, map.H, T, built, cover, pits);
            var banks = Banks(map); var drawn = Drawn;
            return () => GroundDepth.Bake(map, map.Regions, map.Terrain, built, cover, pits, banks, drawn);
        }

        static int At(float x, float y) => (int)(y * T) * Row + (int)(x * T);
        static float Down(GroundDepth.Picture p, int i) => GroundDepth.Of(p.Depth[i].r);
        static bool Boulder(int x, int y) => x >= 34 && x < 38 && y >= 34 && y < 38;
        static bool Channel(int x, int y) => x >= 10 && x < 62 && y >= 30 && y < 33;

        // Share of open texels, away from the edge of the map, that fit.
        static float Share(GroundDepth.Picture p, Func<int, bool> fits)
        {
            int hit = 0, n = 0;
            for (int y = 8 * T; y < (Size - 8) * T; y++)
            for (int x = 8 * T; x < (Size - 8) * T; x++) { n++; if (fits(y * Row + x)) hit++; }
            return hit / (float)n;
        }

        [Test]
        public void GroundPeopleWalkOnIsNeverDeeperThanAQuarterTile([Values(RegionId.Fire, RegionId.Sentenced, RegionId.Plague, RegionId.Frost, RegionId.Holy)] RegionId region)
        {
            var p = Bake(Map(region, Boulder)); float deepest = Enumerable.Range(0, p.Depth.Length).Max(i => Down(p, i));
            TestContext.WriteLine(region + " deepest " + deepest);                          // today 0 everywhere
            Assert.That(deepest, Is.InRange(.05f, GroundDepth.Walked + .003f));
        }

        [TestCase(RegionId.Holy, .11f)]     // measured .17 on the prototype for both, today 0
        [TestCase(RegionId.Frost, .10f)]
        public void SandAndSnowLieInHills(RegionId region, float between)
        {
            var p = Bake(Map(region)); var all = new List<float>();
            for (int y = 8 * T; y < (Size - 8) * T; y++) for (int x = 8 * T; x < (Size - 8) * T; x++) all.Add(Down(p, y * Row + x));
            all.Sort(); float low = all[all.Count * 97 / 100], high = all[all.Count * 3 / 100];
            TestContext.WriteLine(region + " hollows " + low + " tops " + high);
            Assert.That(low - high, Is.GreaterThan(between));
            Assert.That(high, Is.LessThan(.06f), "the plane is the top");
        }

        // The hills are the drawn ones: the sheet's own height at the address the shader paints it.
        [TestCase(RegionId.Holy, WashHeights.Sand)]
        [TestCase(RegionId.Frost, WashHeights.Snow)]
        public void TheDrawnDunesAreTheHills(RegionId region, int sheet)
        {
            var p = Bake(Map(region)); double a = 0, b = 0, aa = 0, bb = 0, ab = 0; int n = 0;
            for (int y = 8 * T; y < (Size - 8) * T; y++)
            for (int x = 8 * T; x < (Size - 8) * T; x++)
            {
                int i = y * Row + x; if (p.Depth[i].a < 150) continue;
                double h = Drawn.Drawn(sheet, (x + .5f) / T, (y + .5f) / T), d = -Down(p, i);
                n++; a += h; b += d; aa += h * h; bb += d * d; ab += h * d;
            }
            Assert.That(n, Is.GreaterThan(5000), "hills stand somewhere");
            double fit = (ab / n - a / n * b / n) / Math.Sqrt((aa / n - a / n * a / n) * (bb / n - b / n * b / n));
            TestContext.WriteLine(region + " fit " + fit);
            Assert.That(fit, Is.GreaterThan(.8));
        }

        [Test]
        public void TheShaderReadsTheDrawingWhereTheHillWasBaked()
        {
            string code = Regex.Replace(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Relief/Landscape.shader")), @"\s+", "");
            string N(float f) => f.ToString("0.0###", System.Globalization.CultureInfo.InvariantCulture).TrimStart('0');
            StringAssert.Contains("DrawnHill(8.,t,float2(1.,0.),float2(" + N(WashHeights.SandScale) + "," + N(WashHeights.SandScale) + "))", code);
            StringAssert.Contains("DrawnHill(6.,t,float2(.9877,-.1564),float2(" + N(WashHeights.SnowScaleX) + "," + N(WashHeights.SnowScaleY) + "))", code);
        }

        [Test]
        public void AThirdOfTheSandIsNearlyFlat()
        {
            var p = Bake(Map(RegionId.Holy)); float calm = Share(p, i => p.Depth[i].a < 90), tall = Share(p, i => p.Depth[i].a > 190);
            TestContext.WriteLine("calm " + calm + " tall " + tall);
            Assert.That(calm, Is.InRange(.15f, .65f)); Assert.That(tall, Is.GreaterThan(.12f));
        }

        [Test]
        public void ACrestThrowsAShade()
        {
            var p = Bake(Map(RegionId.Holy)); float shade = Share(p, i => p.Depth[i].b > 60);
            TestContext.WriteLine("in the hills' own shade: " + shade);
            Assert.That(shade, Is.InRange(.02f, .45f));
        }

        [Test]
        public void ABogHasThreeDepthsOfWaterAndTussocks()
        {
            bool Bog(int x, int y) => x >= 8 && x < 64 && y >= 8 && y < 64;
            var p = Bake(Map(RegionId.Plague, null, (x, y) => Bog(x, y) ? TerrainKind.Bog : TerrainKind.None));
            float Bed(int i) => GroundDepth.Of(p.Depth[i].a);
            float dry = Share(p, i => Bed(i) < GroundDepth.Water), shelf = Share(p, i => Bed(i) >= .11f && Bed(i) < .20f),
                middle = Share(p, i => Bed(i) >= .22f && Bed(i) < .34f), black = Share(p, i => Bed(i) >= .38f);
            TestContext.WriteLine("tussock " + dry + " shelf " + shelf + " middle " + middle + " black " + black);
            Assert.That(shelf, Is.GreaterThan(.08f)); Assert.That(middle, Is.GreaterThan(.08f)); Assert.That(black, Is.GreaterThan(.05f));
            Assert.That(dry, Is.InRange(.004f, .20f), "land in the water is rare: it is still bog");
            Assert.That(Share(p, i => Down(p, i) > GroundDepth.Water + .003f), Is.LessThan(.001f), "the water stands at one level");
        }

        // The rim of every hazard lies on the plane, so it is drawn at its true place, and the drop starts there.
        [TestCase(TerrainKind.Bog, RegionId.Plague)]
        [TestCase(TerrainKind.Ice, RegionId.Frost)]
        [TestCase(TerrainKind.Lava, RegionId.Fire)]
        public void AHazardBeginsAtItsTiles(TerrainKind kind, RegionId region)
        {
            var p = Bake(Map(region, null, (x, y) => Channel(x, y) ? kind : TerrainKind.None));
            float worst = 0, rim = 0;
            for (float x = 14; x < 58; x += .25f)
            foreach (int way in new[] { -1, 1 })
            {
                float edge = way < 0 ? 30 : 33, found = 9;
                bool Within(float y)
                {
                    var c = p.Depth[At(x, y)];
                    return kind == TerrainKind.Lava ? c.g > 128 : kind == TerrainKind.Ice ? GroundDepth.Of(c.r) > GroundDepth.Ice * .5f : GroundDepth.Of(c.a) > .098f;
                }
                // A bog is met from outside, since land stands in it; the others from their middle, since snow lies in hollows.
                if (kind == TerrainKind.Bog) { for (float d = 1.125f; d >= -1.2f; d -= .25f) if (Within(edge + way * d)) { found = d + .125f; break; } }
                else for (float d = -1.125f; d <= 1.2f; d += .25f) if (!Within(edge + way * d)) { found = d - .125f; break; }
                worst = Mathf.Max(worst, Mathf.Abs(found));
                if (found < 9) rim = Mathf.Max(rim, Down(p, At(x, edge + way * (found + .375f))));
            }
            TestContext.WriteLine(kind + " shore off by at most " + worst + ", rim lies " + rim + " deep");
            Assert.That(worst, Is.LessThan(.55f), "tiles between the drawn and the real edge");    // GroundEdges drifts by up to .28 before rounding
            Assert.That(rim, Is.LessThan(.05f), "the bank beside it lies on the plane");
        }

        [Test]
        public void LavaKnowsItsMiddleFromItsBanks()
        {
            var p = Bake(Map(RegionId.Fire, null, (x, y) => Channel(x, y) ? TerrainKind.Lava : TerrainKind.None));
            float Bank(float y) => (p.Depth[At(36, y)].g - 127.5f) * GroundDepth.BankReach * 2 / 255f;
            TestContext.WriteLine("middle " + Bank(31.5f) + " outside " + Bank(29) + " far " + Bank(20));
            Assert.That(Bank(31.5f), Is.InRange(.8f, 1.5f)); Assert.That(Bank(29), Is.InRange(-1.4f, -.5f)); Assert.That(Bank(20), Is.LessThan(-1.4f));
        }

        [Test]
        public void FeetOfWallsPavingAndLandmarksLieOnThePlane([Values(RegionId.Fire, RegionId.Sentenced, RegionId.Plague, RegionId.Frost, RegionId.Holy)] RegionId region)
        {
            var map = Map(region, Boulder); var built = new float[Size * Size];
            for (int y = 10; y < 16; y++) for (int x = 10; x < 16; x++) built[y * Size + x] = 1;
            var hall = new MapAnchor((byte)region, MapBlob.AnchorKindHall, new MapTile(53, 53), new MapRect(50, 50, 6, 6), 4, new MapTile[0]);
            typeof(MapBlob).GetProperty("Anchors").SetValue(map, new[] { hall });
            var p = Bake(map, built);
            foreach (var box in new[] { new RectInt(34, 34, 4, 4), new RectInt(10, 10, 6, 6), new RectInt(50, 50, 6, 6) })
            for (float y = box.yMin - .12f; y < box.yMax + .13f; y += .125f)
            for (float x = box.xMin - .12f; x < box.xMax + .13f; x += .125f)
                Assert.That(Down(p, At(x, y)), Is.LessThan(.006f), box + " at " + x + "," + y);
            Assert.That(Enumerable.Range(0, p.Depth.Length).Max(i => Down(p, i)), Is.GreaterThan(.05f), "there is depth elsewhere");
        }

        [Test]
        public void TheArenaFloorAndItsGatesStayFlatAndABorderIsNoStep()
        {
            var map = Map(RegionId.Holy);
            for (int y = 0; y < Size; y++) for (int x = 36; x < Size; x++) map.Regions[y * Size + x] = (byte)RegionId.Coliseum;
            var p = Bake(map);
            for (float y = 0; y < Size; y += .25f) for (float x = 35.8f; x < Size; x += .25f) Assert.That(Down(p, At(x, y)), Is.LessThan(.006f), x + "," + y);
            // The hills end unevenly: no column of the picture may step down all at once.
            float Column(int x) { float sum = 0; for (int y = 8 * T; y < (Size - 8) * T; y++) sum += Down(p, y * Row + x); return sum / ((Size - 16) * T); }
            float worst = 0; for (int x = 20 * T; x < 36 * T; x++) worst = Mathf.Max(worst, Mathf.Abs(Column(x + 1) - Column(x)));
            TestContext.WriteLine("largest step of a column " + worst);
            Assert.That(worst, Is.LessThan(.02f)); Assert.That(Column(16 * T), Is.GreaterThan(.03f));
        }

        static readonly string[] Laid = { "frost.drift", "frost.snowbank", "frost.flurry", "fire.ashheap" };
        static readonly byte[] LaidKinds = { 35, 39, 40, 10 };

        static MapBlob Dressed(RegionId region, byte kind)
        {
            var map = Map(region); var props = new List<MapProp>();
            for (int y = 12; y < 60; y += 8) for (int x = 12; x < 60; x += 8) props.Add(new MapProp(kind, (ushort)(x * 32 + 16), (ushort)(y * 32 + 16), 0, 0));
            typeof(MapBlob).GetProperty("Props").SetValue(map, props.ToArray());
            return map;
        }

        [Test]
        public void ADriftIsAMoundOfTheGround([Values(0, 1, 2, 3)] int which)
        {
            var region = which == 3 ? RegionId.Fire : RegionId.Frost; var map = Dressed(region, LaidKinds[which]);
            var p = Bake(map); float crest = 0, round = 0; int n = 0;
            foreach (var prop in map.Props)
            {
                float x = prop.X / 32f, y = prop.Y / 32f; crest += Down(p, At(x, y)); n++;
                float ring = 0; for (int k = 0; k < 16; k++) ring += Down(p, At(x + 2.1f * Mathf.Cos(k * Mathf.PI / 8), y + 2.1f * Mathf.Sin(k * Mathf.PI / 8))) / 16;
                round += ring;
            }
            TestContext.WriteLine(Laid[which] + " lies " + crest / n + " deep, the ground round it " + round / n);
            Assert.That(round / n - crest / n, Is.GreaterThan(which == 3 ? .015f : .04f));
        }

        [Test]
        public void ADriftDrawsNoMesh([Values(0, 1, 2, 3)] int which)
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("needs a graphics device");
            int Shown(MapBlob map)
            {
                var root = new GameObject("World depth test"); RegionGround ground = null; RegionRelief scene = null;
                try { ground = RegionGround.CreateRelief(root.transform, map, 1); scene = RegionRelief.Create(root.transform, map, ground); return scene.DressCount; }
                finally { scene?.Dispose(); ground?.Dispose(); Object.DestroyImmediate(root); }
            }
            var region = which == 3 ? RegionId.Fire : RegionId.Frost;
            Assert.That(Shown(Dressed(region, 31)), Is.GreaterThan(5), "other scenery still stands");
            Assert.That(Shown(Dressed(region, LaidKinds[which])), Is.Zero, Laid[which]);
        }

        [Test]
        public void TheSameMapGivesTheSamePicture()
        {
            var map = Map(RegionId.Holy, Boulder); var a = Bake(map); var b = Bake(map);
            Assert.That(a.Depth.Select(c => (c.r, c.g, c.b, c.a)), Is.EqualTo(b.Depth.Select(c => (c.r, c.g, c.b, c.a))));
            Assert.That(a.Light.Select(c => (c.r, c.g, c.b, c.a)), Is.EqualTo(b.Light.Select(c => (c.r, c.g, c.b, c.a))));
            Assert.That(a.Depth.Any(c => c.r > 0), "the picture is not empty");
        }

        [TestCase(RegionId.Holy)]
        [TestCase(RegionId.Frost)]
        [TestCase(RegionId.Plague)]
        public void AFullMapIsCarvedWithoutAPause(RegionId region)
        {
            var map = Map(region, (x, y) => (x / 5 + y / 5) % 4 == 0, (x, y) => (x / 5 + y / 5) % 4 == 2 && region == RegionId.Plague ? TerrainKind.Bog : TerrainKind.None, 160);
            var sand = Map(RegionId.Holy, (x, y) => (x / 5 + y / 5) % 4 == 0, null, 160); var carve = Ready(map);
            Assert.That(carve().Depth.Any(c => c.r > 0), "the picture is not empty");
            // Measured against the wind picture of a desert (P-WORLD-DRIFT-1) in the same minute, so a busy machine decides nothing.
            long best = long.MaxValue, wind = long.MaxValue; var built = new float[map.W * map.H];
            for (int run = 0; run < 4; run++)
            {
                var clock = System.Diagnostics.Stopwatch.StartNew(); carve(); best = Math.Min(best, clock.ElapsedMilliseconds);
                clock.Restart(); WindGround.Bake(sand, sand.Regions, sand.Terrain, built); wind = Math.Min(wind, clock.ElapsedMilliseconds);
            }
            TestContext.WriteLine("160 x 160 tiles of " + region + ": " + best + " ms, the wind picture of a desert " + wind + " ms");
            Assert.That(best, Is.LessThan(Math.Max(600, 4 * wind)), "ms in the editor, best of four");
        }

        [Test]
        public void LowDrawsNoMarchAndTheMarchIsShort()
        {
            var was = AtmosphereQuality.EffectiveQuality();
            try
            {
                AtmosphereQuality.ApplyPreset(ShowcaseQuality.Low, false); Assert.That(AtmosphereQuality.GroundSteps, Is.Zero);
                AtmosphereQuality.ApplyPreset(ShowcaseQuality.High, false); Assert.That(AtmosphereQuality.GroundSteps, Is.InRange(6, 12));
            }
            finally { AtmosphereQuality.ApplyPreset(was, false); }
            string code = Regex.Replace(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Relief/Landscape.shader")), @"\s+", "");
            StringAssert.Contains("if(_RhGroundSteps>.5&&", code);
            var loop = Regex.Match(code, @"\[loop\]for\(inti=1;i<=(\d+);i\+\+\)"); Assert.That(loop.Success, "the march has a fixed end");
            Assert.That(int.Parse(loop.Groups[1].Value), Is.LessThanOrEqualTo(12));
        }
    }
}
