using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedBraceOracleTests
    {
        [Test]
        public void NorthShieldHitSeparatesTheGripFromEldrasHeadOnScreen()
        {
            const BindingFlags members = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
            const uint id = 6;
            const float north = -Mathf.PI * .5f;
            var parent = new GameObject("Shield silhouette");
            var prior = SpriteActorPresenter.FadeClock;
            float now = 12;
            var actors = new SpriteActorPresenter(parent.transform, Resources.Load<ShowcaseCatalog>("Showcase/Catalog"));
            try
            {
                SpriteActorPresenter.FadeClock = () => now;
                actors.EnableSculpture();
                void Draw()
                {
                    actors.Begin();
                    actors.Present(id, 389, 228, 0, 91, FactionId.Fire, ActorStatus.Alive, WeaponId.Shield,
                        ActorKind.Player, null, 0, 0, true);
                    actors.End();
                }
                Draw();
                now += .6f;
                typeof(SpriteActorPresenter).GetMethod("SculptureCue", members)
                    .Invoke(actors, new object[] { id, InkMove.Shield, north, 0f, false });
                Draw();
                object Get(object o, string key) => o.GetType().GetField(key, members).GetValue(o);
                var active = (IDictionary)Get(actors, "_active");
                var fig = Get(active[id], "Figure");
                var hero = (BrushFighter)Get(fig, "_hero");
                var head = Array.Find(hero.joints, joint => joint.name == "Head");
                Assert.AreEqual("Shield", fig.GetType().GetProperty("Pose", members).GetValue(fig));
                Assert.AreEqual(north, (float)fig.GetType().GetProperty("Heading", members).GetValue(fig), .0001f);
                Assert.That(head.position.x - hero.left.position.x, Is.GreaterThan(.18f),
                    "From overhead, the northern rim must read next to the face at the confirmed mark.");
            }
            finally
            {
                SpriteActorPresenter.FadeClock = prior;
                actors.DisposeSculpture();
                Object.DestroyImmediate(parent);
            }
        }
    }
}
