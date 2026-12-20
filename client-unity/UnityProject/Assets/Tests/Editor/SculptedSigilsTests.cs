using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedSigilsTests
    {
        [Test]
        public void DistinctShapesStayInTheSixExistingPaddedCells()
        {
            var source = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                string path = Path.Combine(Application.dataPath, "Resources/MatchInk/strokes.png");
                Assert.That(ImageConversion.LoadImage(source, File.ReadAllBytes(path)), Is.True);
                var pixels = source.GetPixels32();
                var seen = new HashSet<Sprite>();
                var shapes = new List<HashSet<int>>();
                for (int i = 0; i < 6; i++)
                {
                    var mark = MatchInkArt.Weapon((WeaponId)i);
                    Assert.IsTrue(seen.Add(mark));
                    Assert.AreSame(mark, MatchInkArt.Weapon((WeaponId)i));
                    Assert.AreEqual(new Rect(128 * (i % 4), 384 - 128 * (i / 4), 128, 128), mark.rect);
                    var shape = new HashSet<int>();
                    int pad = (int)mark.rect.width;
                    for (int y = 0; y < 128; y++)
                    for (int x = 0; x < 128; x++)
                    {
                        int index = ((int)mark.rect.y + y) * source.width + (int)mark.rect.x + x;
                        if (pixels[index].a < 128) continue;
                        shape.Add(y * 128 + x);
                        pad = Mathf.Min(pad, Mathf.Min(Mathf.Min(x, 127 - x), Mathf.Min(y, 127 - y)));
                    }
                    Assert.That(pad, Is.GreaterThanOrEqualTo(2));
                    Assert.That(shape.Count, Is.InRange(3800, 7600));
                    foreach (var prior in shapes)
                    {
                        var different = new HashSet<int>(shape);
                        different.SymmetricExceptWith(prior);
                        Assert.That(different.Count, Is.GreaterThan(2000), "Distinct ink silhouettes");
                    }
                    shapes.Add(shape);
                }
            }
            finally { Object.DestroyImmediate(source); }
        }

        [Test]
        public void WornBarsKeepOneSharedFillAndTheExactUnitRect()
        {
            var root = new GameObject("Sigil test");
            SpriteRenderer Part()
            {
                var part = new GameObject("Strip");
                part.transform.SetParent(root.transform, false);
                return part.AddComponent<SpriteRenderer>();
            }
            try
            {
                var bed = Part(); var hp = Part(); var layer = Part();
                var ink = typeof(MatchInkArt).Assembly.GetType("Roguehalla.Client.ActorOverheadInk", true);
                var bars = ink.GetMethod("Bars", BindingFlags.Static | BindingFlags.NonPublic);
                Assert.IsNotNull(bars);
                hp.color = Color.red;
                layer.color = Color.cyan;
                hp.transform.localScale = new Vector3(.37f, .125f, 1);
                bars.Invoke(null, new object[] { bed, hp, layer, true });
                Assert.AreSame(hp.sprite, layer.sprite);
                Assert.AreNotSame(hp.sprite, bed.sprite);
                Assert.AreEqual(Vector3.zero, bed.sprite.bounds.center);
                Assert.AreEqual(1f, hp.sprite.bounds.size.x);
                Assert.AreEqual(1f, bed.sprite.bounds.size.y);
                Assert.AreEqual(hp.sprite.bounds, bed.sprite.bounds);
                Assert.AreEqual(.37f, hp.bounds.size.x, .001f);
                Assert.AreEqual(.125f, hp.bounds.size.y, .001f);
                Assert.AreEqual(Color.red, hp.color);
                Assert.AreEqual(Color.cyan, layer.color);
                var paint = hp.sprite;
                bars.Invoke(null, new object[] { bed, hp, layer, true });
                Assert.AreSame(paint, hp.sprite);
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
}
