using System;
using System.Linq;
using NUnit.Framework;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedHatchTests : ObservedField
    {
        static PropView Egg(bool active, uint token = 5) => new PropView
        {
            Kind = PropAppearance.RebirthEgg, Handle = new PickupHandle(token),
            Hatching = active, X = 50, Y = 80
        };

        Vector4 Frame(float clock, PropView prop, bool calm = false)
        {
            Begin(clock, calm);
            Brush("Item", prop, null);
            Brush("End");
            var shell = Find("RebirthEgg");
            Near(shell.transform.position, ArenaView.WorldPoint(prop.X, prop.Y));
            Assert.AreEqual(2, Figures().Length);
            Assert.AreEqual(Vector4.zero, Ink(Find(prop.Hatching ? "Focus" : "Shadow"), "_Hatch"));
            return Ink(shell, "_Hatch");
        }

        static float Angle(Vector4 value) => Mathf.Atan2(value.x, value.y);

        [Test]
        public void HingeRotatesOneMeshAndKeepsTheOfficialFloorAndRing()
        {
            Draw();
            var closed = Egg(false);
            var active = Egg(true);
            Assert.AreEqual(Vector4.zero, Frame(10, closed));
            var shell = Find("RebirthEgg");
            var axis = shell.transform.rotation;
            var mesh = shell.sharedMesh;
            Assert.IsFalse(mesh.isReadable);
            float last = -1;
            for (int frame = 0; frame <= 20; frame++)
            {
                var v = Frame(10.01f + frame / 60f, active);
                Assert.AreEqual(1f, v.x * v.x + v.y * v.y, .0001f);
                Assert.That(Angle(v), Is.GreaterThan(last - .004f));
                last = Angle(v);
                Assert.AreSame(mesh, Find("RebirthEgg").sharedMesh);
                Assert.Less(Quaternion.Angle(axis, shell.transform.rotation), .1f);
                Assert.Greater(shell.GetComponent<MeshRenderer>().sortingOrder, VisionFog.SortingOrder);
            }
            Assert.That(last, Is.InRange(1.43f, 1.61f));
            Assert.AreEqual(Vector4.zero, Frame(12, closed));
        }

        [Test]
        public void ThePublishedHatchCanStandStillForItsFullDuration()
        {
            Draw();
            Frame(2, Egg(false));
            var v = Frame(2.1f, Egg(true), true);
            Assert.That(Angle(v), Is.EqualTo(1.522f).Within(.0001f));
            var ring = Find("Focus").transform.localScale;
            foreach (float t in new[] { 2.2f, 3.3f, 10f })
            {
                Assert.AreEqual(v, Frame(t, Egg(true), true));
                Assert.AreEqual(ring, Find("Focus").transform.localScale);
            }
            Assert.AreEqual(Vector4.zero, Frame(11, Egg(false), true));
        }

        [Test]
        public void LeavingSightOrChangingHandleCannotReplayABreak()
        {
            Draw();
            Frame(2, Egg(false));
            Frame(2.1f, Egg(true));
            Frame(2.2f, Egg(false));
            Assert.Greater(Angle(Frame(2.3f, Egg(true, 8))), 1.4f);
            Frame(3f, Egg(false));
            Begin(3.05f);
            Brush("End");
            Assert.IsEmpty(Figures());
            Assert.Greater(Angle(Frame(3.12f, Egg(true))), 1.4f);
            var anonymous = Egg(true);
            anonymous.Handle = default;
            Assert.Greater(Angle(Frame(3.19f, anonymous)), 1.4f);
        }

        [Test]
        public void AChestOnTheSameNumberAndTheNextPooledPropStayUnbent()
        {
            Draw();
            var chest = new PropView { Kind = PropAppearance.Chest, Handle = new PickupHandle(5), Open = true };
            Begin(1f);
            Brush("Item", chest, null);
            Brush("Item", Egg(false), null);
            Brush("End");
            Begin(1.1f);
            Brush("Item", chest, null);
            Brush("Item", Egg(true), null);
            Brush("End");
            Assert.That(Angle(Ink(Find("RebirthEgg"), "_Hatch")), Is.Zero);
            foreach (var f in Figures()) if (f.sharedMesh.name != "RebirthEgg")
                Assert.AreEqual(Vector4.zero, Ink(f, "_Hatch"));
            Frame(2, Egg(true));
            Begin(2.1f);
            Brush("Item", new PropView { Kind = PropAppearance.Cannon, X = 50, Y = 80 }, null);
            Brush("End");
            Assert.AreEqual(Vector4.zero, Ink(Find("Cannon"), "_Hatch"));
        }

        [Test]
        public void AQuietOpeningDoesNotBeginAnotherLiftWhenMotionReturns()
        {
            Draw();
            Frame(4, Egg(false));
            Frame(4.02f, Egg(true), true);
            Assert.Greater(Angle(Frame(4.04f, Egg(true))), 1.43f);
            Assert.AreEqual(Vector4.zero, Frame(4.15f, Egg(false)));
            var sameFlag = Frame(4.17f, Egg(true));
            Assert.AreEqual(0f, Angle(sameFlag));
            Assert.Greater(Angle(Frame(4.27f, Egg(true))), 0f);
        }

        [Test]
        public void NewEggHasAllFiveAxesAndItsContourSharesEachAxis()
        {
            Draw();
            Frame(1f, Egg(false));
            var form = Find("RebirthEgg");
            var mesh = form.sharedMesh;
            Assert.AreEqual(5312, mesh.vertexCount);
            Assert.That(mesh.bounds.max.y, Is.GreaterThan(.60f));
            Assert.That(mesh.bounds.extents.x, Is.GreaterThan(.4f));
            var shader = form.GetComponent<MeshRenderer>().sharedMaterial.shader;
            Assert.IsFalse(UnityEditor.ShaderUtil.ShaderHasError(shader));
            Assert.GreaterOrEqual(shader.FindPropertyIndex("_Hatch"), 0);
            var fit = typeof(ArenaView).Assembly.GetType("Roguehalla.Client.HatchInk").GetMethod("Fit");
            var check = new Mesh { vertices = new Vector3[12] };
            try
            {
                var paint = new Color32[12];
                for (byte i = 1; i <= 5; i++) paint[i].a = i;
                fit.Invoke(null, new object[] { check, paint, 6 });
                var uv = check.uv;
                Assert.AreEqual(Vector2.zero, uv[0]);
                Assert.AreEqual(6, uv.Take(6).Distinct().Count());
                for (int i = 1; i <= 5; i++)
                {
                    Assert.AreEqual(0, paint[i].a);
                    Assert.AreEqual(uv[i], uv[i + 6]);
                    Assert.That(uv[i].sqrMagnitude, Is.EqualTo(1).Within(.0001f));
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(check); }
        }
    }
}
