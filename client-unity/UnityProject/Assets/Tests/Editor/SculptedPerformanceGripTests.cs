using NUnit.Framework;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    /// <summary>Sample the client's actual quaternion interpolation between the original pose keys.</summary>
    public sealed partial class SculptedPerformanceTests
    {
        [TestCase(FactionId.Fire, 27, 2)]
        [TestCase(FactionId.Sentenced, 18, 3)]
        [TestCase(FactionId.Plague, 18, 3)]
        [TestCase(FactionId.Frost, 18, 0)]
        [TestCase(FactionId.Holy, 18, 0)]
        public void WeaponAndSupportingHandDoNotSpinBetweenKeys(FactionId role, int expected, int braced)
        {
            _role = role;
            Frame(.05f);
            var actor = Hero;
            const int subdivisions = 8;
            int count = 0, supported = 0;
            float largest = 0, maxError = 0, maxKeyError = 0;
            foreach (var clip in actor.motion)
            {
                if (string.IsNullOrEmpty(clip.arm) || !clip.name.StartsWith(clip.arm, System.StringComparison.Ordinal))
                    continue;
                if (clip.arm is not ("Sword" or "Shield" or "Wand" or "Bow" or "Fists" or "Axe")) continue;
                var main = clip.arm is "Bow" or "Shield" ? actor.left : actor.right;
                bool two = clip.arm == "Axe" &&
                    (role == FactionId.Sentenced || role == FactionId.Plague ||
                    role == FactionId.Fire && clip.name != "AxeSecond");
                count++;
                if (two) supported++;
                Quaternion previous = default;
                for (int i = 0; i <= clip.n * subdivisions; ++i)
                {
                    actor.Show(clip, i / (30f * subdivisions));
                    var next = main.rotation;
                    if (i > 0) largest = Mathf.Max(largest, Quaternion.Angle(previous, next));
                    previous = next;
                    if (!two || Mathf.Abs(i - clip.mark * subdivisions) > 4 * subdivisions) continue;
                    var grip = main.InverseTransformPoint(actor.left.position);
                    Assert.That(grip.y, Is.InRange(-.21f, -.08f), clip.name);
                    float error = new Vector2(grip.x, grip.z).magnitude;
                    maxError = Mathf.Max(maxError, error);
                    if (i % subdivisions == 0) maxKeyError = Mathf.Max(maxKeyError, error);
                }
            }
            Assert.AreEqual(expected, count);
            Assert.AreEqual(braced, supported);
            Assert.Less(largest, 12f, "Excessive joint rotation during a single 240 Hz sample");
            Assert.Less(maxError, .006f, "Interpolated palm moved off the shaft");
            Assert.Less(maxKeyError, .00001f, "A support socket left the haft at an authored key");
        }
    }
}
