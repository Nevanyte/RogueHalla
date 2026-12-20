using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedConfluenceOracleTests
    {
        static string Shader(string name)
        {
            string src = File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Relief", name));
            return Regex.Replace(Regex.Replace(src, @"//[^\r\n]*|/\*[\s\S]*?\*/", ""), @"\s+", "");
        }

        [Test]
        public void TheChannelDoesNotChangeDirectionAtEveryRockFace()
        {
            var stone = Shader("Stone.shader");
            int start = stone.IndexOf("float3axis=SculptedNormal(TransformObjectToWorldDir(");
            int end = stone.IndexOf("LavaPigment(i.model.xz");
            Assert.GreaterOrEqual(start, 0);
            Assert.Greater(end, start);
            StringAssert.DoesNotContain("SculptedNormal(normal)", stone.Substring(start, end - start),
                "Two adjacent facets need the same velocity at the same point on the channel.");
        }

        [Test]
        public void NoExtraFloorDyeBetweenTheLastFaceAndTheRiver()
        {
            var ground = Shader("Landscape.shader");
            int start = ground.IndexOf("river=LavaPigment(");
            int end = ground.IndexOf("col=lerp(col,river,");
            Assert.GreaterOrEqual(start, 0);
            Assert.Greater(end, start);
            StringAssert.DoesNotContain("river+=", ground.Substring(start, end - start),
                "The ground adds a second tint only on the low side of the join.");
        }
    }
}
