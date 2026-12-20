// Optional oracle. Copy to Tests/Editor only for the baseline or candidate check.
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net.Ui;
using TMPro;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class CompactCombatFailingOracle
    {
        [Test]
        public void SmallWindowWishKeyHasAtLeastEightCssPixelsOfType()
        {
            var canvas = new GameObject("Oracle canvas", typeof(RectTransform), typeof(Canvas));
            var owner = new GameObject("Oracle HUD");
            var theme = UiTheme.Current; UiTheme.Current = UiTheme.Placeholder();
            try
            {
                var hud = owner.AddComponent<MatchHud>();
                const BindingFlags f = BindingFlags.Instance | BindingFlags.NonPublic;
                typeof(MatchHud).GetField("_root", f).SetValue(hud, canvas.GetComponent<RectTransform>());
                foreach (string name in new[] { "EnsureStage", "CreateTopAndToastPills", "CreateLegacyChrome", "CreateCombatHud" })
                    typeof(MatchHud).GetMethod(name, f).Invoke(hud, null);
                var viewport = HudLayout.Viewport(640, 400);
                typeof(MatchHud).GetField("_viewport", f).SetValue(hud, viewport);
                var bar = (RectTransform)typeof(MatchHud).GetField("_weaponBar", f).GetValue(hud);
                bar.localScale = new Vector3(.6f, .6f, 1);
                // The public frame path also runs the candidate reflow when installed.
                var reflow = typeof(MatchHud).GetMethod("FitCompactCombatStrip", f);
                reflow?.Invoke(hud, null);
                var label = bar.Find("WishTile/Key/Label").GetComponent<TMP_Text>();
                Assert.That(label.fontSize * viewport.Scale * bar.localScale.x, Is.GreaterThanOrEqualTo(8f),
                    "640px window: the rendered key needs at least 8 CSS pixels of type");
            }
            finally { Object.DestroyImmediate(owner); Object.DestroyImmediate(canvas); UiTheme.Current = theme; }
        }
    }
}
