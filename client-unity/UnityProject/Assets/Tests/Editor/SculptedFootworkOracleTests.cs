using System.Collections;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedFootworkOracleTests
    {
        [Test]
        public void ZombieOnlyReachesItsDedicatedGatherOnADeliveredWindup()
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
            const uint id = 216;
            float now = 100f;
            var root = new GameObject("Zombie preparation");
            var actors = new SpriteActorPresenter(root.transform, null);
            var before = SpriteActorPresenter.FadeClock;
            try
            {
                actors.EnableSculpture();
                SpriteActorPresenter.FadeClock = () => now;
                object Read(object target, string name) => target.GetType().GetField(name, flags).GetValue(target);
                string Sample()
                {
                    actors.Begin();
                    actors.Present(id, 521, 333, 1.17f, 70, null, ActorStatus.Alive, WeaponId.Fists,
                        ActorKind.Zombie, null, 0, 0, false);
                    actors.End();
                    actors.StepFades();
                    var figure = Read(((IDictionary)Read(actors, "_active"))[id], "Figure");
                    return (string)figure.GetType().GetProperty("Pose", flags).GetValue(figure);
                }
                Assert.That(Sample(), Is.Not.EqualTo("Windup"));
                typeof(SpriteActorPresenter).GetMethod("SculptureCue", flags).Invoke(actors,
                    new object[] { id, InkMove.Fists, 1.08f, .55f, false });
                now += .12f;
                Assert.That(Sample(), Is.EqualTo("Windup"));
                actors.ConfirmedCue(id, FxKind.Cancel);
                Assert.That(Sample(), Is.EqualTo("Cancel"));
                now += .3f;
                Assert.That(Sample(), Is.EqualTo("Idle"));
            }
            finally
            {
                SpriteActorPresenter.FadeClock = before;
                actors.DisposeSculpture();
                Object.DestroyImmediate(root);
            }
        }
    }
}
