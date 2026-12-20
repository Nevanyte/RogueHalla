using NUnit.Framework;
using Roguehalla.Net;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedCarryArtTests
    {
        static readonly WeaponId[] Tools =
        {
            WeaponId.Sword, WeaponId.Bow, WeaponId.Wand, WeaponId.Shield, WeaponId.Axe, WeaponId.Fists
        };

        [Test]
        public void FreeCarryIsPeriodicBoundedAndStillWhenStopped()
        {
            foreach (int role in new[] { 0, 1, 2, 3, 4 })
            foreach (WeaponId tool in Tools)
            {
                Assert.That(HeroCarryArt.Sample(role, tool, .4f, 0, null, -1), Is.EqualTo(Vector3.zero));
                var first = HeroCarryArt.Sample(role, tool, .25f, 3, null, -1);
                var wrapped = HeroCarryArt.Sample(role, tool, 1.25f, 3, null, -1);
                Assert.That(Vector3.Distance(first, wrapped), Is.LessThan(.0001f));
                for (int k = 0; k < 32; k++)
                {
                    var v = HeroCarryArt.Sample(role, tool, k / 32f, 5, null, -1);
                    Assert.That(Mathf.Abs(v.x), Is.LessThanOrEqualTo(8));
                    Assert.That(Mathf.Abs(v.y), Is.LessThanOrEqualTo(5));
                    Assert.That(Mathf.Abs(v.z), Is.LessThanOrEqualTo(6));
                }
            }
        }

        [Test]
        public void SwapPulseReturnsToGuardWithoutDelayingIdentity()
        {
            foreach (int role in new[] { 0, 1, 2, 3, 4 })
            foreach (WeaponId before in Tools)
            foreach (WeaponId after in Tools)
            {
                if (before == after) continue;
                var start = HeroCarryArt.Sample(role, after, 0, 0, before, 0);
                var peak = HeroCarryArt.Sample(role, after, 0, 0, before, .5f);
                var end = HeroCarryArt.Sample(role, after, 0, 0, before, 1);
                Assert.That(start.sqrMagnitude, Is.LessThan(.000001f));
                Assert.That(end.sqrMagnitude, Is.LessThan(.000001f));
                Assert.That(peak.sqrMagnitude, Is.GreaterThan(0));
            }
            Assert.That(HeroCarryArt.Sample(0, (WeaponId)255, 0, 2, null, -1), Is.EqualTo(Vector3.zero));
            Assert.That(HeroCarryArt.Sample(0, WeaponId.Axe, float.NaN, 2, null, -1), Is.EqualTo(Vector3.zero));
        }
    }
}
