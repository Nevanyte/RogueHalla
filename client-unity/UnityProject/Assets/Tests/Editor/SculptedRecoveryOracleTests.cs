using System.Collections;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedRecoveryOracleTests
    {
        [Test]
        public void ACancelledBowDrawRetreatsFromItsVisiblePoseWithoutReleasing()
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
            const uint id = 216;
            float now = 100f;
            var root = new GameObject("Retract bowstring");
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
                    actors.Present(id, 521, 333, 1.17f, 70, (FactionId)0, ActorStatus.Alive, WeaponId.Bow,
                        ActorKind.Player, null, 0, 0, true);
                    actors.End();
                    actors.StepFades();
                    var figure = Read(((IDictionary)Read(actors, "_active"))[id], "Figure");
                    return (string)figure.GetType().GetProperty("Pose", flags).GetValue(figure);
                }
                Assert.That(Sample(), Is.EqualTo("Idle"));
                typeof(SpriteActorPresenter).GetMethod("SculptureCue", flags).Invoke(actors,
                    new object[] { id, InkMove.Bow, 1.17f, .55f, false });
                now += .17f;
                Sample();
                now += .13f;
                Assert.That(Sample(), Does.StartWith("Bow"));
                actors.ConfirmedCue(id, FxKind.Cancel);
                Assert.That(Sample(), Is.EqualTo("Cancel"));
                now += .14f;
                Sample();
                now += .12f;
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
