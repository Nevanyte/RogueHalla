using NUnit.Framework;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedLampsOracleTests
    {
        [Test]
        public void APointLightProjectsAVisibleCornerAwayFromItsSource()
        {
            var type = typeof(LightShadowAtlas).Assembly.GetType("Roguehalla.Client.LampInk");
            Assert.NotNull(type, "Only static walls currently interrupt a point light.");
            var ray = type.GetMethod("FloorRay", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.IsNotNull(ray);
            var lamp = new Vector4(44, 36, 2, 6);
            var a = new Vector2(1.5f, -.35f);
            var footprint = (Vector2)ray.Invoke(null, new object[] { a, 0f, lamp });
            var hip = (Vector2)ray.Invoke(null, new object[] { a, 1f, lamp });
            Assert.Less(Vector2.Distance(a, footprint), .0001f);
            Assert.Less(Vector2.Distance(a * 2, hip), .0001f);
            var path = Path.Combine(Application.dataPath, "Resources", "Relief", "SculptedLight.hlsl");
            var source = Regex.Replace(File.ReadAllText(path), @"\s", "");
            Assert.AreEqual(1, Regex.Matches(source, @"SAMPLE_TEXTURE2D_LOD\(_RhShadowAtlas").Count);
            StringAssert.Contains("_RhLampInk", source);
        }
    }
}
