using NUnit.Framework;
using Roguehalla.Net.Protocol;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedHandoffPaintTests : ObservedPaint
    {
        const string Contour = "_ChampionContour";

        [SetUp]
        public void SurfaceBoundary()
        {
            var ids = new byte[64];
            for (int i = 0; i < ids.Length; i++)
                ids[i] = (byte)(i % 8 < 4 ? RegionId.Fire : RegionId.Frost);
            var regions = new RegionMap();
            regions.Load(new MapBlob(8, 8, new byte[64], new byte[64], ids));
            Actors.Surfaces = new SurfaceMap(regions);
        }

        [TestCase(20)]
        [TestCase(30)]
        [TestCase(60)]
        [TestCase(120)]
        public void ChangingGroundBlendsTheBodyAndLeavesTheWeaponClear(int hz)
        {
            object actor = Frame();
            var body = Body(actor);
            float w = Read(body, Contour).w;
            Assert.That(w, Is.EqualTo(1f).Within(.001f));
            foreach (bool intoSnow in new[] { true, false })
            {
                for (int i = 0; i < hz / 3; i++)
                {
                    Now += 1f / hz;
                    Assert.That(Frame(intoSnow ? 132 : 124), Is.SameAs(actor));
                    float next = Read(body, Contour).w;
                    float step = (next - w) * (intoSnow ? 1 : -1);
                    Assert.That(step, Is.InRange(-.0001f, 10.1f / hz));
                    w = next;
                    foreach (var r in (Renderer[])Field(actor, "_surfaces"))
                        if (r != body) Assert.That(Read(r, Contour), Is.EqualTo(Vector4.zero), r.name);
                }
                Assert.That(w, Is.EqualTo(intoSnow ? 2f : 1f).Within(.001f));
            }
        }

        [Test]
        public void OffMapOrMissingSurfaceCannotLeaveTheOldGroundOnTheCoat()
        {
            var body = Body(Frame());
            Assert.That(Read(body, Contour).w, Is.Positive);
            Now += .02f;
            Assert.That(Read(Body(Frame(-2)), Contour), Is.EqualTo(Vector4.zero));
            Now += .02f;
            Assert.That(Read(Body(Frame()), Contour).w, Is.Positive);
            Actors.Surfaces = null;
            Now += .02f;
            Assert.That(Read(Body(Frame()), Contour), Is.EqualTo(Vector4.zero));
        }
    }
}
