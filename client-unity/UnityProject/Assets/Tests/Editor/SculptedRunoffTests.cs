using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedRunoffTests
    {
        [TestCase("Landscape")]
        [TestCase("Stone")]
        public void BothProjectionsCompileForTheWeb(string key)
        {
            var shader = Resources.Load<Shader>("Relief/" + key);
            Assert.IsNotNull(shader);
            var compile = typeof(RegionShaderWebCompileEditModeTests).GetMethod("FragmentErrorsOnWeb",
                BindingFlags.NonPublic | BindingFlags.Static);
            var errors = (string[])compile.Invoke(null, new object[] { shader, Array.Empty<string>() });
            Assert.IsEmpty(errors, string.Join("\n", errors));
            Assert.That(shader.FindPropertyIndex("_RhLiquidFlow"), Is.GreaterThanOrEqualTo(0));
            Assert.That(shader.FindPropertyIndex("_Paint"), Is.GreaterThanOrEqualTo(0));
        }

        // A CPU reference for the two overlapping intervals. Test each restart at two ink sample speeds.
        static float Density(float u, float speed)
        {
            float a = Mathf.Repeat(u, 1f), b = Mathf.Repeat(u + .5f, 1f);
            float mix = Mathf.SmoothStep(0, 1, Mathf.Abs(2 * a - 1));
            return Mathf.Lerp(Mathf.Sin((a - .5f) * speed), Mathf.Sin((b - .5f) * speed), mix);
        }

        [TestCase(.085f)]
        [TestCase(.195f)]
        public void ResetsCarryTheCurrentWithoutAStep(float velocity)
        {
            const float gap = .0001f;
            for (int i = -20; i < 20; i++)
            {
                float centre = .5f * i, speed = velocity * 18f;
                float a = Density(centre - gap, speed), b = Density(centre, speed), c = Density(centre + gap, speed);
                Assert.That(c - a, Is.InRange(0, 2.1f * speed * gap));
                Assert.Less(Mathf.Abs(2 * b - a - c), .000008f);
            }
        }
    }
}
