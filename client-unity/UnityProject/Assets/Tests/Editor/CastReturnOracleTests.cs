using System.Collections;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    /// <summary>A late spell record can outlive its pose and meet a newer weapon action.</summary>
    public sealed class CastReturnOracleTests
    {
        public enum Notice { Duplicate, NoStart, SpentLanding, SpentStart, RetiredEnd, NewLanding, Interrupt }

        [TestCase(WeaponId.Sword, Notice.Duplicate)]
        [TestCase(WeaponId.Wand, Notice.Duplicate)]
        [TestCase(WeaponId.Sword, Notice.NoStart)]
        [TestCase(WeaponId.Wand, Notice.NoStart)]
        [TestCase(WeaponId.Sword, Notice.SpentLanding)]
        [TestCase(WeaponId.Wand, Notice.SpentStart)]
        [TestCase(WeaponId.Sword, Notice.RetiredEnd)]
        [TestCase(WeaponId.Wand, Notice.RetiredEnd)]
        [TestCase(WeaponId.Sword, Notice.NewLanding)]
        [TestCase(WeaponId.Wand, Notice.Interrupt)]
        public void OnlyAnActionThatPlaysCanReplaceTheReturningHand(WeaponId held, Notice notice)
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
            const uint id = 72;
            const float aim = .95f;
            float now = 50;
            var prior = SpriteActorPresenter.FadeClock;
            var root = new GameObject("Spell during weapon recovery");
            var actors = new SpriteActorPresenter(root.transform, Resources.Load<ShowcaseCatalog>("Showcase/Catalog"));
            var spells = new WishFxPresenter(root.transform, actors);
            var settings = ShowcaseSettings.Current;
            var reduced = typeof(ShowcaseSettings).GetField("_reducedMotion", flags);
            bool restore = settings && settings.ReducedMotion;
            try
            {
                if (settings) reduced.SetValue(settings, false);
                actors.EnableSculpture();
                SpriteActorPresenter.FadeClock = () => now;
                object Read(object target, string key) => target.GetType().GetField(key, flags).GetValue(target);
                object Figure() => Read(((IDictionary)Read(actors, "_active"))[id], "Figure");
                string Frame(float dt = 0)
                {
                    now += dt;
                    actors.Begin();
                    actors.Present(id, 839, 1771, aim, 76, FactionId.Frost, ActorStatus.Alive, held,
                        ActorKind.Player, null, 0, 0, true);
                    actors.End();
                    var figure = Figure();
                    return (string)figure.GetType().GetProperty("Pose", flags).GetValue(figure);
                }
                WireFx Spell(FxKind kind, double stamp) => new WireFx
                {
                    Kind = kind, Ability = (byte)AbilityId.Freeze, Caster = id, EventTime = stamp,
                    Duration = 350, HasAnchor = true, AnchorX = 839, AnchorY = 1771
                };

                Frame();
                Frame(.05f);
                var first = Spell(notice == Notice.RetiredEnd ? FxKind.WishStarted : FxKind.WishLanded, 100);
                spells.Accept(first);
                Assert.AreEqual("Freeze", Frame());
                for (int i = 0; i < 40; i++) Frame(.05f);
                spells.Tick(2100, .05f);
                Assert.AreEqual("Idle", Frame());
                typeof(SpriteActorPresenter).GetMethod("SculptureCue", flags).Invoke(actors,
                    new object[] { id, MoveBook.Weapon((byte)held), aim, .55f, false });
                for (int i = 0; i < 8; i++) Frame(.05f);
                Assert.That(Frame(), Does.StartWith(held.ToString()));
                actors.ConfirmedCue(id, FxKind.Cancel);
                Assert.AreEqual("Cancel", Frame());
                Assert.AreEqual("Cancel", Frame(.02f));
                var hand = ((BrushFighter)Read(Figure(), "_hero")).right;
                var at = hand.position;
                var turn = hand.rotation;

                switch (notice)
                {
                    case Notice.Duplicate: spells.Accept(first); break;
                    case Notice.NoStart:
                    case Notice.RetiredEnd: spells.Accept(Spell(FxKind.WishEnded, 500)); break;
                    case Notice.SpentLanding: spells.Accept(Spell(FxKind.WishLanded, 500)); break;
                    case Notice.SpentStart: spells.Accept(Spell(FxKind.WishStarted, 500)); break;
                    case Notice.NewLanding:
                        spells.Accept(Spell(FxKind.WishLanded, 2100));
                        Assert.AreEqual("Freeze", Frame());
                        return;
                    case Notice.Interrupt:
                        spells.Accept(Spell(FxKind.WishStarted, 2100));
                        Assert.AreEqual("Freeze", Frame());
                        spells.Accept(Spell(FxKind.WishEnded, 2100));
                        Assert.AreEqual("Interrupt", Frame());
                        return;
                }

                // No pose time has passed. Even a one-frame cut to the carry pose is visible.
                Assert.AreEqual("Cancel", Frame());
                Assert.That(Vector3.Distance(hand.position, at), Is.LessThan(.0001f));
                Assert.That(Quaternion.Angle(hand.rotation, turn), Is.LessThan(.1f));
                Assert.AreEqual("Cancel", Frame(.04f));
                Assert.That(Vector3.Distance(hand.position, at), Is.GreaterThan(.001f));
                Assert.AreEqual("Idle", Frame(.22f));
            }
            finally
            {
                SpriteActorPresenter.FadeClock = prior;
                spells.Dispose();
                actors.DisposeSculpture();
                if (settings) reduced.SetValue(settings, restore);
                Object.DestroyImmediate(root);
            }
        }
    }
}
