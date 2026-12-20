using System;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedLaunchTests : ObservedField
    {
        static Vector3[] Points(InkCanvas canvas) =>
            (Vector3[])typeof(InkCanvas).GetField("_position", Hidden).GetValue(canvas);

        static object Call(object o, string name, params object[] args) =>
            o.GetType().GetMethod(name, Hidden).Invoke(o, args);

        [TestCase(ProjectileKind.Arrow)]
        [TestCase(ProjectileKind.Ball)]
        public void WakeTurnsWithTheObservedShotAndClearsAfterwards(ProjectileKind kind)
        {
            var shots = new NetProjectileView[1];
            Feed("Projectiles", shots);
            Draw();
            var canvas = (InkCanvas)Get("_flight");
            foreach (int height in new[] { 0, 11, 16, 21, 30, 31 })
            for (int k = 0; k < 16; k++)
            {
                float heading = k * Mathf.PI / 8;
                shots[0] = new NetProjectileView { X = 74, Y = 263, Kind = kind, Height = height,
                    Facing = heading, Owner = k % 2 == 0 ? 72u : (uint?)null };
                Arena.PresentCollections(View);
                var missile = Find(kind == ProjectileKind.Arrow ? "Neutral-Arrow" : "Neutral-Orb");
                Vector3 origin = ArenaView.ProjectileDrawPoint(74, 263, height);
                Near(missile.transform.position, origin);
                float min = 10, max = -10;
                var points = Points(canvas);
                for (int i = 0; i < canvas.Used; i++)
                {
                    var v = points[i] - origin;
                    float along = v.x * Mathf.Cos(heading) - v.y * Mathf.Sin(heading) / ArenaView.GroundSquash;
                    min = Mathf.Min(min, along);
                    max = Mathf.Max(max, along);
                }
                Assert.Less(min, -.65f);
                Assert.Greater(min, -1.75f);
                Assert.Less(max, -.1f);
                Assert.Greater(max, -.3f);
                var renderer = Host.transform.GetComponentsInChildren<InkMeshOwner>();
                var owner = Array.Find(renderer, r => r.name == "Thunderbrush 28999");
                Assert.Less(owner.GetComponent<MeshRenderer>().sortingOrder, 2000);
                Assert.Greater(missile.GetComponent<MeshRenderer>().sortingOrder, 2000);
            }
            Feed("Projectiles", Array.Empty<NetProjectileView>());
            Arena.PresentCollections(View);
            Assert.AreEqual(0, canvas.Used);
            Assert.IsEmpty(Figures());
        }

        [Test]
        public void QuietWakeHoldsStillAndLeavesTheClassicPictureAvailable()
        {
            using var brush = new InkCanvas(Host.transform, false, 1531);
            Vector3 at = new Vector3(1, -6, 0);
            foreach (bool arrow in new[] { true, false })
            {
                Vector3[] previous = null;
                for (int k = 0; k < 3; k++)
                {
                    brush.Begin(true, false);
                    Call(brush, "Wake", arrow, at, .48f, k * .32f, 1, 17u);
                    var points = new Vector3[brush.Used];
                    Array.Copy(Points(brush), points, brush.Used);
                    Assert.Greater(points.Length, 0);
                    if (previous != null) CollectionAssert.AreEqual(previous, points);
                    previous = points;
                }
                brush.Begin(false, false);
                brush.Paint(arrow ? InkMove.Arrow : InkMove.Orb, at, 0, .33f, .87f, 1, 17);
                float end = float.NegativeInfinity;
                var classic = Points(brush);
                for (int i = 0; i < brush.Used; i++) end = Mathf.Max(end, classic[i].x - at.x);
                Assert.Greater(end, -.02f);
            }
        }

        [TestCase(WeaponId.Bow)]
        [TestCase(WeaponId.Wand)]
        public void ReleaseTouchesTheLaunchLineWithNoSecondMissile(WeaponId tool)
        {
            Draw();
            var actors = (SpriteActorPresenter)Get("_actors");
            using var brush = new InkCanvas(Host.transform, false, 1530);
            var prev = SpriteActorPresenter.FadeClock;
            var move = tool == WeaponId.Bow ? InkMove.Bow : InkMove.Wand;
            float now = 10;
            SpriteActorPresenter.FadeClock = () => now;
            try
            {
                const uint id = 6;
                foreach (byte hull in new byte[] { 0, 1 })
                for (int j = 0; j < 16; j++)
                {
                    float angle = j * Mathf.PI / 8, s = Mathf.Sin(angle), c = Mathf.Cos(angle);
                    var row = new[] { new WireArchetype { Id = 7, Chest = 30, Hull = hull } };
                    var foot = ArenaView.WorldPoint(69, 211);
                    void Present()
                    {
                        actors.Begin();
                        actors.Present(id, 69, 211, 1.3f, 75, FactionId.Holy, ActorStatus.Alive, tool,
                            ActorKind.Player, null, 0, 0, true);
                        Call(actors, "FigureOrigin", id, row, (byte)7);
                        actors.End();
                    }
                    now++;
                    Present();
                    Call(actors, "SculptureCue", id, move, angle, .35f, false);
                    now += .35f;
                    Call(actors, "SculptureCue", id, move, angle, 0f, false);
                    Present();
                    brush.Begin(false, false);
                    Call(actors, "PaintFigure", brush, id, move, foot, -angle, 0f, false, 4, id, false);
                    var points = Points(brush);
                    var launch = ArenaView.ProjectileDrawPoint(69, 211, hull == 1 ? 30 : 0);
                    int touches = 0;
                    for (int k = 0; k < brush.Used; k++)
                    {
                        var u = points[k] - launch;
                        u.y /= ArenaView.GroundSquash;
                        float along = u.x * c - u.y * s;
                        float side = u.x * s + u.y * c;
                        if (Mathf.Abs(side) <= .00007f && along > .22f && along < 1.63f) touches++;
                    }
                    Assert.GreaterOrEqual(touches, 6, "Missing discharge at angle " + angle + " hull " + hull);
                    Assert.AreEqual(0, ((InkCanvas)Get("_flight")).Used);
                }
            }
            finally { SpriteActorPresenter.FadeClock = prev; }
        }
    }
}
