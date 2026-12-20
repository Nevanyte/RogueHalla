using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedReflectionOracleTests
    {
        static string Relief(string file)
        {
            var path = Path.Combine(Application.dataPath, "Resources", "Relief", file);
            string content = Regex.Replace(File.ReadAllText(path), @"//[^\r\n]*|/\*[\s\S]*?\*/", "");
            return Regex.Replace(content, @"\s+", " ");
        }

        [Test]
        public void WaterCatchesTheDirectionalSunUnderTheSameShadowMask()
        {
            var shader = Relief("Landscape.shader");
            int fn = shader.IndexOf("float3 WaterSunReflection(", System.StringComparison.Ordinal);
            Assert.GreaterOrEqual(fn, 0, "Ripples should reflect the regional sun as their normal turns.");
            string reflection = shader.Substring(fn, shader.IndexOf("float4 Wash(", System.StringComparison.Ordinal) - fn);
            StringAssert.Contains("_RhSunCol", reflection);
            var body = Regex.Replace(shader.Substring(shader.LastIndexOf("SculptedApply(", System.StringComparison.Ordinal)), @"\s+", "");
            StringAssert.Contains("WaterSunReflection(sn,a,b.rg,total)", body);
            StringAssert.Contains("_RhSwitch.x", body);
            StringAssert.Contains("_RhInkClock.z", body);
            StringAssert.Contains("1.-saturate(shadow)", body);
        }
    }
}
