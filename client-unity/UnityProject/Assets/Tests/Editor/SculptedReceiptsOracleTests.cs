using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using UnityEngine;
using UnityEngine.UI;

namespace Roguehalla.Client.Tests
{
    /// <summary>Only the received Wish and chest may own marks. Controls keep their original hit areas.</summary>
    public sealed class SculptedReceiptsOracleTests
    {
        [Test] public void ReadyDoesNotSurviveSwitchingElement()
        {
            var motion = new WishTileMotion();
            var w = new WishView { Ability = AbilityId.Blaze, ReadyAt = 2000, Charges = 1, MaxCharges = 1 };
            motion.Observe(w, 1850, 1f);
            motion.Observe(w, 2000, 1.15f);
            Assert.Greater(motion.ReadyPulse(1.25f), .1f);
            w.Ability = AbilityId.LastStand;
            motion.Observe(w, 2100, 1.25f);
            Assert.AreEqual(0, motion.ReadyPulse(1.26f), "The previous Wish is no longer displayed");
        }

        [Test] public void AJustSpentChargeClearsTheReadyBrush()
        {
            var motion = new WishTileMotion();
            var w = new WishView { Ability = AbilityId.Blaze, ReadyAt = 4000, Charges = 1, MaxCharges = 1 };
            motion.Observe(w, 3900, 2f);
            motion.Observe(w, 4000, 2.1f);
            w.Charges = 0;
            motion.Observe(w, 4150, 2.25f);
            Assert.Greater(motion.Flash(2.3f), 0f);
            Assert.AreEqual(0, motion.ReadyPulse(2.3f), "A cast flash cannot also say the last charge is ready");
        }

        [Test] public void TheWishAndThreeChestChoicesHaveTheirOwnNonInteractivePaperMarks()
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
            var mode = typeof(Bootstrap).GetProperty("UseSculpture", BindingFlags.Static | BindingFlags.NonPublic);
            var previous = (bool)mode.GetValue(null);
            var root = new GameObject("Receipt coverage", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
            try
            {
                mode.SetValue(null, true);
                var settings = root.AddComponent<ShowcaseSettings>();
                typeof(ShowcaseSettings).GetField("_textScale", flags).SetValue(settings, 1f);
                var hud = root.AddComponent<MatchHud>();
                typeof(MatchHud).GetField("_showcaseSettings", flags).SetValue(hud, settings);
                typeof(MatchHud).GetField("_root", flags).SetValue(hud, root.transform);
                foreach (var name in new[] { "CreateCombatHud", "CreateChestPanel" })
                    typeof(MatchHud).GetMethod(name, flags).Invoke(hud, null);
                void Check(Transform parent, string key)
                {
                    var mark = parent.Find(key);
                    Assert.NotNull(mark, key);
                    var image = mark.GetComponent<Image>();
                    Assert.NotNull(image);
                    Assert.False(image.raycastTarget, key);
                    Assert.IsFalse(image.enabled, "No mark before the first delivered fact");
                }
                Check((RectTransform)typeof(MatchHud).GetField("_wishTile", flags).GetValue(hud), "WishReadyInk");
                var options = (Button[])typeof(MatchHud).GetField("_options", flags).GetValue(hud);
                Assert.AreEqual(3, options.Length);
                foreach (var button in options)
                {
                    Check(button.transform, "DealInk");
                    Check(button.transform, "ReceiptInk");
                    Assert.IsTrue(button.targetGraphic.raycastTarget);
                }
                Check(((Button)typeof(MatchHud).GetField("_skip", flags).GetValue(hud)).transform, "SkipInk");
            }
            finally
            {
                Object.DestroyImmediate(root);
                mode.SetValue(null, previous);
            }
        }
    }
}
