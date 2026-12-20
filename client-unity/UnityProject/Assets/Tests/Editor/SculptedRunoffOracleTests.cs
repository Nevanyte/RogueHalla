using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedRunoffOracleTests
    {
        static string Relief(string file)
        {
            var path = Path.Combine(Application.dataPath, "Resources", "Relief", file);
            string content = Regex.Replace(File.ReadAllText(path), @"//[^\r\n]*|/\*[\s\S]*?\*/", "");
            return Regex.Replace(content, @"\s+", " ");
        }

        [Test]
        public void ASlopingOutletPassesItsDirectionIntoTheCommonLavaFunction()
        {
            // A scalar height cannot tell two slopes at the same altitude apart.
            var liquid = Relief("LiquidPigment.hlsl");
            var signature = new Regex(@"float3\s+LavaPigment\s*\(\s*float2\s+\w+\s*,(?:\s*float\s+\w+\s*,){3}\s*float2\s+\w+\s*\)");
            Assert.IsTrue(signature.IsMatch(liquid), "The shared molten wash needs a downhill vector.");
            Assert.IsTrue(Regex.IsMatch(Relief("Stone.shader"), @"LavaPigment\s*\([^;]+,\s*\w+\.xy\s*\)\s*;"),
                "Feed a projected face direction to the wash.");
        }

        [Test]
        public void TheFissureLayerItselfDrifts()
        {
            var liquid = Relief("LiquidPigment.hlsl");
            Assert.IsTrue(Regex.IsMatch(liquid, @"DriftingWash\s*\(\s*1(?:\.0*)?\s*,"),
                "Move the actual crust pigment. Layer 3 alone is the underlying bed.");
        }
    }
}
