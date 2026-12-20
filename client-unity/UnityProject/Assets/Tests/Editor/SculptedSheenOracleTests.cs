using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedSheenOracleTests
    {
        static string Reflection()
        {
            string file = Path.Combine(Application.dataPath, "Resources/Relief/SculptedLight.hlsl");
            string code = Regex.Replace(Regex.Replace(File.ReadAllText(file), @"//[^\n]*|/\*[\s\S]*?\*/", ""), @"\s+", "");
            int start = code.IndexOf("if(gloss>.01&&_RhLG.x>.5)");
            int end = code.IndexOf("float3SculptedApply");
            Assert.That(start, Is.GreaterThan(0));
            Assert.That(end, Is.GreaterThan(start));
            return code.Substring(start, end - start);
        }

        [Test]
        public void WetnessChangesTheAngularShapeBeforeScalingIntensity()
        {
            string code = Reflection();
            int term = code.IndexOf("spec+=");
            Assert.That(term, Is.GreaterThan(0));
            Assert.IsTrue(Regex.IsMatch(code.Substring(code.IndexOf('{'), term - code.IndexOf('{')),
                @"smoothstep\([^,]+,[^,]+,gloss\)"), "wet and dry highlights still share one exponent");
        }

        [Test]
        public void ABackFacingPlaneDoesNotCatchTheLight()
        {
            string code = Reflection();
            StringAssert.Contains("dot(n,viewDir)", code);
            Assert.IsTrue(Regex.IsMatch(code, @"spec\+=energy\*[^;]*visible[^;]*facing\)"));
        }

        [Test]
        public void SpecularRemainsInsideTheExistingQualityGateWithoutExtraSamples()
        {
            string code = Reflection();
            StringAssert.Contains("spec+=energy*", code);
            StringAssert.DoesNotContain("SAMPLE_", code);
            StringAssert.DoesNotContain("for(", code);
        }
    }
}
