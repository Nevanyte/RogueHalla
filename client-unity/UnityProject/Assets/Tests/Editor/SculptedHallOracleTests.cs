using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedHallOracleTests
    {
        [Test]
        public void EachNativeLaunchButtonHasItsOwnPaintedSprite()
        {
            var art = new HashSet<(Texture2D, Rect)>();
            foreach (LaunchIcon action in Enum.GetValues(typeof(LaunchIcon)))
            {
                var icon = LaunchIcons.Sprite(action);
                Assert.That(icon, Is.Not.Null, action.ToString());
                var path = AssetDatabase.GetAssetPath(icon.texture);
                Assert.That(path, Does.StartWith("Assets/Resources/PaperHall/"),
                    action + " is still being drawn by the procedural launch fallback");
                Assert.That(art.Add((icon.texture, icon.rect)), Is.True, "Repeated launch symbol for " + action);
                Assert.That(icon.rect.width, Is.GreaterThanOrEqualTo(LaunchIcons.Cell));
                Assert.That(icon.rect.height, Is.GreaterThanOrEqualTo(LaunchIcons.Cell));
                Assert.That(LaunchIcons.Sprite(action), Is.SameAs(icon));
            }
        }
    }
}
