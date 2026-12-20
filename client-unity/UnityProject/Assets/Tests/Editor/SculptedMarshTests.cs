using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedMarshTests
    {
        [Test]
        public void StrokesAndCurrentsShareThePublicWetField()
        {
            string where = Path.Combine(Application.dataPath, "Resources", "Relief");
            string Read(string file) => Regex.Replace(File.ReadAllText(Path.Combine(where, file)),
                @"//[^\r\n]*|/\*[\s\S]*?\*/", "");
            var terrain = Read("Landscape.shader");
            var liquid = Read("WaterWash.hlsl");
            Assert.AreEqual(2, Regex.Matches(terrain, @"\bMarshBed\s*\(").Count);
            Assert.AreEqual(2, Regex.Matches(terrain, @"\bWakeSample\s*\(").Count);
            Assert.AreEqual(2, Regex.Matches(terrain, @"\bWaterWash\s*\(").Count);
            var bed = liquid.Substring(liquid.IndexOf("float3 MarshBed", System.StringComparison.Ordinal));
            Assert.IsFalse(Regex.IsMatch(bed, @"\b(?:SAMPLE_TEXTURE\w+|TEXTURE\w+|Ink|Layer)\s*\("));
            Assert.That(liquid, Does.Contain("_RhWakeRect"));
            Assert.That(liquid, Does.Contain("_RhInkClock"));
        }

        // Follow a moving paper patch across both phase changes. One
        // wash is invisible as its offset restarts and the other takes over.
        static float Glaze(float t)
        {
            float a = Mathf.Repeat(t, 1);
            float b = Mathf.Repeat(a + .5f, 1);
            float blend = Mathf.SmoothStep(0, 1, Mathf.Abs(2 * a - 1));
            float Pigment(float f) => Mathf.Sin(1.71f - 2.2f * (f - .5f));
            return Mathf.Lerp(Pigment(a), Pigment(b), blend);
        }

        [TestCase(.5f)]
        [TestCase(1f)]
        public void NeitherAdvectedWashFlashesWhenItsPeriodRestarts(float t)
        {
            Assert.AreEqual(Glaze(t - .0001f), Glaze(t + .0001f), .001f);
        }
    }
}
