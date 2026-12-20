using System;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedReflectionTests
    {
        static string Terrain()
        {
            return File.ReadAllText(Path.Combine(Application.dataPath, "Resources", "Relief", "Landscape.shader"));
        }

        static Vector3 Constant(string shader, string name)
        {
            var match = Regex.Match(shader, @"const\s+float3\s+" + name + @"\s*=\s*float3\(([^)]*)\)");
            Assert.True(match.Success, name);
            var v = Array.ConvertAll(match.Groups[1].Value.Split(','),
                text => float.Parse(text.Trim(), CultureInfo.InvariantCulture));
            return new Vector3(v[0], v[1], v[2]);
        }

        [Test]
        public void ThePeakTracksTheDiffuseSunAndProjectedCamera()
        {
            string shader = Terrain();
            var sun = new Vector3(-.85f, -.577f, 1).normalized;
            var view = new Vector3(0, Mathf.Sqrt(1f - ArenaView.GroundSquash * ArenaView.GroundSquash), ArenaView.GroundSquash);
            var normal = Constant(shader, "halfDir");
            Assert.Less((Constant(shader, "lightDir") - sun).sqrMagnitude, .000001f);
            Assert.Less((Constant(shader, "viewDir") - view).sqrMagnitude, .000001f);
            Assert.Less((normal - (sun + view).normalized).sqrMagnitude, .000001f);
            Assert.Less((Vector3.Reflect(-sun, normal) - view).sqrMagnitude, .000001f);
        }

        [Test]
        public void ReflectionUsesOnlyExistingRegionAndNormalInputs()
        {
            string shader = Regex.Replace(Terrain(), @"//[^\r\n]*|/\*[\s\S]*?\*/", "");
            int from = shader.IndexOf("float3 WaterSunReflection(", StringComparison.Ordinal);
            var fn = shader.Substring(from, shader.IndexOf("float4 Wash(", StringComparison.Ordinal) - from);
            Assert.False(Regex.IsMatch(fn, @"\b(?:SAMPLE\w*|TEXTURE\w*|Ink|Layer|for|while)\s*\("));
            Assert.AreEqual(6, Regex.Matches(fn, @"\b_RhSunCol\s*\[").Count);
            Assert.That(fn, Does.Contain("dot(n,halfDir)"));
            Assert.That(fn, Does.Contain("dot(n,lightDir)"));
            Assert.That(fn, Does.Contain("dot(n,viewDir)"));
        }

        [Test]
        public void TheContactWashAndCrustBlockTheWetHighlight()
        {
            var shader = Regex.Replace(Terrain(), @"\s+", "");
            string end = shader.Substring(shader.LastIndexOf("SculptedApply(", StringComparison.Ordinal));
            Assert.That(end, Does.Contain("wetSurface>.001"));
            Assert.That(end, Does.Contain("_PracticeCourt<.5"));
            Assert.That(end, Does.Contain("1.-saturate(contact)"));
            Assert.That(end, Does.Contain("1.-saturate(heat)"));
        }
    }
}
