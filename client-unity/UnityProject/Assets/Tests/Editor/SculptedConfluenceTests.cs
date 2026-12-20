using System.IO;
using System.Text.RegularExpressions;
using System.Globalization;
using NUnit.Framework;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedConfluenceTests
    {
        [Test]
        public void FinerCracksTravelAtTheSameWorldSpeed()
        {
            string src = File.ReadAllText(Path.Combine(Application.dataPath,
                "Resources/Relief/LiquidPigment.hlsl"));
            float Read(string pattern)
            {
                var found = Regex.Match(src, pattern);
                Assert.True(found.Success, pattern);
                return float.Parse(found.Groups[1].Value, CultureInfo.InvariantCulture);
            }
            float scale = Read(@"uv\s*=\s*run\s*\*\s*([0-9.]+)");
            float travel = Read(@"DriftingWash\(1\.,\s*run,\s*uv,\s*speed\s*\*\s*([0-9.]+)");
            Assert.Greater(scale, .12f);
            Assert.AreEqual(.154f / .112f, travel / scale, .005f);
        }

        [TestCase(0)]
        [TestCase(90)]
        [TestCase(180)]
        [TestCase(270)]
        public void TheMapBearingSurvivesCameraPitch(int degrees)
        {
            float squash = ArenaView.GroundSquash;
            var pitch = Quaternion.AngleAxis(Mathf.Asin(squash) * Mathf.Rad2Deg, Vector3.right);
            var direction = Quaternion.Euler(0, -degrees, 0) * Vector3.forward;
            var transformed = pitch * direction;
            float south = Vector3.Dot(transformed, new Vector3(0, -squash, Mathf.Sqrt(1 - squash * squash)));
            Assert.AreEqual(direction.z, south, .0001f);
            Assert.AreEqual(direction.x, transformed.x, .0001f);
        }
    }
}
