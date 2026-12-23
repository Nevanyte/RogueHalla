using System;
using System.Linq;
using NUnit.Framework;
using Roguehalla.Net.Protocol;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Roguehalla.Client.Tests
{
    /// <summary>P-WORLD-LIGHT-1: rock and shores may wander, but never so far that the picture lies about the tiles.</summary>
    public sealed class WorldRockTests
    {
        const int Size = 32;
        static bool Graphics => SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null &&
            SystemInfo.supports2DArrayTextures && SystemInfo.SupportsTextureFormat(TextureFormat.R8);

        // A long wall, a wide mass with a stepped side, a lone boulder and a low run.
        static byte[] Rocks()
        {
            var tiles = new byte[Size * Size];
            for (int x = 3; x < 27; x++) tiles[4 * Size + x] = MapBlob.Wall;
            for (int y = 9; y < 19; y++)
            for (int x = 4; x < 9 + (y - 9) / 2 * 2; x++) tiles[y * Size + x] = MapBlob.Wall;
            tiles[10 * Size + 25] = MapBlob.Wall;
            for (int x = 5; x < 24; x++) tiles[25 * Size + x] = tiles[26 * Size + x] = MapBlob.Low;
            return tiles;
        }

        static void Visit(RegionId region, Action<MapBlob, RegionRelief> inspect)
        {
            if (!Graphics) Assert.Ignore("needs a graphics device");
            var root = new GameObject("World rock test");
            RegionGround ground = null; RegionRelief scene = null;
            try
            {
                var map = new MapBlob(Size, Size, Rocks(), new byte[Size * Size], Enumerable.Repeat((byte)region, Size * Size).ToArray(), MapBlob.GroundTerrainMap);
                ground = RegionGround.CreateRelief(root.transform, map, 1);
                scene = RegionRelief.Create(root.transform, map, ground);
                inspect(map, scene);
            }
            finally { scene?.Dispose(); ground?.Dispose(); Object.DestroyImmediate(root); }
        }

        static float Away(byte[] tiles, float x, float y)
        {
            float best = 99;
            for (int b = (int)y - 2; b <= (int)y + 2; b++)
            for (int a = (int)x - 2; a <= (int)x + 2; a++)
            {
                if (a < 0 || b < 0 || a >= Size || b >= Size || tiles[b * Size + a] == MapBlob.Floor) continue;
                float dx = Mathf.Max(0, Mathf.Max(a - x, x - a - 1)), dy = Mathf.Max(0, Mathf.Max(b - y, y - b - 1));
                best = Mathf.Min(best, Mathf.Sqrt(dx * dx + dy * dy));
            }
            return best;
        }

        // Highest surface over a point, or 0 where the ground is bare.
        static float Over(Vector3[] surface, float x, float y)
        {
            float top = 0;
            for (int i = 0; i < surface.Length; i += 3)
            {
                Vector3 a = surface[i], b = surface[i + 1], c = surface[i + 2];
                float d = (b.z - c.z) * (a.x - c.x) + (c.x - b.x) * (a.z - c.z);
                if (Mathf.Abs(d) < 1e-6f) continue;
                float u = ((b.z - c.z) * (x - c.x) + (c.x - b.x) * (y - c.z)) / d, v = ((c.z - a.z) * (x - c.x) + (a.x - c.x) * (y - c.z)) / d;
                if (u >= -.001f && v >= -.001f && u + v <= 1.001f) top = Mathf.Max(top, u * a.y + v * b.y + (1 - u - v) * c.y);
            }
            return top;
        }

        [Test]
        public void RockCoversItsTilesAndStaysBesideThem([Values(RegionId.Fire, RegionId.Sentenced, RegionId.Plague, RegionId.Frost, RegionId.Holy)] RegionId region)
        {
            Visit(region, (map, scene) =>
            {
                Assert.Greater(scene.RockCells, 100);
                var surface = scene.RockSurface();
                float far = surface.Max(p => Away(map.Tiles, p.x, p.z));
                Assert.LessOrEqual(far, RegionRelief.RockSlack + .02f, "rock drawn where a fighter can stand");
                for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float top = Over(surface, x + .5f, y + .5f);
                    byte tile = map.Tiles[y * Size + x];
                    if (tile == MapBlob.Floor) Assert.AreEqual(0, top, .001f, "bare ground at " + x + "," + y);
                    else if (tile == MapBlob.Low) Assert.That(top, Is.InRange(.12f, .72f), "low rock at " + x + "," + y);
                    else Assert.Greater(top, .78f, "high rock at " + x + "," + y);
                }
            });
        }

        [Test]
        public void ALongWallHasNoStraightFace()
        {
            Visit(RegionId.Frost, (map, scene) =>
            {
                var surface = scene.RockSurface();
                var south = new float[20];
                for (int i = 0; i < south.Length; i++)
                    for (float y = 4.5f; y < 5.5f; y += .02f) if (Over(surface, 5 + i, y) > .05f) south[i] = y;
                float mean = south.Average(), spread = Mathf.Sqrt(south.Average(v => (v - mean) * (v - mean)));
                Assert.Greater(spread, .05f, "the foot of the wall wanders");
                Assert.AreEqual(5, mean, .2f, "and still marks the edge of the tiles");
            });
        }

        [Test]
        public void ABreachOpensTheRockAndClosesAgain()
        {
            Visit(RegionId.Frost, (map, scene) =>
            {
                uint hole = 4 * Size + 12;
                var open = map.WithDestroyedTerrain(new[] { hole });
                Assert.IsTrue(scene.Refresh(open));
                var surface = scene.RockSurface();
                Assert.AreEqual(0, Over(surface, 12.5f, 4.5f), .001f, "the way is clear");
                Assert.Greater(Over(surface, 10.5f, 4.5f), .78f);
                Assert.LessOrEqual(surface.Max(p => Away(open.Tiles, p.x, p.z)), RegionRelief.RockSlack + .02f);
                Assert.IsTrue(scene.Refresh(map));
                Assert.Greater(Over(scene.RockSurface(), 12.5f, 4.5f), .78f, "and closes again");
            });
        }

        [Test]
        public void EveryCellShowsItsOwnGroundAndDangerIsNeverPaintedSmall()
        {
            const int w = 48, texels = 4;
            var kinds = new byte[w * w];
            // Pools, a two-wide stream and lone cells of every kind.
            var rng = new System.Random(5);
            for (int n = 0; n < 34; n++)
            {
                int cx = rng.Next(3, w - 3), cy = rng.Next(3, w - 3), r = rng.Next(0, 4); byte kind = (byte)rng.Next(1, 8);
                for (int y = -r; y <= r; y++) for (int x = -r; x <= r; x++)
                    if (x * x + y * y <= r * r + 1 && cx + x >= 0 && cy + y >= 0 && cx + x < w && cy + y < w) kinds[(cy + y) * w + cx + x] = kind;
            }
            for (int x = 4; x < 40; x++) kinds[20 * w + x] = kinds[21 * w + x] = (byte)TerrainKind.Lava;
            var a = new Color32[w * w * texels * texels]; var b = new Color32[a.Length];
            GroundEdges.Terrain(kinds, w, w, texels, new float[w * w], a, b);
            int danger = 0, painted = 0;
            for (int y = 0; y < w; y++)
            for (int x = 0; x < w; x++)
            {
                // The four texels around the middle of the cell.
                var sum = new float[8];
                for (int j = 1; j < 3; j++) for (int i = 1; i < 3; i++)
                {
                    int at = (y * texels + j) * w * texels + x * texels + i;
                    sum[(int)TerrainKind.Lava] += a[at].r; sum[(int)TerrainKind.Ice] += a[at].g; sum[(int)TerrainKind.Bog] += a[at].b; sum[(int)TerrainKind.Ember] += a[at].a;
                    sum[(int)TerrainKind.Light] += b[at].r; sum[(int)TerrainKind.Crevasse] += b[at].g;
                }
                int own = kinds[y * w + x];
                bool shown = own == 0 || own == (int)TerrainKind.Fence || own > 7;
                if (!shown) Assert.Greater(sum[own] / 4 / 255, .36f, "kind " + own + " at " + x + "," + y);
                if (own == (int)TerrainKind.Lava) danger += texels * texels;
                for (int j = 0; j < texels; j++) for (int i = 0; i < texels; i++)
                    if (a[(y * texels + j) * w * texels + x * texels + i].r > 102) painted++;
            }
            Assert.That(painted, Is.InRange((int)(danger * .97f), (int)(danger * 1.2f)), "lava is painted at least as large as it is");
        }

        static float Number(string shader, string pattern)
        {
            var found = System.Text.RegularExpressions.Regex.Match(System.IO.File.ReadAllText("Assets/Resources/" + shader), pattern);
            Assert.That(found.Success, shader + " no longer holds " + pattern);
            return float.Parse(found.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
        }

        [Test]
        public void TheLavaBankHidesAtMostAThirdOfATile()
        {
            // The bank moves the lava line south inside the shader, after the baked shore the other test reads.
            float deepest = Number("Relief/Landscape.shader", @"#define CARVED (\.\d+)");
            Number("Relief/Landscape.shader", @"float sink=CARVED\*saturate\((\.\d+)\+");
            Assert.That(deepest * .802f, Is.InRange(.2f, .334f));
        }

        [Test]
        public void AFighterKeepsMostOfItsColourInAnyShade()
        {
            float reach = Number("Sculpture/Figure.shader", @"SculptedDayAt\(i\.lightPoint\.xy,sn,hidden,0\.\),(\.\d+)\)");
            foreach (RegionId region in Enum.GetValues(typeof(RegionId)))
            {
                float share = Mathf.Lerp(.38f, .54f, RegionAtmosphereTable.Get(region).Params.SunStrength);
                // SculptedDay for a surface that faces down in full shade: the least light any part of a figure gets.
                float day = (1 - share) * .80f + share * .34f * .4f;
                Assert.That(1 - reach * (1 - day), Is.GreaterThanOrEqualTo(.72f), region.ToString());
            }
        }

        [Test]
        public void WallsKeepTheirContactWhenShadowsAreOff()
        {
            // Low and Medium switch the sun shadow off, so the old contact wash must stay at full strength there.
            StringAssert.Contains("contact*=1.-.74*_RhShade.x*saturate(_RhSwitch.y);", System.IO.File.ReadAllText("Assets/Resources/Relief/Landscape.shader"));
        }
    }
}
