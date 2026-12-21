using NUnit.Framework;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class FieldPerformanceOracleTests
    {
        [TestCase("EmberImp", "Idle", 8)]
        [TestCase("CinderHound", "Idle", 4)]
        [TestCase("Wyrmling", "Idle", 4)]
        [TestCase("FrostbowSentry", "Idle", 3)]
        [TestCase("RimeStalker", "Idle", 8)]
        [TestCase("Penitent", "Idle", 3)]
        [TestCase("Zealot", "Idle", 6)]
        [TestCase("FlameCaller", "Hit", 7)]
        [TestCase("FrostWisp", "Hit", 4)]
        [TestCase("Acolyte", "Hit", 7)]
        [TestCase("SeraphShard", "Hit", 4)]
        [TestCase("Penitent", "Hit", 4)]
        [TestCase("Zealot", "Hit", 6)]
        public void ASecondaryJointMovesRelativeToItsParent(string id, string action, int part)
        {
            var body = new GameObject(id);
            var bank = new FieldRig(Resources.Load<TextAsset>("Sculpture/" + id).bytes);
            try
            {
                bank.Create(body.transform, null, out var pose);
                var clip = bank.Find(action);
                bank.Sample(clip, 0, pose);
                var rest = pose[part].localRotation;
                float excursion = 0;
                for (int k = 1; k < clip.frames - 1; k++)
                {
                    bank.Sample(clip, k / 30f, pose);
                    excursion = Mathf.Max(excursion, Quaternion.Angle(pose[part].localRotation, rest));
                }
                Assert.That(excursion, Is.InRange(3f, 32f), pose[part].name);
            }
            finally { Object.DestroyImmediate(body); Object.DestroyImmediate(bank.mesh); }
        }

        [TestCase("")]
        [TestCase("_Fire")]
        [TestCase("_Frost")]
        [TestCase("_Holy")]
        [TestCase("_Plague")]
        [TestCase("_Sentenced")]
        public void AReturnAcknowledgesThePageInsteadOfRepeatingTheOffer(string region)
        {
            var body = new GameObject("Witness");
            var bank = new FieldRig(Resources.Load<TextAsset>("Sculpture/QuestArchivist" + region).bytes);
            try
            {
                bank.Create(body.transform, null, out var pose);
                const int head = 10, freeArm = 16;
                bank.Sample(bank.Find("Offer"), 11f / 30, pose);
                var offer = pose[freeArm].localRotation;
                var gaze = pose[head].localRotation;
                bank.Sample(bank.Find("Return"), 11f / 30, pose);
                Assert.Greater(Quaternion.Angle(offer, pose[freeArm].localRotation), 12);
                Assert.Greater(Quaternion.Angle(gaze, pose[head].localRotation), 5);
            }
            finally { Object.DestroyImmediate(body); Object.DestroyImmediate(bank.mesh); }
        }
    }
}
