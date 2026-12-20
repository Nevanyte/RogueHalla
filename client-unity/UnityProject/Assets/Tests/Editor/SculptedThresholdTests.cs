using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using GatePlan = Roguehalla.Client.Tests.SculptedThresholdOracleTests;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedThresholdTests
    {
        const BindingFlags Hidden = BindingFlags.NonPublic | BindingFlags.Instance;

        static MeshRenderer Find(RegionRelief scene, string name) =>
            scene.Root.GetComponentsInChildren<MeshRenderer>(true).SingleOrDefault(r => r.name == name);

        [Test]
        public void MismatchedPlanNeverGetsACrossing()
        {
            using var scene = GatePlan.Build(GatePlan.Plan(false));
            Assert.False(scene.HasArena);
            Assert.IsNull(Find(scene, "Grand/Thresholds"));
        }

        [Test]
        public void BothSidesOfTheLockKeepExactlySixteenThresholdStones()
        {
            var map = GatePlan.Plan();
            var original = (byte[])map.Tiles.Clone();
            using var scene = GatePlan.Build(map);
            var crossing = Find(scene, "Grand/Thresholds");
            var mesh = crossing.GetComponent<MeshFilter>().sharedMesh;
            var expected = new HashSet<Vector2Int>();
            foreach (var gate in map.Coliseum.Gates)
            foreach (var c in gate.Tiles) expected.Add(new Vector2Int(c.X, c.Y));
            Assert.AreEqual(16, expected.Count);
            var points = mesh.vertices;
            var triangles = mesh.triangles;
            var reached = new HashSet<Vector2Int>();
            for (int i = 0; i < triangles.Length; i += 3)
            {
                var a = points[triangles[i]];
                var b = points[triangles[i + 1]];
                var c = points[triangles[i + 2]];
                Assert.Greater(Vector3.Cross(b - a, c - a).y, 0);
                Vector2Int Tile(Vector3 p) => new Vector2Int(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.z));
                Assert.AreEqual(Tile(a), Tile(b));
                Assert.AreEqual(Tile(a), Tile(c));
                reached.Add(Tile(a));
            }
            Assert.IsTrue(expected.SetEquals(reached));
            Assert.Less(mesh.bounds.max.y, .05f);
            Assert.LessOrEqual(triangles.Length / 3, 320);
            foreach (bool locked in new[] { false, true, false })
            {
                scene.SetLocked(locked);
                Assert.IsTrue(crossing.gameObject.activeInHierarchy);
                foreach (char side in "NESW")
                {
                    string key = "Grand/Gate_" + side;
                    Assert.AreEqual(locked, Find(scene, key + "_Shut").gameObject.activeSelf);
                    Assert.AreEqual(!locked, Find(scene, key + "_Leaves").gameObject.activeSelf);
                    Assert.True(Find(scene, key + "_Dressing").gameObject.activeSelf);
                }
            }
            CollectionAssert.AreEqual(original, map.Tiles);
        }

        [Test]
        public void TheCameraClearsOnlyTheOverlappingNorthOrSouthSpan()
        {
            using var scene = GatePlan.Build(GatePlan.Plan());
            var groups = (IList)typeof(RegionRelief).GetField("_roofs", Hidden).GetValue(scene);
            Assert.AreEqual(2, groups.Count);
            foreach (object group in groups)
            {
                var t = group.GetType();
                var cover = t.GetField("Shape", Hidden).GetValue(group);
                var pieces = (IList)t.GetField("Parts", Hidden).GetValue(group);
                Assert.AreEqual(2, pieces.Count);
                var name = ((MeshRenderer)pieces[0]).name;
                int y = name.StartsWith("Grand/Gate_N_") ? 6 : 41;
                bool Test(float x, float ty) => (bool)cover.GetType().GetMethod("Covers")
                    .Invoke(cover, new object[] { x, ty });
                Assert.True(Test(24, y - 3));
                Assert.False(Test(24, y + 1.8f));
                Assert.False(Test(24, 24));
                Assert.False(Test(30, y - 3));
            }
        }
    }
}
