using System.Collections;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    // Optional native EditMode oracle. Apply the candidate before running.
    public sealed class ReleaseSequenceOracleTests
    {
        const uint Id = 933;
        const float Aim = 1.17f;
        const BindingFlags Instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        static object Field(object o, string name) => o.GetType().GetField(name, Instance).GetValue(o);
        static void Cue(SpriteActorPresenter actors, InkMove move, float prep) =>
            typeof(SpriteActorPresenter).GetMethod("SculptureCue", Instance)
                .Invoke(actors, new object[] { Id, move, Aim, prep, false });

        [Test]
        public void CancelAndRejectedWeaponDoNotAdvanceTheNextRelease()
        {
            float now = 100;
            var old = SpriteActorPresenter.FadeClock;
            var root = new GameObject("Release sequence oracle");
            var actors = new SpriteActorPresenter(root.transform, null);
            try
            {
                actors.EnableSculpture();
                SpriteActorPresenter.FadeClock = () => now;
                actors.Begin();
                actors.Present(Id, 521, 333, Aim, 70, (FactionId)0, ActorStatus.Alive,
                    WeaponId.Sword, ActorKind.Player, null, 0, 0, true);
                actors.End();
                var active = (IDictionary)Field(actors, "_active");
                object figure = Field(active[Id], "Figure");
                Assert.That(figure, Is.Not.Null);

                Cue(actors, InkMove.Sword, 0);
                Assert.That((int)Field(figure, "_next"), Is.EqualTo(1));
                now += .2f;
                Cue(actors, InkMove.Sword, .5f);
                Assert.That((int)Field(figure, "_next"), Is.EqualTo(1));
                actors.ConfirmedCue(Id, FxKind.Cancel);
                Cue(actors, InkMove.Bow, 0);
                Assert.That((int)Field(figure, "_next"), Is.EqualTo(1));

                now += 1;
                Cue(actors, InkMove.Sword, 0);
                Assert.That((int)Field(figure, "_next"), Is.EqualTo(2));
                now += 1;
                Cue(actors, InkMove.Sword, 0);
                Assert.That((int)Field(figure, "_next"), Is.Zero);
            }
            finally
            {
                SpriteActorPresenter.FadeClock = old;
                actors.DisposeSculpture();
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void RejectedWindupCannotReplaceAVisibleRelease()
        {
            var method = typeof(ArenaView).GetMethod("AcceptWeaponStroke", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.That(method, Is.Not.Null);
            bool Accept(bool gather, ushort ms, float age, bool living, bool wrong) =>
                (bool)method.Invoke(null, new object[] { gather, ms, age, living, wrong });
            Assert.That(Accept(false, 0, .02f, true, false), Is.True);
            Assert.That(Accept(false, 0, .02f, true, true), Is.False);
            Assert.That(Accept(true, 0, .02f, true, false), Is.False);
            Assert.That(Accept(false, 0, .36f, true, false), Is.False);
        }
    }
}
