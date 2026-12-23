using NUnit.Framework;
using Roguehalla.Client;

namespace Roguehalla.Net.Tests
{
    /// <summary>P-WORLD-SHARP-1: how many samples a pixel gets on each level.</summary>
    public class SharpPictureTests
    {
        [TearDown] public void Reset() { Quality.Reset(); }

        [TestCase(ShowcaseQuality.Low, 1, false)]
        [TestCase(ShowcaseQuality.Medium, 2, false)]
        [TestCase(ShowcaseQuality.High, 4, true)]
        [TestCase(ShowcaseQuality.Ultra, 4, true)]
        public void EachLevelHasItsEdgeSmoothing(ShowcaseQuality level, int samples, bool smooth)
        {
            var row = QualityTable.For(level);
            Assert.That(row.Samples, Is.EqualTo(samples)); Assert.That(row.SmoothEdges, Is.EqualTo(smooth));
        }

        [Test]
        public void AnOverrideOfAnotherEffectKeepsTheEdgeSmoothing()
        {
            Quality.Set(ShowcaseQuality.High, new QualityOverrides { Bloom = false, RenderScale = .8f });
            Assert.That(Quality.Row.Samples, Is.EqualTo(4)); Assert.That(Quality.Row.SmoothEdges, Is.True);
        }
    }
}
