using NUnit.Framework;

namespace Roguehalla.Client.Tests
{
    /// <summary>Colour swatches used to have no sculpted image in the collection.</summary>
    public sealed class SculptedWardrobeOracleTests
    {
        [Test]
        public void CrimsonHasAnImageOfTheFittedChampion()
        {
            var sprite = HubArtworkAssets.EquipmentPreview("skin-crimson");
            Assert.IsNotNull(sprite, "Show the fitted champion for the crimson skin");
            Assert.GreaterOrEqual(sprite.rect.width, 100);
            Assert.GreaterOrEqual(sprite.rect.height, 100);
        }
    }
}
