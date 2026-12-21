using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class TurningTractionEditModeTests
    {
        [TestCase("FrostbowSentry")]
        [TestCase("Penitent")]
        public void ReversalKeepsTheVisibleSoleWithinAContinuousTravelEnvelope(string name)
        {
            var bank = Resources.Load<TextAsset>("Sculpture/" + name);
            Assert.NotNull(bank);
            var rig = new FieldRig(bank.bytes);
            var root = new GameObject("Turn traction");
            try
            {
                var type = typeof(FieldRig).Assembly.GetType("Roguehalla.Client.SculptedActor", true);
                var actor = System.Activator.CreateInstance(type, new object[] { root.transform, name, null, rig, null, null });
                const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Instance;
                var joints = (Transform[])type.GetField("_joints", flags).GetValue(actor);
                var present = type.GetMethod("Present");
                var hands = System.Activator.CreateInstance(present.GetParameters()[12].ParameterType);
                var prior = new Vector3[rig.info.soles.Length];
                float peak = 0;
                for (int frame = 0; frame < 100; frame++)
                {
                    float distance = frame < 50 ? frame : 100 - frame;
                    root.transform.position = Vector3.right * (distance * 2.86f / 60);
                    present.Invoke(actor, new object[] { frame / 60f, 0f, null, false, false, false,
                        0, 1f, 1f, Color.white, 0f, 0f, hands });
                    for (int i = 0; i < prior.Length; i++)
                    {
                        var chain = rig.info.soles[i].joints;
                        var p = joints[chain[chain.Length - 1]].position;
                        if (frame > 0) peak = Mathf.Max(peak, Vector3.Distance(prior[i], p));
                        prior[i] = p;
                    }
                }
                Assert.That(prior.Length, Is.GreaterThan(0));
                Assert.That(peak, Is.LessThan(.35f), "Largest ankle jump during reversal " + peak);
            }
            finally
            {
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(rig.mesh);
            }
        }
    }
}
