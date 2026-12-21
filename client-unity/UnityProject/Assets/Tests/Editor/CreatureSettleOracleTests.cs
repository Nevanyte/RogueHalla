using NUnit.Framework;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class CreatureSettleOracleTests
    {
        [TestCase("MagmaBrute", 3, 42f)]
        [TestCase("IceGolem", 5, 38f)]
        public void AttackReturnHasNoSingleFrameArmSnap(string figure, int firstArm, float limit)
        {
            var rig = new FieldRig(Resources.Load<TextAsset>("Sculpture/" + figure).bytes);
            var root = new GameObject("Recovery witness");
            try
            {
                rig.Create(root.transform, null, out var joints);
                foreach (string key in new[] { "AttackFirst", "AttackSecond", "AttackThird" })
                {
                    var clip = rig.Find(key);
                    rig.Sample(clip, 15f / 30, joints);
                    var last = new[] { joints[firstArm].localRotation, joints[firstArm + 1].localRotation };
                    float peak = 0;
                    for (int f = 16; f <= 24; f++)
                    {
                        rig.Sample(clip, f / 30f, joints);
                        for (int side = 0; side < 2; side++)
                        {
                            var q = joints[firstArm + side].localRotation;
                            peak = Mathf.Max(peak, Quaternion.Angle(last[side], q));
                            last[side] = q;
                        }
                    }
                    TestContext.WriteLine($"{figure} {key} peak={peak:F2} degrees");
                    Assert.Less(peak, limit, "Both arms should return over several keys.");
                }
            }
            finally { Object.DestroyImmediate(root); Object.DestroyImmediate(rig.mesh); }
        }
    }
}
