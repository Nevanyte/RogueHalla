using ArenaView = Roguehalla.Client.ArenaView;
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Client;
using Roguehalla.Net;
using Roguehalla.Net.Ui;
using UnityEngine;
using Object = UnityEngine.Object;

public sealed class SculptedAxeReturnOracleTests
{
    const BindingFlags I = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    const BindingFlags S = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    static object Field(object o, string n) => o.GetType().GetField(n, I).GetValue(o);
    static void Set(object o, string n, object value) => o.GetType().GetField(n, I).SetValue(o, value);
    static object Call(object o, string n, params object[] args) => o.GetType().GetMethod(n, I).Invoke(o, args);

    static float Spill(Vector3 p, Transform root, float heading, float chest, WeaponShape shape)
    {
        Vector3 d = p - root.position;
        float c = Mathf.Cos(heading), s = Mathf.Sin(heading);
        float y = -d.y / ArenaView.GroundSquash + chest;
        float u = c * d.x + s * y, v = c * y - s * d.x;
        return Mathf.Max(0, Mathf.Max(Mathf.Abs(v) * Mathf.Cos(shape.HalfArc) -
            u * Mathf.Sin(shape.HalfArc), Mathf.Sqrt(u*u + v*v) - shape.Reach * ArenaView.Scale));
    }

    static Vector3[] Points(BrushFighter rig, WeaponPose stride)
    {
        Transform hand = rig.right;
        return new[] { stride.Tip, hand.TransformPoint(new Vector3(-.43f,.75f,0)),
            hand.TransformPoint(new Vector3(-.19f,1.048f,0)),
            hand.TransformPoint(new Vector3(-.19f,.432f,0)) };
    }

    static void Present(object figure, float now, float aim, bool reduced, float hidden)
    {
        var method = figure.GetType().GetMethod("Present", I);
        var hands = Activator.CreateInstance(method.GetParameters()[12].ParameterType);
        method.Invoke(figure, new object[] { now, aim, (WeaponId?)WeaponId.Axe, false, false,
            reduced, 2000, 1f, hidden, Color.white, 1f, -1f, hands });
    }

    [Test]
    public void MovingAxeReturnPreservesContactAndBothGrips()
    {
        var cacheType = typeof(ArenaView).Assembly.GetType("Roguehalla.Client.SculptureCache", true);
        var actorType = typeof(ArenaView).Assembly.GetType("Roguehalla.Client.SculptedActor", true);
        Assert.That(actorType.GetMethod("AxeReturnFrame", I), Is.Not.Null,
            "P-SCULPTED-AXERETURN-1 is absent");
        var rows = (Dictionary<byte, WeaponShape>)typeof(WeaponShapes).GetField("Rows", S).GetValue(null);
        var saved = new List<WeaponShape>(rows.Values);
        var parent = new GameObject("Axe return oracle");
        object cache = null;
        try
        {
            // Controlled delivered-row fixture, not a claim about live hit results.
            WeaponShapes.Set(new[] { new WeaponShape { Weapon = (byte)WeaponId.Axe,
                Kind = 1, Reach = 112, HalfArc = Mathf.PI / 2 } });
            Assert.That(WeaponShapes.TryGet((byte)WeaponId.Axe, out var shape), Is.True);
            cache = Activator.CreateInstance(cacheType, I, null, new object[] { parent.transform }, null);
            var take = cacheType.GetMethod("Take", I);
            float maxSpineTurn = 0;
            int contactSamples = 0, recoverySamples = 0;
            foreach (string hero in new[] { "Eldra", "Varr", "Moss", "Torven", "Solvi" })
            {
                object baseline = take.Invoke(cache, new object[] { parent.transform, hero, true });
                object candidate = take.Invoke(cache, new object[] { parent.transform, hero, true });
                Assert.That(baseline, Is.Not.Null); Assert.That(candidate, Is.Not.Null);
                var br = (Transform)actorType.GetField("Root", I).GetValue(baseline);
                var cr = (Transform)actorType.GetField("Root", I).GetValue(candidate);
                var bh = (BrushFighter)Field(baseline, "_hero");
                var ch = (BrushFighter)Field(candidate, "_hero");
                var bs = (WeaponPose)Field(baseline, "_stride");
                var cs = (WeaponPose)Field(candidate, "_stride");
                foreach (int ordinal in new[] { 0, 1, 2 })
                foreach (float aim in new[] { 0f, Mathf.PI/2, -Mathf.PI/4 })
                foreach (Vector3 travel in new[] { Vector3.forward, Vector3.right, Vector3.back })
                foreach (bool reduced in new[] { false, true })
                {
                    Call(baseline, "Reset"); Call(candidate, "Reset");
                    br.position = cr.position = Vector3.zero;
                    Call(baseline, "Equip", WeaponId.Axe); Call(candidate, "Equip", WeaponId.Axe);
                    for (int f = -3; f < 0; ++f)
                    {
                        Present(baseline, 20 + f/30f, aim, reduced, .98f);
                        Present(candidate, 20 + f/30f, aim, reduced, 1);
                    }
                    Set(baseline, "_next", ordinal); Set(candidate, "_next", ordinal);
                    Call(baseline, "Cue", InkMove.Axe, aim, 0f, 20f, false);
                    Call(candidate, "Cue", InkMove.Axe, aim, 0f, 20f, false);
                    Quaternion facing = Quaternion.Euler(0, 90 + aim * Mathf.Rad2Deg, 0);
                    for (int f = 0; f <= 6; ++f)
                    {
                        // Reverse in the middle of recovery, without a teleport.
                        Vector3 v = facing * (travel * (f < 5 ? 3.2f : -3.2f));
                        Vector3 delta = new Vector3(v.x, v.z * ArenaView.GroundSquash, 0) / 30f;
                        br.position += delta; cr.position += delta;
                        float now = 20 + f / 30f;
                        // Hidden=.98 suppresses only the optional return in the baseline.
                        Present(baseline, now, aim, reduced, .98f);
                        Present(candidate, now, aim, reduced, 1);
                        Assert.That(Vector3.Distance(br.position, cr.position), Is.LessThan(1e-5f));
                        Assert.That(Vector3.Distance(bs.feet.Right.position, cs.feet.Right.position), Is.LessThan(2e-4f));
                        Assert.That(Vector3.Distance(bs.feet.Left.position, cs.feet.Left.position), Is.LessThan(2e-4f));
                        // Both hands must stay rigidly related to the axe tip. Varr's
                        // authored offhand holds the haft; other offhands counterbalance.
                        Vector3 bt = bs.Tip, ct = cs.Tip;
                        Assert.That(Mathf.Abs(Vector3.Distance(bt,bh.right.position) -
                            Vector3.Distance(ct,ch.right.position)), Is.LessThan(2e-4f));
                        Assert.That(Mathf.Abs(Vector3.Distance(bt,bh.left.position) -
                            Vector3.Distance(ct,ch.left.position)), Is.LessThan(2e-4f));
                        Assert.That(Vector3.Distance(bh.right.InverseTransformPoint(bh.left.position),
                            ch.right.InverseTransformPoint(ch.left.position)), Is.LessThan(2e-4f),
                            "Offhand relationship to the weapon grip changed");
                        Assert.That(Quaternion.Angle(Quaternion.Inverse(bh.right.rotation) * bh.left.rotation,
                            Quaternion.Inverse(ch.right.rotation) * ch.left.rotation), Is.LessThan(.1f),
                            "Offhand rotation relative to the weapon grip changed");
                        float bch = (float)Field(baseline, "BrushChest");
                        float cch = (float)Field(candidate, "BrushChest");
                        var bp = Points(bh, bs); var cp = Points(ch, cs);
                        for (int k = 0; k < bp.Length; ++k)
                        {
                            float before = Spill(bp[k], br, aim, bch, shape);
                            float after = Spill(cp[k], cr, aim, cch, shape);
                            Assert.That(after, Is.LessThanOrEqualTo(before + 3e-5f),
                                hero + " take " + ordinal + " key " + f + " point " + k);
                            if (f <= 2 || reduced)
                                Assert.That(Vector3.Distance(bp[k], cp[k]), Is.LessThan(2e-4f),
                                    "Protected contact / reduced pose changed");
                        }
                        if (f <= 2) ++contactSamples; else ++recoverySamples;
                        maxSpineTurn = Mathf.Max(maxSpineTurn,
                            Quaternion.Angle(bs.chest.rotation, cs.chest.rotation));
                    }
                }
            }
            Assert.That(contactSamples, Is.GreaterThan(0));
            Assert.That(recoverySamples, Is.GreaterThan(0));
            Assert.That(maxSpineTurn, Is.GreaterThan(.01f),
                "No observable travel response survived the guide guard");
        }
        finally
        {
            Object.DestroyImmediate(parent);
            (cache as IDisposable)?.Dispose();
            WeaponShapes.Set(saved);
        }
    }
}
