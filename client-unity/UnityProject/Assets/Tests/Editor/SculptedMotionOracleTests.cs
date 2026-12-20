using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedMotionOracleTests
    {
        [Test]
        public void AConfirmedDrinkPlaysOnTheHeroAtTheObservedFeet()
        {
            const BindingFlags member = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
            var scene = new GameObject("Drink proof");
            var clock = SpriteActorPresenter.FadeClock;
            float at = 12;
            SpriteActorPresenter.FadeClock = () => at;
            var actors = new SpriteActorPresenter(scene.transform, Resources.Load<ShowcaseCatalog>("Showcase/Catalog"));
            try
            {
                actors.EnableSculpture();
                void Draw(float x)
                {
                    actors.Begin();
                    actors.Present(7, x, 512, .53f, 77, FactionId.Fire, ActorStatus.Alive, WeaponId.Sword,
                        ActorKind.Player, null, 0, 0, true);
                    actors.End();
                }
                Draw(285);
                typeof(SpriteActorPresenter).GetMethod("PersonalGesture", member)
                    .Invoke(actors, new object[] { (uint)7, InkMove.Potion });
                at += .06f;
                Draw(291);
                var active = (IDictionary)typeof(SpriteActorPresenter).GetField("_active", member).GetValue(actors);
                var art = active[(uint)7];
                var figure = art.GetType().GetField("Figure", member).GetValue(art);
                var root = (Transform)figure.GetType().GetField("Root", member).GetValue(figure);
                Assert.Less(Vector3.Distance(root.position, ArenaView.WorldPoint(291, 512)), .002f);
                Assert.AreEqual("Drink", figure.GetType().GetProperty("Pose", member).GetValue(figure),
                    "Use the fitted drink motion for an observed potion receipt.");
            }
            finally
            {
                SpriteActorPresenter.FadeClock = clock;
                actors.DisposeSculpture();
                Object.DestroyImmediate(scene);
            }
        }
    }
}
