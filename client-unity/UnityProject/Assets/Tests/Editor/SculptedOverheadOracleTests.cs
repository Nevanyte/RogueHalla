using NUnit.Framework;
using Roguehalla.Net.Ui;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedOverheadOracleTests
    {
        [Test]
        public void ConcurrentBodyMarksUseSeparateCentredCutsOfOnePaintedPage()
        {
            ShowcaseSprites.Initialize();
            var actor = new GameObject("Overlapping effects");
            try
            {
                var overhead = new OverheadIndicators(actor.transform);
                overhead.Update(new OverheadIndicators.Facts
                {
                    Order = 2000, HeadY = 1.68f, BarY = 1.8f, HpPct = 100,
                    Effects = Indicators.Casting | Indicators.LastStand | Indicators.Untargetable
                });
                Texture2D atlas = null;
                var occupied = new System.Collections.Generic.HashSet<Rect>();
                foreach (string name in new[] { "Status cast", "Status faststand", "Status dashring" })
                {
                    var image = actor.transform.Find(name).GetComponent<SpriteRenderer>();
                    Assert.That(image.enabled, Is.True, name);
                    var sprite = image.sprite;
                    Assert.That(sprite, Is.Not.Null, name);
                    if (atlas == null) atlas = sprite.texture;
                    Assert.That(sprite.texture, Is.SameAs(atlas), name);
                    Assert.That(sprite.rect.size, Is.EqualTo(new Vector2(128, 128)), name);
                    Assert.That(sprite.pivot, Is.EqualTo(new Vector2(64, 64)), name);
                    Assert.That(sprite.pixelsPerUnit, Is.EqualTo(128), name);
                    Assert.That(occupied.Add(sprite.rect), Is.True, name);
                }
                Assert.That(atlas, Is.SameAs(Resources.Load<Texture2D>("MatchInk/marks")));
            }
            finally { Object.DestroyImmediate(actor); }
        }
    }
}
