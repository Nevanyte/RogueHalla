using System;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Roguehalla.Client.Tests
{
    /// <summary>A large windup must unwind through the visible joint without a one-frame whip or a new hit.</summary>
    public sealed class InterruptedStrokeOracleTests
    {
        const BindingFlags Flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
        static object Call(object target, string name, params object[] args)
            => target.GetType().GetMethod(name, Flags).Invoke(target, args);

        [TestCase("Executioner", InkMove.Sword, "Cleaver grip", 39f)]
        [TestCase("Pardoner", InkMove.Bow, "Elbow -1", 39f)]
        [TestCase("RotMonk", InkMove.Bow, "Elbow -1", 30f)]
        [TestCase("FrostbowSentry", InkMove.Bow, "Draw forearm", 23f)]
        public void RetractionSpreadsTheLargeTurnAcrossTheSameInterval(string name, InkMove move,
            string bone, float limit)
        {
            const float aim = -.69f;
            var scene = new GameObject("Windup, cancel and reverse");
            var host = new GameObject("Visible mark").transform;
            host.SetParent(scene.transform, false);
            try
            {
                var type = typeof(FieldRig).Assembly.GetType("Roguehalla.Client.SculptureCache");
                using var cache = (IDisposable)Activator.CreateInstance(type, new object[] { scene.transform });
                var actor = Call(cache, "Take", host, name, false);
                var joints = (Transform[])actor.GetType().GetField("_joints", Flags).GetValue(actor);
                var joint = Array.Find(joints, t => t.name == bone);
                Assert.IsNotNull(joint);
                string Pose() => (string)actor.GetType().GetProperty("Pose", Flags).GetValue(actor);
                void Draw(float time, bool reduced = false) => Call(actor, "Present", time, aim, null, false, false, reduced, 120,
                    1f, 1f, Color.white, 0f, -1f, null);
                float peak = 0;
                Quaternion prior = Quaternion.identity;
                for (int i = -16; i <= 6; i++)
                {
                    float t = 10f + i / 30f;
                    if (i == -11) Call(actor, "Cue", move, aim, .55f, t, false);
                    if (i == 0) Call(actor, "Interrupt", t);
                    var shift = new Vector2(-Mathf.Sin(aim), Mathf.Cos(aim)) * ((i < 3 ? 1 : -1) * 4.25f / 30f);
                    host.localPosition += new Vector3(shift.x, -shift.y * ArenaView.GroundSquash, 0);
                    Draw(t);
                    float angle = Quaternion.Angle(prior, joint.localRotation);
                    if (i == 0) Assert.Less(angle, .08f, "Keep the last seen posture on a cancellation");
                    if (i >= 0 && i < 6) Assert.AreEqual("Cancel", Pose());
                    if (i > 0) peak = Mathf.Max(peak, angle);
                    prior = joint.localRotation;
                }
                Assert.That(Pose(), Is.EqualTo("Move").Or.EqualTo("Walk"));
                // Reduce motion during a second return. A later normal frame must not revive it.
                void CancelAt(float time)
                {
                    Call(actor, "Cue", move, aim, .55f, time - .1f, false);
                    Draw(time - .05f);
                    Call(actor, "Interrupt", time);
                    Draw(time + .03f);
                    Assert.AreEqual("Cancel", Pose());
                }
                CancelAt(10.4f);
                Draw(10.46f, true);
                Draw(10.49f);
                Assert.AreNotEqual("Cancel", Pose());

                // A new authoritative release can supersede the return immediately.
                CancelAt(10.7f);
                Call(actor, "Cue", move, aim, 0f, 10.75f, false);
                Draw(10.75f);
                Assert.AreEqual("AttackFirst", Pose());
                Assert.AreEqual(0, actor.GetType().GetProperty("Ordinal", Flags).GetValue(actor));
                Assert.Less(peak, limit, "Peak in degrees at 30 Hz");
            }
            finally
            {
                Object.DestroyImmediate(scene);
            }
        }
    }
}
