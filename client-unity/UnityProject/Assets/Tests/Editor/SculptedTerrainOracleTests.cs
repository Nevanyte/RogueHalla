using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    /// <summary>Snow lifts from the new wind lip and vent vapour starts in the low broken crust.</summary>
    public sealed class SculptedTerrainOracleTests
    {
        [TestCase("Prop/frost.drift", "SnowSkim", -.36f, .638f, .05f)]
        [TestCase("Prop/fire.vent", "VentBreath", -.07f, .17f, -.09f)]
        public void TheFlowStartsOnItsRepaintedParent(string key, string kind, float x, float y, float z)
        {
            const BindingFlags fields = BindingFlags.NonPublic | BindingFlags.Instance;
            var table = typeof(RegionRelief).GetMethod("AmbienceSpecs", BindingFlags.Static | BindingFlags.NonPublic);
            int count = 0;
            foreach (object entry in (IEnumerable)table.Invoke(null, null))
            {
                object Read(string id) => entry.GetType().GetField(id, fields).GetValue(entry);
                if ((string)Read("Parent") != key) continue;
                count++;
                Assert.AreEqual(kind, Read("Kind"));
                Assert.AreEqual(3, ((string[])Read("Keys")).Length);
                Assert.IsEmpty((int[])Read("Mask"));
                var at = (Vector3)Read("Origin");
                Assert.Less(Vector3.Distance(at, new Vector3(x, y, z)), .025f, "Keep the stroke close to its measured surface.");
            }
            Assert.AreEqual(1, count);
        }
    }
}
