using System;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedCompanyOracleTests
    {
        [Test]
        public void FrostbowSentryLetsGoOfTheNockedArrowAtTheReleaseMark()
        {
            var rig = new FieldRig(Resources.Load<TextAsset>("Sculpture/FrostbowSentry").bytes);
            var body = new GameObject("Sentry release");
            try
            {
                rig.Create(body.transform, null, out var bones);
                int arrow = Array.IndexOf(rig.info.nodes, "Frost arrow");
                Assert.GreaterOrEqual(arrow, 0);
                var strike = rig.Find("AttackFirst");
                Assert.AreEqual(14, rig.info.releaseFrame);
                rig.Sample(strike, (rig.info.releaseFrame - 1) / 30f, bones);
                Assert.Greater(bones[arrow].localScale.magnitude, 1f, "Keep the arrow through the draw");
                rig.Sample(strike, rig.info.releaseFrame / 30f, bones);
                Assert.Less(bones[arrow].localScale.magnitude, .002f,
                    "The shot left the bow, yet a second arrow is still on the string");
            }
            finally
            {
                Object.DestroyImmediate(body);
                Object.DestroyImmediate(rig.mesh);
            }
        }
    }
}
