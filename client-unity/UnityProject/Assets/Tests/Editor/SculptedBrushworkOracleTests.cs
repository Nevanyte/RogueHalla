using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net.Ui;
using UnityEngine;
using UnityEngine.UI;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedBrushworkOracleTests
    {
        [Test]
        public void TheInkBehindTheTimerFollowsTheVisibleNumberWithoutTakingInput()
        {
            var selection = typeof(Bootstrap).GetProperty("UseSculpture", BindingFlags.Static | BindingFlags.NonPublic);
            var before = selection.GetValue(null);
            var canvas = new GameObject("Painted controls", typeof(RectTransform), typeof(Canvas));
            try
            {
                selection.SetValue(null, true);
                var tile = new AbilityTile(canvas.transform, "Action", HudRegions.AbilityElement(4),
                    34f, "Shift", canvas.transform);
                var clock = tile.Root.Find("Seconds/InkClock");
                var key = tile.Root.Find("Key/InkShortcut");
                Assert.That(clock, Is.Not.Null, "The numerical cooldown needs its painted ground.");
                Assert.That(key, Is.Not.Null);
                Assert.That(clock.GetComponent<Graphic>().raycastTarget, Is.False);
                Assert.That(key.GetComponent<Graphic>().raycastTarget, Is.False);
                Assert.That(clock.gameObject.activeSelf, Is.False);
                tile.Show(new AbilityFace(AbilityPhase.Cooling, .5f, 3, 2, -1f), "", "Shift");
                Assert.That(clock.gameObject.activeSelf, Is.True);
                Assert.That(tile.SecondsLabel.text, Is.EqualTo("3"));
                tile.Show(AbilityFace.Empty, "", "Shift");
                Assert.That(clock.gameObject.activeSelf, Is.False);
                Assert.That(tile.SecondsLabel.text, Is.Empty);
            }
            finally
            {
                Object.DestroyImmediate(canvas);
                selection.SetValue(null, before);
            }
        }
    }
}
