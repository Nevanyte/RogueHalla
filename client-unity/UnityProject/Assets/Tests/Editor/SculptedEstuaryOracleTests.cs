using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedEstuaryOracleTests
    {
        // Exercise the actual height ramps from the molten paint, including
        // a common named ramp when both steering terms have the same start.
        static float[] HeightRamp(string term)
        {
            string code = File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Relief/LiquidPigment.hlsl"));
            code = Regex.Replace(Regex.Replace(code, @"//[^\n]*|/\*[\s\S]*?\*/", ""), @"\s+", "");
            string rhs = Regex.Match(code, @"float" + term + @"=([^;]+);").Groups[1].Value;
            const string curve = @"smoothstep\(([0-9.]+),([0-9.]+),descent\)";
            var ramp = Regex.Match(rhs, curve);
            if (!ramp.Success)
            {
                string variable = Regex.Match(rhs, @"\*(\w+)$").Groups[1].Value;
                Assert.That(variable, Is.Not.Empty, term);
                ramp = Regex.Match(code, @"float" + variable + "=" + curve + ";");
            }
            Assert.That(ramp.Success, Is.True, term);
            return new[] { float.Parse(ramp.Groups[1].Value, CultureInfo.InvariantCulture),
                           float.Parse(ramp.Groups[2].Value, CultureInfo.InvariantCulture) };
        }

        [TestCase("fall")]
        [TestCase("sloped")]
        public void DoNotTurnASecondCopyOfTheCrustInsideTheTransparentEdge(string term)
        {
            var bounds = HeightRamp(term);
            Assert.That(bounds[0], Is.GreaterThanOrEqualTo(.52f), term + " changes the flow under the lip");
            Assert.That(bounds[1], Is.LessThanOrEqualTo(1.8f), "the steep face needs its own bearing");
            Assert.That(bounds[1] - bounds[0], Is.GreaterThanOrEqualTo(.78f), "the brush should not shear");
        }

        [Test]
        public void OpposingCurrentAndCrossCurrentKeepTheirCourseAtGrade()
        {
            float Blend(float[] bounds, float h)
            {
                float t = Mathf.Clamp01((h - bounds[0]) / (bounds[1] - bounds[0]));
                return t * t * (3f - 2f * t);
            }
            var turn = HeightRamp("fall");
            var brake = HeightRamp("sloped");
            foreach (var down in new[] { Vector2.right, Vector2.up, Vector2.left, Vector2.down })
            foreach (var stream in new[] { -down, Vector2.Perpendicular(down), down * .61f })
            foreach (float h in new[] { .08f, .22f, .42f, .52f, 1.8f })
            {
                var v = stream - down * Mathf.Min(0f, Vector2.Dot(stream, down)) * Blend(brake, h);
                v = Vector2.Lerp(v, .96f * down, Blend(turn, h));
                Assert.That((v - (h <= .52f ? stream : .96f * down)).magnitude, Is.LessThan(.0001f));
            }
        }
    }
}
