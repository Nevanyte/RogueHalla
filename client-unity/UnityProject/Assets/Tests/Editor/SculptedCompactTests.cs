using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Client;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public sealed class SculptedCompactTests
{
    const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
    static readonly PropertyInfo Mode = typeof(Bootstrap).GetProperty("UseSculpture", All);
    static readonly FieldInfo Settings = typeof(ShowcaseSettings).GetField("_current", All);
    static readonly FieldInfo Scale = typeof(ShowcaseSettings).GetField("_textScale", All);

    [TestCase(1f)]
    [TestCase(2f)]
    public void CounterRailSurvivesRepeatedResizingAndTextChanges(float ratio)
    {
        var canvas = new GameObject("Map", typeof(RectTransform), typeof(Canvas));
        var stage = new GameObject("HUD", typeof(RectTransform));
        var host = new GameObject("Offline settings");
        host.SetActive(false);
        var driver = host.AddComponent<TacticalMapController>();
        var prefs = host.AddComponent<ShowcaseSettings>();
        var saved = Settings.GetValue(null);
        bool old = (bool)Mode.GetValue(null);
        try
        {
            Mode.SetValue(null, true);
            Settings.SetValue(null, prefs);
            Scale.SetValue(prefs, 1f);
            stage.transform.SetParent(canvas.transform, false);
            var hud = stage.AddComponent<HudStage>();
            hud.Apply(750, 444, ratio, 1);
            driver.Initialize(host.AddComponent<MatchClient>(), canvas.transform, null, stage.transform);
            var type = typeof(TacticalMapController);
            var layout = type.GetMethod("ApplyLayout", All);
            var sheet = (RectTransform)type.GetField("_panel", All).GetValue(driver);
            var quest = (RectTransform)type.GetField("_questScroll", All).GetValue(driver);
            sheet.gameObject.SetActive(true);
            var wheel = (WeaponCounterGuide)type.GetField("_counterGuide", All).GetValue(driver);
            var original = wheel.WheelRoot.GetComponentsInChildren<Button>(true);
            var graphic = wheel.WheelRoot.GetComponentsInChildren<Graphic>(true)
                .Single(t => t.GetType().Name == "CounterGuideInk");
            var data = new[] {
                (750, 444, 1f, true), (1500, 900, 1f, false), (1500, 900, 1.5f, true),
                (750, 444, 1.5f, true), (960, 600, 1f, true), (1920, 1080, 1f, false)
            };
            string selection = wheel.ActiveWeapon;
            foreach (var frame in data)
            {
                Scale.SetValue(prefs, frame.Item3);
                hud.Apply(frame.Item1, frame.Item2, ratio, 1);
                layout.Invoke(driver, new object[] { false });
                Canvas.ForceUpdateCanvases();
                Assert.AreEqual(selection, wheel.ActiveWeapon);
                Assert.AreEqual(frame.Item4, !graphic.enabled, frame.ToString());
                Assert.False(graphic.raycastTarget);
                Assert.IsNull(wheel.Texture);
                var nodes = wheel.WheelRoot.GetComponentsInChildren<Button>(true);
                CollectionAssert.AreEqual(original, nodes);
                Assert.AreEqual(5, nodes.Length);
                foreach (var node in nodes)
                {
                    selection = node.name.Substring("Weapon_".Length);
                    node.onClick.Invoke();
                    layout.Invoke(driver, new object[] { true });
                    Canvas.ForceUpdateCanvases();
                    Assert.AreEqual(selection, wheel.ActiveWeapon);
                    Assert.GreaterOrEqual(quest.rect.height, 39.9f);
                    var legend = wheel.LegendRoot.GetComponentInChildren<TMP_Text>(true);
                    legend.ForceMeshUpdate(true);
                    Assert.False(legend.isTextOverflowing, frame.ToString());
                    foreach (var text in sheet.GetComponentsInChildren<TMP_Text>(false))
                    {
                        if (text.name != "CampHeading" && text.name != "EliteText") continue;
                        text.ForceMeshUpdate(true);
                        Assert.False(text.isTextOverflowing, text.name + " " + frame);
                    }
                    WeaponCounterGuide.Matchups(selection, out var wins, out var losses);
                    float previousEdge = float.PositiveInfinity;
                    foreach (var check in nodes)
                    {
                        var rect = (RectTransform)check.transform;
                        string id = check.name.Substring("Weapon_".Length);
                        string mark = check.transform.Find("StateMark").GetComponent<TMP_Text>().text;
                        string expected = wins.Contains(id) ? "+" : losses.Contains(id) ? "!" : frame.Item4 ? "•" : "";
                        Assert.AreEqual(expected, mark, selection + " vs " + id);
                        var label = check.transform.Find("Label").GetComponent<TMP_Text>();
                        Assert.False(label.isTextOverflowing, id);
                        if (frame.Item4)
                        {
                            Assert.GreaterOrEqual(rect.rect.width * rect.lossyScale.x / ratio, 100f);
                            Assert.GreaterOrEqual(rect.rect.height * rect.lossyScale.y / ratio, 23f);
                            Assert.GreaterOrEqual(label.fontSize * rect.lossyScale.y / ratio, 11f);
                            Assert.Less(rect.anchoredPosition.y, previousEdge);
                            previousEdge = rect.anchoredPosition.y - rect.rect.height;
                        }
                        else
                        {
                            Assert.AreEqual(68f, rect.rect.width, .01f);
                            Assert.AreEqual(TextAlignmentOptions.Center, label.alignment);
                        }
                    }
                }
            }
        }
        finally
        {
            Settings.SetValue(null, saved);
            Mode.SetValue(null, old);
            Object.DestroyImmediate(host);
            Object.DestroyImmediate(canvas);
        }
    }

    [Test]
    public void ExternalGuideKeepsOneClickAndEachSourceEdgeInBothModes()
    {
        var frame = new GameObject("Wheel", typeof(RectTransform));
        bool prior = (bool)Mode.GetValue(null);
        var method = typeof(WeaponCounterGuide).GetMethod("SetMapRows", All);
        WeaponCounterGuide wheel = null;
        try
        {
            string chosen = null;
            int hits = 0;
            Mode.SetValue(null, true);
            ((RectTransform)frame.transform).sizeDelta = new Vector2(230, 230);
            wheel = new WeaponCounterGuide(frame.transform, "fists", id => { chosen = id; hits++; }, false, true);
            var buttons = wheel.WheelRoot.GetComponentsInChildren<Button>(true);
            int pressed = 0;
            foreach (bool rows in new[] { true, false, true, false })
            {
                method.Invoke(wheel, new object[] { rows, 34f, 3f, 1f });
                foreach (var btn in buttons)
                {
                    btn.onClick.Invoke();
                    Assert.AreEqual(++pressed, hits);
                    Assert.AreEqual(btn.name, "Weapon_" + chosen);
                    Assert.AreEqual(chosen, wheel.ActiveWeapon);
                }
            }
        }
        finally
        {
            wheel?.Destroy();
            Mode.SetValue(null, prior);
            Object.DestroyImmediate(frame);
        }
    }
}
