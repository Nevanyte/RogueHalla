using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using Roguehalla.Net.Ui;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedEdgefitOracleTests
    {
        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        static object Get(object o, string name) => o.GetType().GetField(name, Private).GetValue(o);

        static void Call(object obj, string method, params object[] args)
            => obj.GetType().GetMethod(method, Private).Invoke(obj, args);

        [TestCase(3, 8, false)]
        [TestCase(4, 9, false)]
        [TestCase(3, 8, true)]
        [TestCase(4, 9, true)]
        public void ThirdSwordContactIsInsideTheObservedSector(int hero, int direction, bool reduced)
        {
            var saved = (Dictionary<byte, WeaponShape>)typeof(WeaponShapes).GetField("Rows",
                BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
            var original = saved.Values.ToList();
            var root = new GameObject("Moving sword release");
            var actors = new SpriteActorPresenter(root.transform, Resources.Load<ShowcaseCatalog>("Showcase/Catalog"));
            var clock = SpriteActorPresenter.FadeClock;
            try
            {
                WeaponShapes.Set(new[] { new WeaponShape { Weapon = (byte)WeaponId.Sword, Kind = 1,
                    Reach = 112, HalfArc = Mathf.PI / 4 } });
                SpriteActorPresenter.FadeClock = () => 20;
                actors.EnableSculpture();
                float aim = direction * 2 * Mathf.PI / 64;
                Vector2 forward = new Vector2(Mathf.Cos(aim), Mathf.Sin(aim));
                actors.Begin();
                actors.Present(1, 500, 430, aim, 100, (FactionId)hero, ActorStatus.Alive, WeaponId.Sword,
                    ActorKind.Player, null, 0, 0, true, sampleTickMs: 20000);
                actors.End();
                var fig = Get(((IDictionary)Get(actors, "_active"))[1u], "Figure");
                Call(fig, "Reset");
                var anchor = (Transform)Get(fig, "Root");
                var hands = Activator.CreateInstance(fig.GetType().GetMethod("Present", Private).GetParameters()[12].ParameterType);
                Call(actors, "FigureOrigin", 1u, new[] { new WireArchetype { Id = 1, Hull = 1, Chest = 30 } }, (byte)1);
                fig.GetType().GetField("_next", Private).SetValue(fig, 2);
                for (int frame = -18; frame <= 0; frame++)
                {
                    float time = frame / 30f;
                    var point = new Vector2(500, 430) + forward * (time * 96);
                    anchor.position = ArenaView.WorldPoint(point.x, point.y);
                    if (frame == 0) Call(fig, "Cue", InkMove.Sword, aim, 0f, 20f, false);
                    Call(fig, "Present", 20 + time, aim, (WeaponId?)WeaponId.Sword, false, false, reduced,
                        2000, 1f, 1f, Color.white, 1f, -1f, hands);
                    if (frame == -6) Call(fig, "Cue", InkMove.Sword, aim, .2f, 20 + time, false);
                }
                Assert.AreEqual("SwordThird", fig.GetType().GetProperty("Pose", Private).GetValue(fig));
                Assert.AreEqual(2, fig.GetType().GetProperty("Ordinal", Private).GetValue(fig));
                Vector3 tip = ((WeaponPose)Get(fig, "_stride")).Tip;
                Vector3 delta = (tip - anchor.position) / ArenaView.Scale;
                var observed = new Vector2(delta.x, -delta.y / ArenaView.GroundSquash + 30);
                Assert.LessOrEqual(Vector2.Angle(forward, observed), 45.05f,
                    "The release tip extends outside the displayed forty-five degree half arc.");
            }
            finally
            {
                WeaponShapes.Set(original);
                SpriteActorPresenter.FadeClock = clock;
                actors.DisposeSculpture();
                Object.DestroyImmediate(root);
            }
        }
    }
}
