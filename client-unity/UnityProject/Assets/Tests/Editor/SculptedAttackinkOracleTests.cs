using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net.Ui;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedAttackinkOracleTests
    {
        const BindingFlags Inside = BindingFlags.NonPublic | BindingFlags.Public;

        [Test]
        public void AnOrbHasTwoFilamentsThatChangeHeightBehindTheDeliveredHead()
        {
            var root = new GameObject("Spell path");
            try
            {
                using var ink = new InkCanvas(root.transform, true, 0);
                var wake = typeof(InkCanvas).GetMethod("Wake", Inside | BindingFlags.Instance);
                ink.Begin(false, false);
                wake.Invoke(ink, new object[] { false, Vector3.zero, 0f, .14f, 0, 11u });
                var pos = (Vector3[])typeof(InkCanvas).GetField("_position", Inside | BindingFlags.Instance).GetValue(ink);
                var trail = pos.Take(ink.Used).ToArray();
                Assert.IsNotEmpty(trail);
                Assert.That(trail.Max(p => p.x), Is.LessThan(0), "Keep the delivered projectile at the front.");
                Assert.That(trail.Min(p => p.y), Is.LessThan(-.09f), "The lower strand must turn under the bolt.");
                Assert.That(trail.Max(p => p.y), Is.GreaterThan(.09f), "The upper strand must turn over the bolt.");
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void AWindupKeepsTheOriginalPerimeterAndAddsTwoTaperedInteriorMarks()
        {
            var root = new GameObject("Sweep");
            var mode = typeof(Bootstrap).GetProperty("UseSculpture", Inside | BindingFlags.Static);
            var prior = mode.GetValue(null);
            var rows = (Dictionary<byte, WeaponShape>)typeof(WeaponShapes).GetField("Rows", Inside | BindingFlags.Static).GetValue(null);
            var keep = new List<WeaponShape>(rows.Values);
            try
            {
                mode.SetValue(null, true);
                WeaponShapes.Set(new[] { new WeaponShape { Weapon = 0, Kind = 1, Reach = 112, HalfArc = .72f } });
                var zone = new HitZonePresenter(root.transform, id => id == 7, "");
                zone.Position = (uint id, out float x, out float y) => { x = 112; y = 116; return true; };
                Assert.IsTrue(zone.Windup(7, 0, .67f, 330, 1));
                zone.Tick(1.13f, false);
                var mesh = root.GetComponentInChildren<MeshFilter>().sharedMesh;
                const int perimeterEnd = 1 + 3 * 25 + 2 * (2 * 25 + 8);
                var wash = mesh.colors32.Skip(perimeterEnd).ToArray();
                Assert.AreEqual(2 * 13 * 3, wash.Length, "Keep the original fan and both outlines.");
                Assert.That(wash.Count(c => c.a != 0), Is.EqualTo(22));
                Assert.That(wash.Max(c => c.a), Is.LessThanOrEqualTo(20));
            }
            finally
            {
                mode.SetValue(null, prior);
                WeaponShapes.Set(keep);
                Object.DestroyImmediate(root);
            }
        }
    }
}
