using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net.Protocol;
using UnityEditor;
using UnityEditor.Rendering;
using UnityEngine;
using UnityEngine.Rendering;

namespace Roguehalla.Client.Tests
{
    /// <summary>P-WORLD-DRIFT-1: loose ground lies the way the region's wind left it, and nowhere it would mislead.</summary>
    public sealed class WorldDriftTests
    {
        const int Size = 64, T = WindGround.Texels;

        static MapBlob Map(System.Func<int, int, RegionId> region, System.Func<int, int, bool> rock)
        {
            var tiles = new byte[Size * Size]; var zones = new byte[Size * Size];
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                zones[y * Size + x] = (byte)region(x, y);
                if (rock != null && rock(x, y)) tiles[y * Size + x] = MapBlob.Wall;
            }
            return new MapBlob(Size, Size, tiles, new byte[Size * Size], zones, MapBlob.GroundTerrainMap);
        }

        static Color32[] Bake(RegionId region, System.Func<int, int, bool> rock = null) => Bake(Map((x, y) => region, rock));
        static Color32[] Bake(MapBlob map) => WindGround.Bake(map, map.Regions, new byte[Size * Size], new float[Size * Size]);
        static Color32 At(Color32[] picture, Vector2 p) => picture[(int)(p.y * T) * Size * T + (int)(p.x * T)];
        static Vector2 Way(RegionId region) { float a = WindGround.Dir16(4, region) * Mathf.PI / 8; return new Vector2(Mathf.Cos(a), Mathf.Sin(a)); }
        static bool Boulder(int x, int y) => x >= 30 && x < 34 && y >= 30 && y < 34;

        // Mean over a strip that starts at the boulder and runs with (1) or against (-1) the wind.
        static float Strip(Color32[] picture, Vector2 way, float sign, float from, float to, System.Func<Color32, float> read)
        {
            float sum = 0; int n = 0;
            for (float d = from; d < to; d += .25f)
            for (float s = -1; s <= 1; s += .25f) { sum += read(At(picture, new Vector2(32, 32) + way * (sign * d) + new Vector2(-way.y, way.x) * s)); n++; }
            return sum / n;
        }

        [TestCase(RegionId.Fire, 7)]
        [TestCase(RegionId.Sentenced, 2)]
        [TestCase(RegionId.Plague, 5)]
        [TestCase(RegionId.Frost, 3)]
        [TestCase(RegionId.Holy, 6)]
        public void EachRegionHasOneWindTakenFromItsLandmark(RegionId region, int whenFrontIsFour)
        {
            Assert.That(WindGround.Dir16(4, region), Is.EqualTo(whenFrontIsFour));
            Assert.That(WindGround.Dir16(15, region), Is.EqualTo((whenFrontIsFour + 11) % 16));
        }

        [TestCase(RegionId.Frost)]
        [TestCase(RegionId.Holy)]
        public void LooseGroundSettlesBehindARockAndIsScouredBeforeIt(RegionId region)
        {
            var picture = Bake(region, Boulder); var way = Way(region);
            float behind = Strip(picture, way, 1, 3f, 5f, c => c.b), before = Strip(picture, way, -1, 3f, 5f, c => c.b);
            Assert.That(behind, Is.GreaterThan(before + 40), "laid down");
            behind = Strip(picture, way, 1, 3f, 4f, c => c.a); before = Strip(picture, way, -1, 3f, 4f, c => c.a);
            Assert.That(before, Is.GreaterThan(behind + 25), "carried off");
        }

        [Test]
        public void DunesAreSteepOnTheSideAwayFromTheWind()
        {
            var way = Way(RegionId.Holy);
            var along = Bake(RegionId.Holy).Select(c => ((c.r - 128) * way.x + (c.g - 128) * way.y) / 127f).OrderBy(x => x).ToArray();
            float fall = -along[along.Length / 100], rise = along[along.Length * 99 / 100];
            Assert.That(rise, Is.GreaterThan(.05f), "there are dunes at all");
            Assert.That(fall, Is.GreaterThan(1.5f * rise));
        }

        [Test]
        public void TheFieldsArePloughedInRows()
        {
            var picture = Bake(RegionId.Sentenced); var way = Way(RegionId.Sentenced);
            float across = picture.Average(c => Mathf.Abs(-(c.r - 128) * way.y + (c.g - 128) * way.x));
            float along = picture.Average(c => Mathf.Abs((c.r - 128) * way.x + (c.g - 128) * way.y));
            Assert.That(across, Is.GreaterThan(4f)); Assert.That(across, Is.GreaterThan(1.8f * along));
        }

        [TestCase(RegionId.Plague)]
        [TestCase(RegionId.Coliseum)]
        [TestCase(RegionId.None)]
        public void WetGroundAndTheArenaStayFlat(RegionId region)
        {
            Assert.That(Bake(region, Boulder).All(c => c.r == 128 && c.g == 128 && c.b == 0 && c.a == 0));
        }

        [Test]
        public void NothingLiesOnRockOrAcrossABorder()
        {
            var picture = Bake(Map((x, y) => x < 32 ? RegionId.Holy : RegionId.Frost, (x, y) => x >= 10 && x < 18 && y >= 10 && y < 18));
            for (float a = 12; a < 16; a += .25f)
            for (float b = 12; b < 16; b += .25f) Assert.That(At(picture, new Vector2(a, b)).b, Is.Zero, "rock");
            for (float y = 0; y < Size; y += .25f)
            for (float x = 31.5f; x < 32.5f; x += .25f)
            {
                var c = At(picture, new Vector2(x, y)); Assert.That(c.b, Is.LessThan(40), "border " + x + "," + y);
            }
        }

        // A region ends in a fade, not in steps: along a straight border no column of the slope may jump.
        [Test]
        public void ABorderDrawsNoRuledLine()
        {
            var picture = Bake(Map((x, y) => x < 32 ? RegionId.Holy : RegionId.Frost, null));
            float Column(int x) { float sum = 0; for (int y = 8 * T; y < (Size - 8) * T; y++) sum += picture[y * Size * T + x].r; return sum / ((Size - 16) * T); }
            float worst = 0; int where = 0;
            for (int x = 26 * T; x < 38 * T; x++) { float jump = Mathf.Abs(Column(x + 1) - Column(x)); if (jump > worst) { worst = jump; where = x; } }
            TestContext.WriteLine("largest jump " + worst + " at tile " + where / (float)T);
            Assert.That(worst, Is.LessThan(6));
        }

        [Test]
        public void TheSameMapGivesTheSamePictureInGoodTime()
        {
            var first = Bake(RegionId.Frost, Boulder); var clock = System.Diagnostics.Stopwatch.StartNew(); var again = Bake(RegionId.Frost, Boulder); clock.Stop();
            Assert.That(first.Length, Is.EqualTo(Size * T * Size * T));
            Assert.That(first.Select(c => (c.r, c.g, c.b, c.a)), Is.EqualTo(again.Select(c => (c.r, c.g, c.b, c.a))));
            TestContext.WriteLine("64 x 64 tiles of snow: " + clock.ElapsedMilliseconds + " ms");
            Assert.That(clock.ElapsedMilliseconds, Is.LessThan(2000));
        }

        [TestCase(RegionId.Frost)]
        [TestCase(RegionId.Holy)]
        public void AFullMapIsPaintedWithoutAPause(RegionId region)
        {
            const int full = 160; var tiles = new byte[full * full]; var zones = new byte[full * full];
            for (int i = 0; i < tiles.Length; i++) { zones[i] = (byte)region; if ((i % full / 5 + i / full / 5) % 4 == 0) tiles[i] = MapBlob.Wall; }
            var map = new MapBlob(full, full, tiles, new byte[full * full], zones, MapBlob.GroundTerrainMap);
            long best = long.MaxValue;
            for (int run = 0; run < 3; run++)
            {
                var clock = System.Diagnostics.Stopwatch.StartNew();
                WindGround.Bake(map, zones, new byte[full * full], new float[full * full]);
                best = Math.Min(best, clock.ElapsedMilliseconds);
            }
            TestContext.WriteLine("160 x 160 tiles of " + region + ": " + best + " ms");
            Assert.That(best, Is.LessThan(900), "ms in the editor, best of three");
        }

        [Test]
        public void TheWindTurnsWithTheLandmark()
        {
            var map = Map((x, y) => RegionId.Holy, null);
            var temple = new MapAnchor((byte)RegionId.Holy, MapBlob.AnchorKindHall, new MapTile(32, 32), new MapRect(30, 30, 4, 4), 12, new MapTile[0]);
            typeof(MapBlob).GetProperty("Anchors").SetValue(map, new[] { temple });
            float a = 14 * Mathf.PI / 8;
            Assert.That(Vector2.Distance(WindGround.Way(map, RegionId.Holy), new Vector2(Mathf.Cos(a), Mathf.Sin(a))), Is.LessThan(.001f));
        }

        // Browsers may stop at 16 textures in a fragment program. The editor does not mind a 17th, so count them.
        [Test]
        public void TheGroundKeepsToSixteenTexturesOnTheWeb()
        {
            const BindingFlags any = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            var compile = typeof(ShaderUtil).GetMethod("CompileShaderVariant", any);
            var keywords = typeof(ShaderUtil).GetMethod("GetShaderPlatformKeywordsForBuildTarget", any, null,
                new[] { typeof(ShaderCompilerPlatform), typeof(BuildTarget), typeof(GraphicsTier) }, null);
            Assert.That(compile, Is.Not.Null); Assert.That(keywords, Is.Not.Null);
            var platform = keywords.Invoke(null, new object[] { ShaderCompilerPlatform.GLES3x, BuildTarget.WebGL, GraphicsTier.Tier1 });
            object result = compile.Invoke(null, new object[] { Resources.Load<Shader>("Relief/Landscape"), 0, 0,
                Enum.Parse(compile.GetParameters()[3].ParameterType, "Fragment"), platform, new string[0],
                ShaderCompilerPlatform.GLES3x, BuildTarget.WebGL, GraphicsTier.Tier1, true });
            var bytes = (byte[])result.GetType().GetProperty("ShaderData").GetValue(result);
            string code = System.Text.Encoding.ASCII.GetString(bytes);
            var names = System.Text.RegularExpressions.Regex.Matches(code, @"uniform[^;\n]*sampler\w*\s+(\w+)")
                .Cast<System.Text.RegularExpressions.Match>().Select(m => m.Groups[1].Value).Distinct().ToArray();
            TestContext.WriteLine(names.Length + ": " + string.Join(" ", names));
            Assert.That(names.Length, Is.GreaterThan(8), "the count reads the program");
            Assert.That(names.Length, Is.LessThanOrEqualTo(16));
        }
    }
}
