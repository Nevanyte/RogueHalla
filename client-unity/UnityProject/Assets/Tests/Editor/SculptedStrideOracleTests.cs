using System;
using System.Collections;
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
    public sealed class SculptedStrideOracleTests
    {
        const BindingFlags Inside = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
        static object Get(object o, string name) => o.GetType().GetField(name, Inside).GetValue(o);
        static void Put(object o, string name, object value) => o.GetType().GetField(name, Inside).SetValue(o, value);

        [TestCase(true, 3.9f)]
        [TestCase(false, .13f)]
        public void NeighbouringSpeedsMustNotCutToAnotherLegPose(bool hero, float boundary)
        {
            var root = new GameObject("Stride continuity");
            var actors = new SpriteActorPresenter(root.transform, Resources.Load<ShowcaseCatalog>("Showcase/Catalog"));
            var clock = SpriteActorPresenter.FadeClock;
            try
            {
                SpriteActorPresenter.FadeClock = () => 19;
                actors.EnableSculpture();
                actors.Begin();
                actors.Present(26, 800, 740, .3f, 100, hero ? (FactionId?)0 : null, ActorStatus.Alive,
                    null, hero ? ActorKind.Player : ActorKind.RegionalMob, hero ? null : (MobTypeId?)1, 0, 0, hero);
                actors.End();
                var figure = Get(((IDictionary)Get(actors, "_active"))[26u], "Figure");
                var joints = hero ? ((BrushFighter)Get(figure, "_hero")).joints : (Transform[])Get(figure, "_joints");
                var walk = figure.GetType().GetMethod("Walk", Inside);
                float worst = 0;
                void Pose(float speed)
                {
                    Put(figure, "_velocity", Vector3.right * speed);
                    walk.Invoke(figure, new object[] { .3f, false, 19f });
                }
                for (int frame = 0; frame < 30; frame++)
                {
                    Put(figure, "_clock", frame / 30f);
                    Put(figure, "_phase", frame / 37f);
                    Pose(boundary - .0001f);
                    var left = joints.Select(j => j.localRotation).ToArray();
                    Pose(boundary + .0001f);
                    for (int i = 0; i < joints.Length; i++)
                        worst = Mathf.Max(worst, Quaternion.Angle(left[i], joints[i].localRotation));
                }
                Assert.Less(worst, .2f, "The same frame must survive a tiny change in speed.");
            }
            finally
            {
                SpriteActorPresenter.FadeClock = clock;
                actors.DisposeSculpture();
                Object.DestroyImmediate(root);
            }
        }
    }
}
