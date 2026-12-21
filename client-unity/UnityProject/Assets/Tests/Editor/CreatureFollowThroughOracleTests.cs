using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class CreatureFollowThroughOracleTests
    {
        [TestCase("Bailiff", "Neck and mask", "AttackFirst")]
        [TestCase("ChainWarden", "Neck and mask", "AttackFirst")]
        [TestCase("Inquisitor", "Coat tail 1", "AttackFirst")]
        [TestCase("EmberImp", "Imp tail", "AttackThird")]
        [TestCase("Pardoner", "Coat tail 1", "AttackThird")]
        [TestCase("RotMonk", "Neck and mask", "AttackThird")]
        [TestCase("RatOgre", "Tail", "AttackThird")]
        [TestCase("Penitent", "Hanging arm.001", "AttackThird")]
        public void SecondaryMotionFollowsContactAndReturnsToAuthoredPose(string figure, string joint, string key)
        {
            var bytes = Resources.Load<TextAsset>("Sculpture/" + figure).bytes;
            var rig = new FieldRig(bytes);
            var root = new GameObject("Follow-through witness");
            try
            {
                rig.Create(root.transform, null, out var bones);
                var clip = rig.Find(key);
                int bone = System.Array.IndexOf(rig.info.nodes, joint);
                Assert.GreaterOrEqual(bone, 0);
                int release = rig.info.releaseFrame;
                int at = release + 3;
                Quaternion Original(int frame)
                {
                    using var reader = new BinaryReader(new MemoryStream(bytes));
                    reader.ReadUInt32();
                    int header = reader.ReadInt32();
                    int offset = 8 + header + rig.info.vertices * 22 +
                        rig.info.indices * (rig.info.vertices > 65535 ? 4 : 2);
                    reader.BaseStream.Position = offset + ((clip.first + frame) * bones.Length + bone) * 40 + 12;
                    return new Quaternion(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                }
                rig.Sample(clip, release / 30f, bones);
                Assert.Less(Quaternion.Angle(Original(release), bones[bone].localRotation), .1f);
                rig.Sample(clip, at / 30f, bones);
                float change = Quaternion.Angle(Original(at), bones[bone].localRotation);
                Assert.Greater(change, 2f, "A secondary joint should carry the contact.");
                rig.Sample(clip, (release + 10) / 30f, bones);
                Assert.Less(Quaternion.Angle(Original(release + 10), bones[bone].localRotation), .1f);
            }
            finally { Object.DestroyImmediate(root); Object.DestroyImmediate(rig.mesh); }
        }
    }
}
