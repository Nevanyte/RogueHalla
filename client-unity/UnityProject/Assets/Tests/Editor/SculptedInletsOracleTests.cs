using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Roguehalla.Net.Protocol;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedInletsOracleTests
    {
        static string Ground()
        {
            string path = Path.Combine(Application.dataPath, "Resources", "Relief", "Landscape.shader");
            var source = Regex.Replace(File.ReadAllText(path), @"//[^\r\n]*|/\*[\s\S]*?\*/", "");
            return Regex.Replace(source, @"\s+", "");
        }

        [Test]
        public void RoundOnlyTheBoundaryOnEligibleGround()
        {
            var g = Ground();
            Assert.AreEqual(0, MapBlob.Floor);
            Assert.AreEqual(3, (int)RegionId.Plague);
            Assert.AreEqual(1, Regex.Matches(g, @"SAMPLE_TEXTURE2D_LOD\(_Reeds,").Count);
            int start = g.IndexOf("floatpoolCover=");
            int end = g.IndexOf("floatflow=smoothstep(", start);
            Assert.That(start, Is.GreaterThan(0));
            Assert.That(end, Is.GreaterThan(start));
            var border = g.Substring(start, end - start);
            StringAssert.Contains("cell.r+cell.g+abs(cell.b-3.)", border,
                "The new wash must reject terrain, obstacles and other regions.");
            StringAssert.Contains("softEdge=4.*reeds.b*(1.-reeds.b)", border);
            StringAssert.Contains("poolCover+=edgeBias*softEdge*openBank;", border,
                "No displacement at either end of the bilinear ramp.");
            StringAssert.DoesNotContain("SAMPLE_TEXTURE", border);
            StringAssert.DoesNotContain("_RhInkClock", border);
            StringAssert.Contains("wetSurface=saturate(a.b*flow*wetMask)", g);
        }

        [Test]
        public void TheWashEasesBothCornerDirectionsWithoutErasingTheCentre()
        {
            var source = Ground();
            var match = Regex.Match(source,
                @"floatedgeBias=clamp\(([\d.]+)\*\(reeds\.r-poolCover\)\+([\d.]+)\*bankBrush,-([\d.]+),([\d.]+)\);");
            Assert.True(match.Success, "Corner relief requires a bounded contribution from the softer public mask.");
            float Read(int group) => float.Parse(match.Groups[group].Value, CultureInfo.InvariantCulture);
            float amount = Read(1), grain = Read(2), limit = Read(3);
            Assert.AreEqual(limit, Read(4));
            Assert.That(limit, Is.InRange(.04f, .15f));
            Assert.That(grain, Is.InRange(0f, 1f));
            StringAssert.Contains("floatopenBank=saturate(1.-(cell.r+cell.g+abs(cell.b-3.)));", source);
            float Cover(float soft, float exact, float brush, float open = 1f)
            {
                float pigment = Mathf.Lerp(soft, exact, .80f);
                float edge = Mathf.Clamp(amount * (soft - pigment) + grain * brush, -limit, limit);
                return pigment + edge * (4f * exact * (1f - exact)) * open;
            }

            Assert.Less(Cover(.28f, .5f, 0f), .406f);
            Assert.Greater(Cover(.72f, .5f, 0f), .594f);
            for (int s = 0; s <= 20; s++)
            for (int g = -1; g <= 1; g++)
            {
                float wash = s * .05f;
                float last = -1;
                for (int e = 0; e <= 100; e++)
                {
                    float exact = e * .01f, basis = Mathf.Lerp(wash, exact, .80f);
                    float next = Cover(wash, exact, .1f * g);
                    if (e == 0 || e == 100) Assert.AreEqual(basis, next);
                    Assert.AreEqual(basis, Cover(wash, exact, .1f * g, 0));
                    Assert.LessOrEqual(Mathf.Abs(next - basis), limit + .00001f);
                    Assert.GreaterOrEqual(next + .00001f, last, "A moving eye must not meet a second bank.");
                    last = next;
                }
            }
        }
    }
}
