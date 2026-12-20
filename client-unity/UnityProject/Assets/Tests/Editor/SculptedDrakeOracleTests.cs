using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedDrakeOracleTests
    {
        [Test]
        public void EveryDrakeClawCanPlantAndLiftInEveryAuthoredDirection()
        {
            var bank = Resources.Load<TextAsset>("Sculpture/AshDrake");
            var rig = new FieldRig(bank.bytes);
            try
            {
                var type = typeof(FieldRig).Assembly.GetType("Roguehalla.Client.CreatureTravel", true);
                var travel = type.GetMethod("Load", BindingFlags.NonPublic | BindingFlags.Static)
                    .Invoke(null, new object[] { rig.info });
                Assert.NotNull(travel);
                Assert.AreEqual(4, rig.info.soles.Length);
                var band = type.GetMethod("SoleBand", BindingFlags.Instance | BindingFlags.NonPublic);
                for (int leg = 0; leg < 4; leg++)
                {
                    object[] args = { leg, 0f, 0f };
                    Assert.True((bool)band.Invoke(travel, args), "A hovering claw cannot leave a mark. Leg " + leg);
                    Assert.That((float)args[1], Is.InRange(.001f, .03f));
                    Assert.That((float)args[2], Is.GreaterThan((float)args[1] + .01f));
                }
            }
            finally { Object.DestroyImmediate(rig.mesh); }
        }
    }
}
