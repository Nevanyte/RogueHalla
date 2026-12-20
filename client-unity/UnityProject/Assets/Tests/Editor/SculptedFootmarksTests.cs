using System.Linq;
using NUnit.Framework;
using Roguehalla.Net;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    /// <summary>The optional stroke can neither move a marker nor change the supplied foot box.</summary>
    public sealed class SculptedFootmarksTests
    {
        [TestCase(false)]
        [TestCase(true)]
        public void EveryPresentationKeepsTheDeliveredFeetAndOriginalShape(bool enabled)
        {
            var root = new GameObject("Footprint study");
            bool previous = SpriteOutline.Enabled;
            var cast = new SpriteActorPresenter(root.transform, Resources.Load<ShowcaseCatalog>("Showcase/Catalog"));
            try
            {
                cast.EnableSculpture();
                SpriteOutline.Enabled = enabled;
                for (int i = 0; i < 6; i++)
                {
                    float east = 320 + i * 14, south = 340 + i * 9;
                    float hx = 10 + i, hy = 6 + i * .5f;
                    FactionId? faction = i == 5 ? (FactionId?)null : (FactionId)i;
                    cast.Begin();
                    cast.Present(1, east, south, i * .8f, 85, faction, ActorStatus.Alive, WeaponId.Fists,
                        ActorKind.Player, null, 0, 0, true, footHx: hx, footHy: hy);
                    cast.End();
                    var all = root.GetComponentsInChildren<SpriteRenderer>(true);
                    var mark = all.Single(r => r.name == "Faction footprint");
                    var stroke = all.Single(r => r.name == "Faction footprint outline");
                    Assert.AreSame(FactionIndicators.GetFootprint(i), mark.sprite);
                    Assert.That(mark.transform.position, Is.EqualTo(ArenaView.WorldPoint(east, south)));
                    var size = mark.transform.lossyScale;
                    Assert.That(size.x * .72f, Is.EqualTo(2 * hx * ArenaView.Scale).Within(.0001f));
                    Assert.That(size.y * .72f, Is.EqualTo(2 * hy * ArenaView.Scale * ArenaView.GroundSquash).Within(.0001f));
                    Assert.IsTrue(mark.enabled);
                    Assert.AreEqual(enabled, stroke.enabled);
                    Assert.AreEqual(mark.transform, stroke.transform.parent);
                }
            }
            finally
            {
                SpriteOutline.Enabled = previous;
                cast.DisposeSculpture();
                Object.DestroyImmediate(root);
            }
        }
    }
}
