using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedPerformanceOracleTests
    {
        [Test]
        public void OrdinaryIncomingHitPreservesAnObservedFreezeWarning()
        {
            const BindingFlags flags = BindingFlags.Public | BindingFlags.Instance | BindingFlags.NonPublic;
            const uint id = 72;
            var root = new GameObject("Hit and cast");
            Func<float> previous = SpriteActorPresenter.FadeClock;
            float now = 50;
            SpriteActorPresenter.FadeClock = () => now;
            var actors = new SpriteActorPresenter(root.transform, Resources.Load<ShowcaseCatalog>("Showcase/Catalog"));
            actors.EnableSculpture();
            var wishes = new WishFxPresenter(root.transform, actors) { FrostWish = FrostWishKind.Freeze };
            var settings = ShowcaseSettings.Current;
            var reduction = typeof(ShowcaseSettings).GetField("_reducedMotion", flags);
            bool reduced = settings && settings.ReducedMotion;
            void Frame(float x)
            {
                actors.Begin();
                actors.Present(id, x, 1771, .95f, 76, FactionId.Frost, ActorStatus.Alive,
                    WeaponId.Wand, ActorKind.Player, null, 0, 0, true);
                actors.End();
            }
            try
            {
                if (settings) reduction.SetValue(settings, false);
                Frame(839);
                wishes.Accept(new WireFx
                {
                    Kind = FxKind.WishStarted, Ability = (byte)AbilityId.Freeze, Caster = id, EventTime = 100,
                    Duration = 250, HasAnchor = true, AnchorX = 839, AnchorY = 1771
                });
                typeof(SpriteActorPresenter).GetMethod("SculptureCue", flags)
                    .Invoke(actors, new object[] { id, InkMove.Hit, 0f, 0f, false });
                now += .016f;
                Frame(842);
                var art = ((IDictionary)typeof(SpriteActorPresenter).GetField("_active", flags).GetValue(actors))[id];
                var figure = art.GetType().GetField("Figure", flags).GetValue(art);
                Assert.AreEqual("Freeze", figure.GetType().GetProperty("Pose", flags).GetValue(figure));
            }
            finally
            {
                SpriteActorPresenter.FadeClock = previous;
                if (settings) reduction.SetValue(settings, reduced);
                wishes.Dispose();
                actors.DisposeSculpture();
                UnityEngine.Object.DestroyImmediate(root);
            }
        }
    }
}
