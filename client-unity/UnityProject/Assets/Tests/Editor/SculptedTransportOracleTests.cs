using System.IO;
using System.Globalization;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedTransportOracleTests
    {
        static string Shader()
        {
            string file = Path.Combine(Application.dataPath, "Resources/Relief/LiquidPigment.hlsl");
            return Regex.Replace(Regex.Replace(File.ReadAllText(file), @"//[^\n]*|/\*[\s\S]*?\*/", ""), @"\s+", "");
        }

        [Test]
        public void CarryTheSameCrackAcrossTheBendAtItsPaintedWorldSpeed()
        {
            string code = Shader();
            float Read(string pattern)
            {
                var match = Regex.Match(code, pattern);
                Assert.That(match.Success, Is.True, pattern);
                return float.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture);
            }
            float window = Read(@"floatinterval=lerp\(1\.,([0-9.]+),motion\);");
            float frequency = Read(@"frac\(seconds\*\(([0-9.]+)/interval\)");
            float travel = Read(@"DriftingWash\(1\.,run,uv,speed\*([0-9.]+)");
            float scale = Read(@"uv=run\*([0-9.]+)");
            StringAssert.Contains("float2travel=(phase-.5)*interval;", code);
            foreach (string axis in new[] { "x", "y" })
                StringAssert.Contains("uv-velocity*travel." + axis, code);
            Assert.That(window / frequency, Is.InRange(4.5f, 5.5f));
            Assert.That(frequency / window * travel * window / scale, Is.EqualTo(.43175f).Within(.001f));
        }

        [Test]
        public void SurfaceCrestsMoveOutFromTheActualVent()
        {
            string code = Shader();
            StringAssert.Contains("floatreach=dot(axis,radial);", code);
            StringAssert.Contains("lerp(run.y,reach,", code);
            StringAssert.Contains("lerp(run.x,reach,", code);
            StringAssert.Contains("floatseconds=_RhInkClock.x*motion;", code);
        }

        [Test]
        public void TheLongerCycleKeepsTheExistingSamplerBudget()
        {
            string code = Shader();
            Assert.AreEqual(3, Regex.Matches(code, "SAMPLE_TEXTURE2D_ARRAY_LOD").Count);
            Assert.AreEqual(1, Regex.Matches(code, "SAMPLE_TEXTURE2D_LOD").Count);
        }
    }
}
