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
    public sealed class SculptedSalvoTests
    {
        const BindingFlags All = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        static object Read(object x, string k) => x.GetType().GetField(k, All).GetValue(x);

        [TestCase(FactionId.Frost, AbilityId.Freeze, false, 250, WeaponId.Sword)]
        [TestCase(FactionId.Frost, AbilityId.Freeze, false, 250, WeaponId.Bow)]
        [TestCase(FactionId.Frost, AbilityId.Freeze, false, 250, WeaponId.Wand)]
        [TestCase(FactionId.Frost, AbilityId.Freeze, false, 250, WeaponId.Shield)]
        [TestCase(FactionId.Frost, AbilityId.Freeze, false, 250, WeaponId.Axe)]
        [TestCase(FactionId.Frost, AbilityId.Freeze, false, 250, WeaponId.Fists)]
        [TestCase(FactionId.Frost, AbilityId.Freeze, true, 250, WeaponId.Sword)]
        [TestCase(FactionId.Frost, AbilityId.Freeze, true, 250, WeaponId.Bow)]
        [TestCase(FactionId.Frost, AbilityId.Freeze, true, 250, WeaponId.Wand)]
        [TestCase(FactionId.Frost, AbilityId.Freeze, true, 250, WeaponId.Shield)]
        [TestCase(FactionId.Frost, AbilityId.Freeze, true, 250, WeaponId.Axe)]
        [TestCase(FactionId.Frost, AbilityId.Freeze, true, 250, WeaponId.Fists)]
        [TestCase(FactionId.Sentenced, AbilityId.Trial, false, 350, WeaponId.Sword)]
        [TestCase(FactionId.Sentenced, AbilityId.Trial, false, 350, WeaponId.Bow)]
        [TestCase(FactionId.Sentenced, AbilityId.Trial, false, 350, WeaponId.Wand)]
        [TestCase(FactionId.Sentenced, AbilityId.Trial, false, 350, WeaponId.Shield)]
        [TestCase(FactionId.Sentenced, AbilityId.Trial, false, 350, WeaponId.Axe)]
        [TestCase(FactionId.Sentenced, AbilityId.Trial, false, 350, WeaponId.Fists)]
        [TestCase(FactionId.Plague, AbilityId.Swarm, false, 250, WeaponId.Sword)]
        [TestCase(FactionId.Plague, AbilityId.Swarm, false, 250, WeaponId.Bow)]
        [TestCase(FactionId.Plague, AbilityId.Swarm, false, 250, WeaponId.Wand)]
        [TestCase(FactionId.Plague, AbilityId.Swarm, false, 250, WeaponId.Shield)]
        [TestCase(FactionId.Plague, AbilityId.Swarm, false, 250, WeaponId.Axe)]
        [TestCase(FactionId.Plague, AbilityId.Swarm, false, 250, WeaponId.Fists)]
        public void MovingWarningLeavesTheFeetHeadingAndReleaseClockAlone(
            FactionId role, AbilityId id, bool wall, int span, WeaponId weapon)
        {
            var stage = new GameObject("Moving cast");
            var actors = new SpriteActorPresenter(stage.transform, Resources.Load<ShowcaseCatalog>("Showcase/Catalog"));
            var fx = new WishFxPresenter(stage.transform, actors);
            var prior = SpriteActorPresenter.FadeClock;
            float now = 50;
            const float dt = 1f / 60;
            try
            {
                SpriteActorPresenter.FadeClock = () => now;
                actors.EnableSculpture();
                fx.FrostWish = wall ? FrostWishKind.Wall : FrostWishKind.Freeze;
                for (int turn = 0; turn < 8; turn++)
                {
                    float face = Mathf.PI * (turn - 4) * .25f, dir = face + Mathf.PI * (turn & 3) * .5f;
                    float speed = turn < 4 ? 1.25f : 4.5f;
                    float x = 1024, y = 1134;
                    double start = 1000 + 1600 * turn;
                    void Frame()
                    {
                        x += Mathf.Cos(dir) * speed * dt * 32;
                        y += Mathf.Sin(dir) * speed * dt * 32;
                        actors.Begin();
                        actors.Present(1, x, y, face, 88, role, ActorStatus.Alive,
                            weapon, ActorKind.Player, null, 0, 0, true);
                        actors.End(dt);
                    }
                    var record = new WireFx { Kind = FxKind.WishStarted, Caster = 1, Ability = (byte)id,
                        EventTime = start, Duration = span, HasAnchor = true, AnchorX = x, AnchorY = y };
                    now += 1;
                    for (int w = 0; w < 22; w++) { now += dt; Frame(); }
                    object actor = Read(((IDictionary)Read(actors, "_active"))[1u], "Figure");
                    var hero = (BrushFighter)Read(actor, "_hero");
                    var root = (Transform)Read(actor, "Root");
                    var right = Array.Find(hero.joints, b => b.name == "Foot.R");
                    var left = Array.Find(hero.joints, b => b.name == "Foot.L");
                    var show = actor.GetType().GetMethod("ShowPerformance", All);
                    var travel = hero.GetType().GetMethod("Travel", All);
                    var t = actor.GetType().GetProperty("PerformanceTime", All);
                    var heading = actor.GetType().GetProperty("Heading", All);
                    float mark = hero.Find(MoveBook.Wish((byte)id, wall).ToString()).Release;
                    float origin = now;
                    // Travel deliberately omits the last frame's stride solver.
                    // Compare each grip to the spine so the solver's pelvis bob
                    // cannot masquerade as a change to the held pose.
                    Transform spine = hero.joints[1];
                    var gripL = hero.left.position - spine.position;
                    var gripR = hero.right.position - spine.position;
                    fx.Accept(record);
                    int ticks = span * 60 / 1000;
                    for (int n = 0; n < ticks; n++)
                    {
                        now = origin + dt * n;
                        if (n > 0) Frame();
                        var speedNow = ((Vector3)Read(actor, "_velocity")).magnitude;
                        travel.Invoke(hero, new object[] { Read(actor, "_clock"), speedNow });
                        var l = left.position; var r = right.position;
                        Assert.True((bool)show.Invoke(actor, new object[] { now, false }));
                        if (n == 0)
                        {
                            float jump = Mathf.Max(Vector3.Distance(gripL, hero.left.position - spine.position),
                                Vector3.Distance(gripR, hero.right.position - spine.position));
                            Assert.Less(jump, .0001f, $"{weapon} moving {turn} wrist displacement");
                        }
                        Assert.Less(Vector3.Distance(l, left.position), .0002f);
                        Assert.Less(Vector3.Distance(r, right.position), .0002f);
                        Assert.Less(Vector3.Distance(root.position, ArenaView.WorldPoint(x, y)), .0002f);
                        Assert.Less(Mathf.Abs(Mathf.DeltaAngle(face * Mathf.Rad2Deg,
                            (float)heading.GetValue(actor) * Mathf.Rad2Deg)), .005f);
                        float expected = Mathf.Max(0, mark - 1f / 30) * (n / (float)ticks);
                        Assert.AreEqual(expected, (float)t.GetValue(actor), .0001f);
                    }
                    now = origin + span * .001f;
                    record.Kind = FxKind.WishLanded; record.EventTime += span;
                    fx.Accept(record);
                    Frame();
                    Assert.AreEqual(mark, (float)t.GetValue(actor), .0001f);
                }
            }
            finally
            {
                SpriteActorPresenter.FadeClock = prior;
                fx.Dispose(); actors.DisposeSculpture();
                Object.DestroyImmediate(stage);
            }
        }
    }
}
