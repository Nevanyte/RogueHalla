using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class CreatureFollowThroughChannelsTests
    {
        static bool Editable(string id, string clip, string bone)
        {
            if (id == "MagmaBrute") return bone == "Basalt arm" || bone == "Basalt arm.001";
            if (id == "IceGolem") return bone == "Glacier arm" || bone == "Glacier arm.001";
            if (id == "Bailiff" || id == "ChainWarden")
                return clip == "AttackFirst" && bone == "Neck and mask";
            if (id == "Inquisitor")
                return clip == "AttackFirst" && (bone == "Coat tail 1" || bone == "Coat tail -1");
            if (clip != "AttackThird") return false;
            if (id == "EmberImp") return bone == "Imp tail";
            if (id == "Pardoner") return bone == "Coat tail 1" || bone == "Coat tail -1";
            if (id == "RotMonk") return bone == "Neck and mask";
            if (id == "RatOgre") return bone == "Tail";
            return id == "Penitent" && bone == "Hanging arm.001";
        }

        [TestCase("MagmaBrute")]
        [TestCase("IceGolem")]
        [TestCase("Bailiff")]
        [TestCase("ChainWarden")]
        [TestCase("Inquisitor")]
        [TestCase("EmberImp")]
        [TestCase("Pardoner")]
        [TestCase("RotMonk")]
        [TestCase("RatOgre")]
        [TestCase("Penitent")]
        public void ContactAndUnrelatedChannelsRemainAuthored(string id)
        {
            var bytes = Resources.Load<TextAsset>("Sculpture/" + id).bytes;
            var rig = new FieldRig(bytes);
            var root = new GameObject("Contact witness");
            try
            {
                rig.Create(root.transform, null, out var bones);
                using var reader = new BinaryReader(new MemoryStream(bytes));
                reader.ReadUInt32();
                int header = reader.ReadInt32();
                int offset = 8 + header + rig.info.vertices * 22 +
                    rig.info.indices * (rig.info.vertices > 65535 ? 4 : 2);
                foreach (string key in new[] { "AttackFirst", "AttackSecond", "AttackThird" })
                {
                    var clip = rig.Find(key);
                    if (clip == null) continue;
                    for (int frame = 0; frame < clip.frames; frame++)
                    {
                        rig.Sample(clip, frame / 30f, bones);
                        for (int bone = 0; bone < bones.Length; bone++)
                        {
                            reader.BaseStream.Position = offset + ((clip.first + frame) * bones.Length + bone) * 40;
                            var position = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                            var rotation = new Quaternion(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                            var scale = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                            Assert.Less(Vector3.Distance(position, bones[bone].localPosition), .0001f);
                            Assert.Less(Vector3.Distance(scale, bones[bone].localScale), .0001f);
                            bool editable = frame > rig.info.releaseFrame + 1 && frame < rig.info.releaseFrame + 10 &&
                                Editable(id, key, rig.info.nodes[bone]);
                            if (!editable)
                                Assert.Less(Quaternion.Angle(rotation, bones[bone].localRotation), .1f,
                                    id + " " + key + " frame " + frame + " bone " + bone);
                        }
                    }
                }
            }
            finally { Object.DestroyImmediate(root); Object.DestroyImmediate(rig.mesh); }
        }
    }
}
