using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    /// <summary>Each world badge must carry the HUD mark at world density, including the two-icon case.</summary>
    public sealed class SculptedEmblemsOracleTests
    {
        [Test]
        public void NineCampRewardsMatchTheTintableStatSlotsAndFitInTheBadgeRow()
        {
            var keys = new[] { "ad", "ap", "damage", "attackSpeed", "leech", "health", "armor", "mr", "speed" };
            var seen = new HashSet<Rect>();
            for (int i = 0; i < keys.Length; i++)
            {
                string key = keys[i];
                var mark = CampRespawnLabels.Art(key);
                Assert.NotNull(mark, key);
                Assert.AreEqual("Assets/Resources/InkHud/Stats.png", AssetDatabase.GetAssetPath(mark.texture), key);
                Assert.AreEqual(new Rect(63 + i * 112, 6, 50, 50), mark.rect, key);
                Assert.IsTrue(seen.Add(mark.rect), key);
                Assert.AreEqual(new Vector2(25, 25), mark.pivot, key);
                // World labels use a .55 scale and a .62 centre spacing. HUD density would shrink these to .1375.
                Assert.That(mark.bounds.size.x * .55f, Is.InRange(.54f, .62f), key);
                Assert.AreEqual(mark.bounds.size.x, mark.bounds.size.y, key);
                Assert.AreSame(mark, CampRespawnLabels.Art(key), key);
            }
        }

        [Test]
        public void ChestAndUnknownIconsStillUseTheirOwnFallbacks()
        {
            Assert.NotNull(IndicatorArt.Get("crate"));
            Assert.AreSame(IndicatorArt.Get("crate"), CampRespawnLabels.Art("chest"));
            var unknown = MythicUi.GlyphSprite(MythicGlyph.Axe);
            Assert.AreSame(unknown, CampRespawnLabels.Art("attack"));
            Assert.AreSame(unknown, CampRespawnLabels.Art(null));
        }
    }
}
