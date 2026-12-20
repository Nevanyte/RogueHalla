using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedMarshOracleTests
    {
        static string Relief(string file)
        {
            var path = Path.Combine(Application.dataPath, "Resources", "Relief", file);
            string content = Regex.Replace(File.ReadAllText(path), @"//[^\r\n]*|/\*[\s\S]*?\*/", "");
            return Regex.Replace(content, @"\s+", " ");
        }

        [TestCase("Landscape.shader")]
        [TestCase("WaterWash.hlsl")]
        public void QuietWaterDoesNotStampAFootfallFromTheBackwaterSheet(string file)
        {
            // The fifth index has painted circular ripples. A repeated
            // sample there looks like a contact even with no actor present.
            var stamp = new Regex(@"\b(?:Ink|Layer|DriftingWash)\s*\(\s*5(?:\.0*)?[fF]?\s*,");
            Assert.Zero(stamp.Matches(Relief(file)).Count, "Keep moving ripples local to the pressure field.");
        }
    }
}
