using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    // Reflection keeps the packet's original red test compilable on the incoming client.
    public sealed class ThunderbrushOracleTests
    {
        static Type Contract(string name)
        {
            var type = typeof(WishFxPresenter).Assembly.GetType("Roguehalla.Client." + name);
            Assert.NotNull(type, "Missing combat art contract " + name);
            return type;
        }

        [Test]
        public void OnlyExactActualOwnerNoticesCanStartQuestArt()
        {
            var read = Contract("MoveBook").GetMethod("OwnerNotice", new[] { typeof(string) });
            Assert.NotNull(read);
            string Decode(string line) => read.Invoke(null, new object[] { line }).ToString();
            var names = new HashSet<string>();
            foreach (string spell in new[] { "Warden's Cage", "Hook", "Shoulder Charge", "Tornado", "Turret",
                     "Rebirth Egg", "Warhorn", "Smite", "Spell Shield", "Forget-Me-Not Seed", "Swap-Stick",
                     "Lantern Ward", "Cleanse", "Scout Falcon", "Stasis", "Bolas", "WallBuster", "BlindRage", "StillMind" })
            {
                Assert.IsTrue(names.Add(Decode("Used " + spell)), spell);
                Assert.AreEqual("None", Decode("Reward received: " + spell));
            }
            foreach (string reward in new[] { "Crown Power", "The Bargain", "Trade Up", "Chef's Kiss", "Feed or Hunt", "Warm Coat", "Breaker's Helm" })
            {
                Assert.IsTrue(names.Add(Decode("Reward received: " + reward)), reward);
                Assert.AreEqual("None", Decode("Used " + reward));
            }
            Assert.IsFalse(names.Contains("None"));
            Assert.AreEqual("ForgetMeNotSeed", Decode("Seed planted. Cast it again to return."));
            foreach (var other in new[] { null, "", "Used", "Used Hook!", "Used Hook ", "A used Hook", "used Hook", "Used Unknown" })
                Assert.AreEqual("None", Decode(other));
        }

        [Test]
        public void TheBrushProducesSixDistinctWishSilhouettesAndClearsOnAnEmptyFrame()
        {
            var move = Contract("InkMove");
            var canvas = Contract("InkCanvas");
            var root = new GameObject("Wish brush proofs");
            IDisposable pen = null;
            try
            {
                pen = (IDisposable)Activator.CreateInstance(canvas, root.transform, false, 2000);
                var signatures = new HashSet<int>();
                foreach (string ability in new[] { "Blaze", "Freeze", "IceWall", "Swarm", "Trial", "LastStand" })
                {
                    canvas.GetMethod("Begin").Invoke(pen, new object[] { false, false });
                    canvas.GetMethod("Paint").Invoke(pen, new object[] { Enum.Parse(move, ability), Vector3.zero, 0f, .31f, 1f, 0, 3u });
                    canvas.GetMethod("End").Invoke(pen, null);
                    var meshes = root.GetComponentsInChildren<MeshFilter>().Where(f => f.GetComponent<MeshRenderer>().enabled).Select(f => f.sharedMesh).ToArray();
                    Assert.IsNotEmpty(meshes, ability);
                    var points = meshes.SelectMany(m => m.vertices).ToArray();
                    Assert.Greater(points.Length, 40, ability);
                    Assert.IsTrue(points.All(p => p.sqrMagnitude < 1000), ability);
                    Assert.IsTrue(meshes.Any(m => m.colors.Any(c => c.a >= .65f && c.maxColorComponent > .7f)), ability);
                    Assert.IsTrue(signatures.Add(points.Aggregate(17, (h, v) => unchecked(31 * h + v.GetHashCode()))), ability);
                }
                canvas.GetMethod("Begin").Invoke(pen, new object[] { false, false });
                canvas.GetMethod("End").Invoke(pen, null);
                Assert.IsFalse(root.GetComponentsInChildren<MeshRenderer>().Any(r => r.enabled));
            }
            finally
            {
                pen?.Dispose();
                UnityEngine.Object.DestroyImmediate(root);
            }
        }
    }
}
