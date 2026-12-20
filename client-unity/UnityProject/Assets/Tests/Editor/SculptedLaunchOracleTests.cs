using NUnit.Framework;
using Roguehalla.Net;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedLaunchOracleTests : ObservedField
    {
        [Test]
        public void OneObservedArrowHasOnlyOneHead()
        {
            const float x = 171, y = 263, h = 31;
            Feed("Projectiles", new[] { new NetProjectileView
            {
                Kind = ProjectileKind.Arrow, X = x, Y = y, Facing = 0, Height = h
            } });
            Draw();
            var centre = ArenaView.ProjectileDrawPoint(x, y, h);
            Near(Find("Neutral-Arrow").transform.position, centre);
            var flight = (InkCanvas)Get("_flight");
            Assert.Greater(flight.Used, 0);
            var points = (Vector3[])typeof(InkCanvas).GetField("_position", Hidden).GetValue(flight);
            float leading = float.NegativeInfinity;
            for (int i = 0; i < flight.Used; i++)
                leading = Mathf.Max(leading, points[i].x - centre.x);
            // The native projectile has its own point. Only the back half carries the brush wake.
            Assert.LessOrEqual(leading, -.1f, "The second, painted arrowhead is still visible behind the real tip");
        }
    }
}
