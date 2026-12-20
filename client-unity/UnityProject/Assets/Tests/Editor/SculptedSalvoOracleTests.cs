using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedSalvoOracleTests
    {
        const BindingFlags All = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        static object Read(object x, string name) => x.GetType().GetField(name, All).GetValue(x);

        [TestCase(FactionId.Frost, AbilityId.Freeze, false, 250)]
        [TestCase(FactionId.Frost, AbilityId.Freeze, true, 250)]
        [TestCase(FactionId.Sentenced, AbilityId.Trial, false, 350)]
        [TestCase(FactionId.Plague, AbilityId.Swarm, false, 250)]
        public void FirstGatherPreservesTheVisibleEquippedGrip(FactionId role, AbilityId id, bool wall, int length)
        {
            var root = new GameObject("Visible windup");
            var actors = new SpriteActorPresenter(root.transform, Resources.Load<ShowcaseCatalog>("Showcase/Catalog"));
            var fx = new WishFxPresenter(root.transform, actors);
            var prior = SpriteActorPresenter.FadeClock;
            float now = 20;
            try
            {
                SpriteActorPresenter.FadeClock = () => now;
                actors.EnableSculpture();
                fx.FrostWish = wall ? FrostWishKind.Wall : FrostWishKind.Freeze;
                for (int n = 0; n < 15; n++)
                {
                    now += 1f / 30;
                    actors.Begin();
                    actors.Present(1, 420 + 2 * n, 640 - n, .7f, 98, role, ActorStatus.Alive,
                        WeaponId.Fists, ActorKind.Player, null, 0, 0, true);
                    actors.End(1f / 30);
                }
                object body = Read(((IDictionary)Read(actors, "_active"))[1u], "Figure");
                var hero = (BrushFighter)Read(body, "_hero");
                float speed = ((Vector3)Read(body, "_velocity")).magnitude;
                Assert.Greater(speed, .75f);
                var mark = new WireFx { Kind = FxKind.WishStarted, Caster = 1, Ability = (byte)id,
                    EventTime = 1000, Duration = length, HasAnchor = true, AnchorX = 448, AnchorY = 626 };
                // The equipped fighter carries a guard over travel, even with Fists.
                // Read the two displayed grips before delivery. Never substitute an
                // unarmed bank sample for the end of this actual presenter frame.
                Vector3 a = hero.right.position, b = hero.left.position;
                fx.Accept(mark);
                var show = body.GetType().GetMethod("ShowPerformance", All);
                Assert.True((bool)show.Invoke(body, new object[] { now, false }));
                float jump = Mathf.Max(Vector3.Distance(hero.right.position, a), Vector3.Distance(hero.left.position, b));
                Assert.Less(jump, .063f, "The first gather should begin at the visible equipped grip.");
                Assert.True((bool)show.Invoke(body, new object[] { now + length * .00084f, false }));
                Assert.Greater(Mathf.Max(Vector3.Distance(hero.right.position, a), Vector3.Distance(hero.left.position, b)), .04f);
            }
            finally
            {
                SpriteActorPresenter.FadeClock = prior;
                fx.Dispose();
                actors.DisposeSculpture();
                Object.DestroyImmediate(root);
            }
        }
    }
}
