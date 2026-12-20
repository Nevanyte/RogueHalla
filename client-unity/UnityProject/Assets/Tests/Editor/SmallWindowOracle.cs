using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net.Ui;
using TMPro;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class SmallWindowOracle
    {
        [TestCase(640, 400, 1f)]
        [TestCase(640, 400, 1.5f)]
        [TestCase(960, 600, 1.37f)]
        public void FoldMakesRoomForTheActionKeysAndInventory(int w, int h, float textScale)
        {
            var canvas = new GameObject("Review canvas", typeof(RectTransform), typeof(Canvas));
            var owner = new GameObject("Review HUD");
            var saved = UiTheme.Current; UiTheme.Current = UiTheme.Placeholder();
            var art = typeof(Bootstrap).GetProperty("UseSculpture", BindingFlags.Static | BindingFlags.NonPublic);
            var start = art.GetValue(null);
            try
            {
                art.SetValue(null, true);
                var hud = owner.AddComponent<MatchHud>();
                const BindingFlags f = BindingFlags.Instance | BindingFlags.NonPublic;
                void Call(string name, params object[] args) => typeof(MatchHud).GetMethod(name, f).Invoke(hud, args);
                RectTransform Box(string name) => (RectTransform)typeof(MatchHud).GetField(name, f).GetValue(hud);
                typeof(MatchHud).GetField("_root", f).SetValue(hud, canvas.GetComponent<RectTransform>());
                foreach (string name in new[] { "EnsureStage", "CreateTopAndToastPills", "CreateLegacyChrome", "CreateCombatHud" })
                    Call(name);
                var viewport = HudLayout.Viewport(w, h);
                var bar = Box("_weaponBar");
                Call("ApplyLegacyViewport", viewport);
                Call("FoldChampion", true, false);
                Call("FitCompactCombatStrip");
                var panel = Box("_championHud");
                float factor = viewport.Scale * bar.localScale.x;
                Assert.That(factor, Is.GreaterThanOrEqualTo(.64f), "folded stage");
                Assert.That(12 + panel.sizeDelta.x + 7.9f, Is.LessThanOrEqualTo(viewport.UiWidth / 2 - bar.sizeDelta.x * bar.localScale.x / 2));
                foreach (var fit in bar.GetComponentsInChildren<MythicTextScale>(true)) fit.Apply(textScale);
                foreach (var path in new[] { "WishTile/Key/Label", "QuestSpell1/Key/Label", "QuestSpell2/Key/Label",
                    "Consumables/Potion/Key/Label", "Consumables/Potion/Count/Label", "Consumables/Wind/Text/Label" })
                {
                    var text = bar.Find(path).GetComponent<TMP_Text>();
                    Assert.That(text.fontSize * factor, Is.GreaterThanOrEqualTo(9.5f), path + " pixels");
                    if (path.EndsWith("Key/Label")) Assert.That(text.horizontalAlignment, Is.EqualTo(HorizontalAlignmentOptions.Center), path);
                }
                Call("FoldChampion", false, false);
                Assert.That(panel.sizeDelta.x, Is.EqualTo(HudLayout.ChampionWidth(viewport.UiWidth, viewport.Narrow)));
                Call("FoldChampion", true, false);
                Assert.That(viewport.Scale * bar.localScale.x, Is.EqualTo(factor).Within(.001f));
            }
            finally
            {
                Object.DestroyImmediate(owner); Object.DestroyImmediate(canvas); UiTheme.Current = saved;
                art.SetValue(null, start);
            }
        }
    }
}
