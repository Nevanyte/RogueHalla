using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net.Protocol;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedGuidanceOracleTests
    {
        const BindingFlags Hidden = BindingFlags.NonPublic | BindingFlags.Instance;

        [Test]
        public void ResultsHaveAVisibleSealOnlyForDeliveredKnownOutcomes()
        {
            var canvas = new GameObject("Result policy", typeof(RectTransform), typeof(Canvas));
            try
            {
                var hud = canvas.AddComponent<MatchHud>();
                typeof(MatchHud).GetField("_root", Hidden).SetValue(hud, canvas.transform);
                typeof(MatchHud).GetMethod("CreateResultsCard", Hidden).Invoke(hud, null);
                var card = canvas.transform.Find("Results/ModalStage/ResultsCard");
                Assert.That(card, Is.Not.Null);
                void Result(byte value) => typeof(MatchHud).GetMethod("ShowResultFacts", Hidden)
                    .Invoke(hud, new object[] { new WireResult { Outcome = value, KilledBy = "<b>Rival</b>" } });
                Result(0);
                var symbol = card.Find("__OutcomeMark");
                Assert.That(symbol, Is.Not.Null, "A delivered victory needs its own result seal.");
                var mark = symbol.GetComponent<Image>();
                Assert.That(mark.enabled && mark.sprite, Is.True);
                Assert.That(mark.raycastTarget, Is.False);
                var won = mark.sprite;
                Result(2);
                Assert.That(mark.sprite, Is.Not.SameAs(won));
                var victim = card.Find("ResultValue4").GetComponent<TMP_Text>();
                Assert.That(victim.richText, Is.False);
                Assert.That(victim.text, Is.EqualTo("<b>Rival</b>"));
                Result(4);
                Assert.That(mark.enabled, Is.False, "An unknown result cannot be the spectator mark.");
                Result(0);
                typeof(MatchHud).GetMethod("ShowResultMessage", Hidden).Invoke(hud, new object[] { "No report" });
                Assert.That(mark.enabled, Is.False);
                Assert.That(victim.gameObject.activeSelf, Is.False);
            }
            finally { Object.DestroyImmediate(canvas); }
        }

        [Test]
        public void SwitchingHelpMovesOneBrushAndKeepsBothTabsUsable()
        {
            var root = new GameObject("Help policy", typeof(RectTransform));
            try
            {
                var help = root.AddComponent<HelpGuideView>();
                help.Initialize(root.transform, () => { });
                help.SetVisible(true);
                for (int i = 0; i < 6; i++)
                {
                    var active = (i & 1) == 0 ? help.ControlsTab : help.MechanicsTab;
                    var other = active == help.ControlsTab ? help.MechanicsTab : help.ControlsTab;
                    var brush = active.transform.Find("__GuidanceTab");
                    Assert.That(brush, Is.Not.Null, "Active help section needs a brush.");
                    Assert.That(brush.gameObject.activeSelf, Is.True);
                    Assert.That(brush.GetComponent<Image>().raycastTarget, Is.False);
                    var inactive = other.transform.Find("__GuidanceTab");
                    Assert.That(inactive == null || !inactive.gameObject.activeSelf, Is.True);
                    Assert.That(other.interactable, Is.True);
                    other.onClick.Invoke();
                }
                Assert.That(help.CurrentTab, Is.EqualTo(HelpGuideTab.Controls));
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
}
