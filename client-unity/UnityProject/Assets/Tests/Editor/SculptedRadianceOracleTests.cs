using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedRadianceOracleTests
    {
        static string Relief(string file)
        {
            var path = Path.Combine(Application.dataPath, "Resources", "Relief", file);
            string content = Regex.Replace(File.ReadAllText(path), @"//[^\r\n]*|/\*[\s\S]*?\*/", "");
            return Regex.Replace(content, @"\s+", " ");
        }

        [Test]
        public void TheShadowOfAStillLampShadeDoesNotTurnWithTheInkClock()
        {
            var source = Relief("SculptedLight.hlsl");
            var body = Regex.Match(source, @"\bLampPattern\s*\([^\)]*\)\s*\{([^}]*)\}");
            Assert.IsTrue(body.Success);
            Assert.IsFalse(Regex.IsMatch(body.Groups[1].Value, @"\b(_RhInkClock|_Time)\b"),
                "Source flicker cannot turn a fixed grate.");
        }

        [Test]
        public void TheLightRangeAccountsForHeightBeforeVisitingTheShadowAtlas()
        {
            var source = Relief("SculptedLight.hlsl");
            string begin = @"\bSculptedLights\s*\(";
            int from = Regex.Match(source, begin).Index;
            int to = source.IndexOf("SAMPLE_TEXTURE2D_LOD(_RhShadowAtlas", from, System.StringComparison.Ordinal);
            Assert.Greater(to, from);
            var kernel = source.Substring(from, to - from);
            Assert.IsTrue(Regex.IsMatch(kernel, @"lp\.z\s*-\s*p\.z"),
                "The floor and a raised rock cannot receive the same falloff.");
            Assert.IsTrue(Regex.IsMatch(kernel, @"\bdot\s*\(\s*ray\s*,\s*ray\s*\)"));
        }
    }
}
