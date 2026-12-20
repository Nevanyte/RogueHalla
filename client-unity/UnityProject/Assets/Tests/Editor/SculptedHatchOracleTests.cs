using NUnit.Framework;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using UnityEngine;
using UnityEngine.Rendering;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedHatchOracleTests : ObservedField
    {
        [Test]
        public void AnAlreadyHatchingEggHasAnArticulatedShellOnItsFirstVisibleFrame()
        {
            Sight = false;
            Feed("Props", new[] { new PropView
            {
                Handle = new PickupHandle(46), Kind = PropAppearance.RebirthEgg,
                Hatching = true, X = 78, Y = 110
            } });
            Draw();
            CollectionAssert.AreEquivalent(new[] { "Focus", "RebirthEgg" }, Names());
            var egg = Find("RebirthEgg");
            Near(egg.transform.position, ArenaView.WorldPoint(78, 110));
            Assert.IsTrue(egg.sharedMesh.HasVertexAttribute(VertexAttribute.TexCoord0),
                "The ink rim and each shell fragment must share an opening axis");
            var arc = Ink(egg, "_Hatch");
            Assert.That(arc.x, Is.GreaterThan(.8f));
            Assert.AreEqual(1f, arc.x * arc.x + arc.y * arc.y, .001f);
        }
    }
}
