using System;
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Roguehalla.Client.Tests
{
    public sealed class FieldPerformanceTests
    {
        static IEnumerable Figures()
        {
            return ("EmberImp CinderHound MagmaBrute FlameCaller Wyrmling Executioner Gaoler Pardoner RotMonk Bailiff ChainWarden Inquisitor MiasmaWitch " +
                    "RatOgre PoxBehemoth IceGolem RimeStalker FrostbowSentry GlacialWarden AvalancheTroll " +
                    "Acolyte SeraphShard Penitent Zealot BloodSaint Archon Apothecary BargainHag CoatScout " +
                    "SoulBroker WanderingVillager QuestArchivist QuestArchivist_Fire QuestArchivist_Frost " +
                    "QuestArchivist_Holy QuestArchivist_Plague QuestArchivist_Sentenced").Split(' ');
        }

        // RH01 ends with local TRS samples. Compare endpoints to the actual resource,
        // including the key used when movement is disabled, independently of the loader.
        [TestCaseSource(nameof(Figures))]
        public void BreathingKeepsTheStanceAndTheOriginalLoopBoundary(string id)
        {
            var bytes = Resources.Load<TextAsset>("Sculpture/" + id).bytes;
            var bank = new FieldRig(bytes);
            var host = new GameObject(id);
            try
            {
                bank.Create(host.transform, null, out var joints);
                var last = bank.info.clips[bank.info.clips.Length - 1];
                int count = joints.Length;
                int poses = bytes.Length - 40 * count * (last.first + last.frames);
                var idle = bank.Find("Idle");
                var legs = bank.info.soles ?? Array.Empty<FieldRig.Leg>();
                var stance = new Vector3[legs.Length];
                var start = new Quaternion[count];
                float step = 0, angle = 0;
                for (int i = 0; i < idle.frames; i++)
                {
                    bank.Sample(idle, i / 30f, joints);
                    for (int j = 0; j < count; j++)
                    {
                        var joint = joints[j];
                        if (i == 0) start[j] = joint.localRotation;
                        if (j > 1) angle = Mathf.Max(angle, Quaternion.Angle(start[j], joint.localRotation));
                        if (i != 0 && i != idle.frames - 1 && j > 1) continue;
                        int at = poses + ((idle.first + i) * count + j) * 40;
                        float Read(int offset) => BitConverter.ToSingle(bytes, at + 4 * offset);
                        var position = new Vector3(Read(0), Read(1), Read(2));
                        var rotation = new Quaternion(Read(3), Read(4), Read(5), Read(6));
                        var scale = new Vector3(Read(7), Read(8), Read(9));
                        Assert.That(Vector3.Distance(position, joint.localPosition), Is.LessThan(.00001f));
                        Assert.That(Quaternion.Angle(rotation, joint.localRotation), Is.LessThan(.1f));
                        Assert.That(Vector3.Distance(scale, joint.localScale), Is.LessThan(.00001f));
                    }
                    for (int j = 0; j < legs.Length; j++)
                    {
                        var leg = legs[j].joints;
                        var foot = joints[leg[leg.Length - 1]].position;
                        if (i == 0) stance[j] = foot;
                        step = Mathf.Max(step, Vector3.Distance(foot, stance[j]));
                    }
                }
                Assert.Less(step, .001f, "The body's breath should not lift a foot");
                Assert.Greater(angle, 1.5f, "Shape must change within the loop");
            }
            finally { Object.DestroyImmediate(host); Object.DestroyImmediate(bank.mesh); }
        }

        [TestCase("AttackFirst")]
        [TestCase("AttackSecond")]
        [TestCase("AttackThird")]
        public void TheArchonOpensTheUpperFeathersFirst(string action)
        {
            var bytes = Resources.Load<TextAsset>("Sculpture/Archon").bytes;
            var bank = new FieldRig(bytes);
            var host = new GameObject("Fan");
            try
            {
                bank.Create(host.transform, null, out var bones);
                var clip = bank.Find(action);
                var last = bank.info.clips[bank.info.clips.Length - 1];
                int start = bytes.Length - (last.first + last.frames - clip.first) * bones.Length * 40;
                int top = Array.IndexOf(bank.info.nodes, "Wing hinge 1 0");
                int lower = Array.IndexOf(bank.info.nodes, "Wing hinge 1 2");
                float Change(int key, int bone)
                {
                    int at = start + (key * bones.Length + bone) * 40 + 12;
                    float Q(int i) => BitConverter.ToSingle(bytes, at + i * 4);
                    bank.Sample(clip, key / 30f, bones);
                    return Quaternion.Angle(new Quaternion(Q(0), Q(1), Q(2), Q(3)), bones[bone].localRotation);
                }
                int contact = bank.info.releaseFrame;
                Assert.Less(Change(contact, top), .1f);
                Assert.Greater(Change(contact + 2, top), Change(contact + 2, lower) + 5);
                Assert.Greater(Change(contact + 4, lower), Change(contact + 2, lower));
                Assert.Less(Change(clip.frames - 1, lower), .1f);
            }
            finally { Object.DestroyImmediate(host); Object.DestroyImmediate(bank.mesh); }
        }
    }
}
