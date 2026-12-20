using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedAttackinkImpactOracleTests
    {
        [Test]
        public void TheInkHoldDoesNotPaintThroughTheInvertedFigure()
        {
            var root = new GameObject("White silhouette");
            try
            {
                using var ink = new InkCanvas(root.transform, false, 1530);
                const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Instance;
                var recipient = typeof(InkCanvas).GetMethod("Recipient", flags);
                var point = new Vector3(4, -6, 0);
                ink.Begin(false, false);
                Assert.IsTrue((bool)recipient.Invoke(ink,
                    new object[] { InkMove.Critical, (byte)0, point - Vector3.up, point, .17f, 0f, 1f, 3, 44u }));
                var data = (Vector3[])typeof(InkCanvas).GetField("_position", flags).GetValue(ink);
                var n = ink.Used;
                Assert.Greater(n, 0);
                float radius = data.Take(n).Min(v => (v - point).magnitude);
                Assert.Greater(radius, .24f, "The strongest key needs clear paper at the body anchor.");
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
}
