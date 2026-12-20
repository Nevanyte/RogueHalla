using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class FittingPigmentTests
    {
        static Color Pigment(int role, string tool)
        {
            var method = typeof(WeaponPose).Assembly.GetType("Roguehalla.Client.SculptedActor").GetMethod("FittingPigment",
                BindingFlags.Static | BindingFlags.NonPublic);
            Assert.That(method, Is.Not.Null);
            return (Color)method.Invoke(null, new object[] { role, tool });
        }

        [Test]
        public void EachRoleHasDistinctToolAccents()
        {
            foreach (int role in new[] { 0, 1, 2, 3, 4 })
            {
                var sword = Pigment(role, "Sword");
                foreach (string tool in new[] { "Sword", "Bow", "Wand", "Shield", "Axe" })
                {
                    var colour = Pigment(role, tool);
                    Assert.That(colour.a, Is.GreaterThan(0));
                    if (tool != "Sword") Assert.That(colour, Is.Not.EqualTo(sword));
                }
            }
        }

        [TestCase(-1, "Sword")]
        [TestCase(5, "Bow")]
        [TestCase(0, "Fists")]
        [TestCase(0, null)]
        public void MissingFittingsStayUnpainted(int role, string tool)
        {
            Assert.That(Pigment(role, tool).a, Is.Zero);
        }
    }
}
