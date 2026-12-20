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
    /// <summary>One long public windup. A fizzle must stop it before the marked release.</summary>
    public sealed class SculptedCastOracleTests
    {
        const BindingFlags All = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        static object Read(object x, string name) => x.GetType().GetField(name, All).GetValue(x);

        [Test]
        public void FrostFizzleEndsTheObservedPose()
        {
            var root = new GameObject("Cancelled Frost cast");
            var actors = new SpriteActorPresenter(root.transform, Resources.Load<ShowcaseCatalog>("Showcase/Catalog"));
            var fx = new WishFxPresenter(root.transform, actors);
            Func<float> prior = SpriteActorPresenter.FadeClock;
            float clock = 20;
            const uint id = 83;
            try
            {
                SpriteActorPresenter.FadeClock = () => clock;
                actors.EnableSculpture();
                string Frame()
                {
                    actors.Begin();
                    actors.Present(id, 500, 640, .3f, 76, FactionId.Frost, ActorStatus.Alive,
                        WeaponId.Wand, ActorKind.Player, null, 0, 0, true);
                    actors.End();
                    object figure = Read(((IDictionary)Read(actors, "_active"))[id], "Figure");
                    return (string)figure.GetType().GetProperty("Pose", All).GetValue(figure);
                }
                Frame();
                fx.Accept(new WireFx { Kind = FxKind.WishStarted, Caster = id, Ability = (byte)AbilityId.Freeze,
                    EventTime = 400, Duration = 1200, HasAnchor = true, AnchorX = 500, AnchorY = 640 });
                clock += .05f;
                Assert.AreEqual("Freeze", Frame(), "A delivered windup must move the observed caster");
                fx.Accept(new WireFx { Kind = FxKind.WishEnded, Caster = id, Ability = (byte)AbilityId.Freeze,
                    EventTime = 470 });
                clock += .05f;
                Assert.AreNotEqual("Freeze", Frame(), "A failed Wish still advances toward its release pose");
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
