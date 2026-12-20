using NUnit.Framework;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedCurrentsOracleTests
    {
        [TestCase("Landscape")]
        [TestCase("Stone")]
        public void TheCraterAndTheRiverAcceptTheSameMapCurrent(string surface)
        {
            var shader = Resources.Load<Shader>("Relief/" + surface);
            Assert.IsTrue(shader);
            Assert.That(shader.FindPropertyIndex("_RhLiquidFlow"), Is.GreaterThanOrEqualTo(0),
                "The raised crust and the floor both need the same current coordinates.");
            Assert.That(shader.FindPropertyIndex("_RhLiquidInvSize"), Is.GreaterThanOrEqualTo(0));
        }
    }
}

