using System;
using System.Reflection;
using NUnit.Framework;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedPawsOracleTests
    {
        [TestCase("CinderHound", "Paw", 4)]
        [TestCase("RimeStalker", "Paw", 4)]
        [TestCase("Wyrmling", "Claw", 4)]
        [TestCase("PoxBehemoth", "Pad", 4)]
        [TestCase("RatOgre", "Claw", 2)]
        [TestCase("Archon", "Plate", 2)]
        [TestCase("Acolyte", "Sandal", 2)]
        public void ASteppingCreatureHasTheCorrectSoles(string id, string kind, int count)
        {
            var source = typeof(BrushFighter).Assembly.GetType("Roguehalla.Client.PawProfiles");
            Assert.IsNotNull(source, "The public creature has no fitted sole profile.");
            var method = source.GetMethod("Get", BindingFlags.Static | BindingFlags.NonPublic);
            var profile = method.Invoke(null, new object[] { id });
            Assert.IsNotNull(profile);
            var t = profile.GetType();
            const BindingFlags members = BindingFlags.NonPublic | BindingFlags.Instance;
            Assert.AreEqual(kind, t.GetField("shape", members).GetValue(profile).ToString());
            Assert.AreEqual(count, ((Array)t.GetField("limbs", members).GetValue(profile)).Length);
        }
    }
}
