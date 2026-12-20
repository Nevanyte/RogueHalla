using System.IO;
using NUnit.Framework;
using Roguehalla.Net;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedSigilsOracleTests
    {
        [Test]
        public void SmallBowHasAContinuousShaftThroughTheCentreOfItsCut()
        {
            var rect = MatchInkArt.Weapon(WeaponId.Bow).rect;
            var source = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                var file = Path.Combine(Application.dataPath, "Resources/MatchInk/strokes.png");
                Assert.IsTrue(ImageConversion.LoadImage(source, File.ReadAllBytes(file)));
                var pixels = source.GetPixels32();
                int shaft = 0;
                for (int y = 60; y < 68; y++)
                    for (int x = 18; x < 110; x++)
                        if (pixels[((int)rect.y + y) * source.width + (int)rect.x + x].a > 128) shaft++;
                Assert.That(shaft, Is.GreaterThan(8 * 80), "Retain the shaft at the 12-pixel overhead scale");
            }
            finally { Object.DestroyImmediate(source); }
        }
    }
}
