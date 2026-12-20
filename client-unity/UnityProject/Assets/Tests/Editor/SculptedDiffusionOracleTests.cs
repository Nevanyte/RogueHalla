using System;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedDiffusionOracleTests
    {
        static string Pattern()
        {
            string file = Path.Combine(Application.dataPath, "Resources/Relief/SculptedLight.hlsl");
            string source = Regex.Replace(File.ReadAllText(file), @"//[^\n]*|/\*[\s\S]*?\*/", "");
            int start = source.IndexOf("float LampPattern", StringComparison.Ordinal);
            int end = source.IndexOf("void SculptedLights", StringComparison.Ordinal);
            Assert.That(start, Is.GreaterThan(0));
            Assert.That(end, Is.GreaterThan(start));
            return Regex.Replace(source.Substring(start, end - start), @"\s+", "");
        }

        [Test]
        public void AStationaryShadeCannotReadAsALargeFloorSigil()
        {
            string pattern = Pattern();
            Assert.That(pattern, Does.Not.Contain("SAMPLE_TEXTURE"));
            Assert.That(pattern, Does.Not.Contain("_RhInkClock"));
            Assert.That(pattern, Does.Contain("d2=dot(ray,ray)"));
            Assert.That(pattern, Does.Contain("code<1.5?cage:"),
                "Use a finite-source cage projection instead of fixed angular contrast across the lamp.");
            Assert.That(pattern, Does.Contain("code<2.5?.92+.18*leaf:.79+.23*smoothstep(.15,.44,glass)"));
        }

        [Test]
        public void TheAngularMeanSurvivesWhileDistantSlatsLoseContrast()
        {
            string pattern = Pattern();
            var m = Regex.Match(pattern, @"cage=lerp\(([0-9.]+),\.69\+\.42\*grate,rcp\(1\.\+([0-9.]+)\*d2\)\)");
            Assert.IsTrue(m.Success, "The shielded lamp needs a radial envelope on its existing grate.");
            double mean = double.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
            double spread = double.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture);
            Assert.That(spread, Is.GreaterThan(0));
            double Response(double r) => 1 / (1 + spread * r * r);
            Assert.That(Response(.35), Is.GreaterThan(.55), "retain local cage detail");
            Assert.That(Response(1.5), Is.LessThan(.25), "soften distant spokes");
            double sum = 0;
            const int n = 4096;
            for (int i = 0; i < n; i++)
            {
                double t = Math.Min(1, Math.Max(0, (Math.Abs(Math.Sin(8 * Math.PI * i / n)) - .07) / .47));
                sum += .69 + .42 * t * t * (3 - 2 * t);
            }
            Assert.AreEqual(sum / n, mean, .0001, "match the existing angular average");
        }
    }
}
