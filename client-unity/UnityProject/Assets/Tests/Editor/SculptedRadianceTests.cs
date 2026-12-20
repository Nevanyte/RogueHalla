using System;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedRadianceTests
    {
        [TestCase("Relief/Landscape")]
        [TestCase("Relief/Stone")]
        [TestCase("Sculpture/Figure")]
        public void FloorRockAndActorAllCompileForTheWeb(string receiver)
        {
            var shader = Resources.Load<Shader>(receiver);
            Assert.IsNotNull(shader);
            var compile = typeof(RegionShaderWebCompileEditModeTests).GetMethod("FragmentErrorsOnWeb",
                BindingFlags.NonPublic | BindingFlags.Static);
            var errors = (string[])compile.Invoke(null, new object[] { shader, Array.Empty<string>() });
            Assert.IsEmpty(errors, string.Join("\n", errors));
        }

        [Test]
        public void HeightAndFacingCannotRestoreLightOutsideTheSphere()
        {
            string file = Path.Combine(Application.dataPath, "Resources", "Relief", "SculptedLight.hlsl");
            string kernel = Regex.Replace(File.ReadAllText(file), @"\s", "");
            int begin = kernel.IndexOf("voidSculptedLights(", StringComparison.Ordinal);
            int cut = kernel.IndexOf("if(radial>=1.)continue", begin, StringComparison.Ordinal);
            int occlusion = kernel.IndexOf("SAMPLE_TEXTURE2D_LOD(_RhShadowAtlas", begin, StringComparison.Ordinal);
            Assert.Greater(cut, begin);
            Assert.Greater(occlusion, cut);
            Assert.That(kernel, Does.Contain("dot(n,l)"));
            Assert.That(kernel, Does.Contain("smoothstep(0.,.22,facing)"));
            Assert.AreEqual(1, Regex.Matches(kernel, @"SAMPLE_TEXTURE2D_LOD\(_RhShadowAtlas").Count);
        }
    }
}
