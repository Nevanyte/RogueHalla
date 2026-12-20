using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    /// <summary>The two painted layers sample the same current where the spill rejoins the floor.</summary>
    public sealed class SculptedViscosityOracleTests
    {
        [Test]
        public void CurrentAddressUsesProjectedFloorAtTheLip()
        {
            string path = Path.Combine(Application.dataPath, "Resources/Relief/LiquidPigment.hlsl");
            string shader = File.ReadAllText(path);
            StringAssert.Contains("float2 flowAt = lerp(run, tile, smoothstep(.42, 1.60, descent));", shader);
            StringAssert.Contains("float4 current = LiquidCurrent(flowAt);", shader);
        }

        [Test]
        public void LipAddressMatchesTheFloorAndRestoresTheCourseAboveTheJoin()
        {
            var tile = new Vector2(108.5f, 34.5f);
            const float k = .6257795f / .78f;
            foreach (float h in new[] { 0f, .20f, .42f, .52f, 1.60f, 6f })
            {
                var run = tile - new Vector2(0f, k * h);
                float u = Mathf.Clamp01((h - .42f) / (1.60f - .42f));
                var at = Vector2.Lerp(run, tile, u * u * (3f - 2f * u));
                if (h <= .42f) Assert.That(Vector2.Distance(at, run), Is.LessThan(.00001f));
                if (h >= 1.60f) Assert.That(Vector2.Distance(at, tile), Is.LessThan(.00001f));
            }
        }
    }
}
