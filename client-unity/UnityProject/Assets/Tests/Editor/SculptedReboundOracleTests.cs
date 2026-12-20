using System;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    // Exercise the real fitted mesh producer, not a duplicate of its equations.
    public sealed class SculptedReboundOracleTests
    {
        const BindingFlags Fields = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        static object Call(object instance, string method, params object[] args) =>
            instance.GetType().GetMethod(method, Fields).Invoke(instance, args);

        static Vector2 XY(Vector3 v) => new Vector2(v.x, v.y);

        struct Blade
        {
            public Vector2 Root, Tip, Recovered;
            public float Rise, Seconds;
        }

        static Blade[] Read(object batch)
        {
            var type = batch.GetType();
            var vertices = (Array)type.GetField("scratch", Fields).GetValue(batch);
            int count = (int)type.GetField("nv", Fields).GetValue(batch);
            var blades = new System.Collections.Generic.List<Blade>();
            for (int i = 0; i + 3 < count; i++)
            {
                object v = vertices.GetValue(i);
                var vt = v.GetType();
                var motion = (Vector4)vt.GetField("Motion", Fields).GetValue(v);
                if (!(motion.w < -3 && motion.w > -5)) continue;
                object tip = vertices.GetValue(i + 3);
                var tipMotion = (Vector4)vt.GetField("Motion", Fields).GetValue(tip);
                var root = XY((Vector3)vt.GetField("Shape", Fields).GetValue(v));
                var end = XY((Vector3)vt.GetField("Shape", Fields).GetValue(tip));
                blades.Add(new Blade { Root = root, Tip = end,
                    Recovered = end + new Vector2(tipMotion.x, tipMotion.y),
                    Rise = tipMotion.z, Seconds = -tipMotion.w - 3 });
                i += 3;
            }
            return blades.ToArray();
        }

        [Test]
        public void BackstepCompressesAlongTravelAndReleasesTowardTheRoot()
        {
            var type = typeof(SurfaceFx).Assembly.GetType("Roguehalla.Client.SurfaceStrokeBatch", true);
            var root = new GameObject("Grass compression oracle");
            SurfaceFxMesh ledger = null;
            object batch = null;
            var reduced = typeof(AtmosphereQuality).GetProperty("ReducedMotion",
                BindingFlags.Public | BindingFlags.Static);
            bool old = AtmosphereQuality.ReducedMotion;
            try
            {
                reduced.GetSetMethod(true).Invoke(null, new object[] { false });
                ledger = new SurfaceFxMesh(root.transform, "oracle", 2, null, 0);
                Func<float, float, SurfaceKind> sample = (x, y) => SurfaceKind.Grass;
                batch = Activator.CreateInstance(type, Fields, null,
                    new object[] { root.transform, null, 2, 0, sample, ledger }, null);

                Blade[] Sample(Vector2 travel)
                {
                    Call(batch, "Clear");
                    ledger.Clear();
                    bool ok = (bool)Call(batch, "Print", new Vector2(10.5f, -10.5f * .78f),
                        Vector2.right, 1.7f, .5f, PrintStyle.Grass, SurfaceKind.Grass,
                        new Color32(90, 120, 40, 180), 1f, 3f, 1f, false, travel);
                    Assert.IsTrue(ok);
                    return Read(batch);
                }

                var still = Sample(Vector2.zero);
                var back = Sample(Vector2.left * 4);
                Assert.AreEqual(7, still.Length);
                Assert.AreEqual(still.Length, back.Length);
                float compression = 0, recovery = 0, rise = 0;
                for (int i = 0; i < back.Length; i++)
                {
                    Assert.That(Vector2.Distance(still[i].Root, back[i].Root), Is.LessThan(1e-5f),
                        "Contact roots must stay planted.");
                    compression += Vector2.Dot(back[i].Tip - back[i].Root, Vector2.left);
                    recovery += (back[i].Recovered - back[i].Root).magnitude;
                    rise += back[i].Rise;
                    Assert.That(back[i].Seconds, Is.InRange(.5f, 1.4f));
                }
                Assert.That(compression / back.Length, Is.GreaterThan(.12f),
                    "A backward step should press tips along travel, not the toe.");
                Assert.That(recovery / back.Length, Is.LessThan(.12f),
                    "Released tips should rise near their own roots.");
                Assert.That(rise / back.Length, Is.GreaterThan(.09f));
            }
            finally
            {
                if (batch != null) Call(batch, "Dispose");
                if (ledger != null) ledger.Destroy();
                UnityEngine.Object.DestroyImmediate(root);
                reduced.GetSetMethod(true).Invoke(null, new object[] { old });
            }
        }
    }
}
