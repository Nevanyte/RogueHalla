using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using Roguehalla.Net.Ui;
using TMPro;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class WeaponStripOracleTests
    {
        // Same public values and dominant choice as the Welcome vectors.
        public static WireHudContent WeaponRows() => new WireHudContent {
            Scaling = new[] {
                new WireWeaponScaling { Id = 0, Ad = 1, Ap = 1, Dominant = true },
                new WireWeaponScaling { Id = 1, Ad = 1 },
                new WireWeaponScaling { Id = 2, Ad = .3, Ap = 1 },
                new WireWeaponScaling { Id = 3, Ap = .3, BonusDefense = .4 },
                new WireWeaponScaling { Id = 4, Ad = 1, BonusHp = .02 }
            }
        };

        [TestCase(640, 400, 1f)]
        [TestCase(640, 400, 1.5f)]
        [TestCase(960, 600, 1f)]
        [TestCase(960, 600, 1.37f)]
        [TestCase(960, 600, 1.5f)]
        public void WeaponNamesAndReadinessStayClearAndFullDetailsSurviveResizing(int w, int h, float scale)
        {
            var canvas = new GameObject("Review canvas", typeof(RectTransform), typeof(Canvas));
            var owner = new GameObject("Weapon review");
            var saved = UiTheme.Current;
            UiTheme.Current = UiTheme.Placeholder();
            var art = typeof(Bootstrap).GetProperty("UseSculpture", BindingFlags.Static | BindingFlags.NonPublic);
            var previous = art.GetValue(null);
            try
            {
                art.SetValue(null, true);
                var hud = owner.AddComponent<MatchHud>();
                const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
                void Call(string name, params object[] args) => typeof(MatchHud).GetMethod(name, flags).Invoke(hud, args);
                T Read<T>(string name) => (T)typeof(MatchHud).GetField(name, flags).GetValue(hud);
                typeof(MatchHud).GetField("_root", flags).SetValue(hud, canvas.GetComponent<RectTransform>());
                foreach (string name in new[] { "EnsureStage", "CreateTopAndToastPills", "CreateLegacyChrome", "CreateCombatHud" })
                    Call(name);
                var bar = Read<RectTransform>("_weaponBar");
                var hints = Read<HudIconHint[]>("_weaponHints");
                var labels = Read<TMP_Text[]>("_slotScaling");
                var names = Read<TMP_Text[]>("_slotNames");
                var icons = Read<UnityEngine.UI.Image[]>("_weaponIcons");
                var starts = Read<UnityEngine.UI.Image[]>("_attackBars");
                hud.HudContent = WeaponRows();

                void View(int width, int height)
                {
                    Call("ApplyLegacyViewport", HudLayout.Viewport(width, height));
                    Call("FoldChampion", true, false);
                    Call("FitCompactCombatStrip");
                    foreach (var fit in bar.GetComponentsInChildren<MythicTextScale>(true)) fit.Apply(scale);
                }

                View(1920, 1080);
                Assert.IsFalse(Read<bool>("_compactCombatApplied"));
                var before = icons[0].rectTransform.sizeDelta;
                var oldLabel = labels[0].gameObject.activeSelf;
                Assert.IsTrue(oldLabel);
                foreach (var first in new[] { WeaponId.Sword, WeaponId.Wand, WeaponId.Axe, WeaponId.Shield, WeaponId.Bow })
                {
                    var other = first == WeaponId.Shield ? WeaponId.Sword : WeaponId.Shield;
                    var carried = new InventoryView { Slot0 = first, Slot1 = other, ActiveSlot = 0 };
                    View(w, h);
                    Call("UpdateInventoryHints", carried);
                    Assert.IsTrue(Read<bool>("_compactCombatApplied"));
                    for (int i = 0; i < 2; i++)
                    {
                        WeaponId key = i == 0 ? first : other;
                        string line = HudContentText.SlotScaling(hud.HudContent, key);
                        if (key == WeaponId.Sword) Assert.That(line, Is.EqualTo("Offense 1.0 or SO 1.0 (the higher)"));
                        Assert.That(hints[i].Text, Does.Contain("Scales with " + line));
                        Assert.AreEqual(line, labels[i].text, "preserve delivered values");
                        Assert.IsFalse(labels[i].gameObject.activeSelf && labels[i].enabled,
                            "At this width the full formula crosses the name or ready strip. Keep it in the hint.");
                        Assert.AreEqual(key.ToString(), names[i].text);
                        Assert.IsTrue(names[i].gameObject.activeSelf && names[i].enabled);
                        var caption = (RectTransform)names[i].transform.parent;
                        var tile = (RectTransform)caption.parent;
                        Assert.GreaterOrEqual(-caption.anchoredPosition.y, icons[i].rectTransform.sizeDelta.y + 3);
                        Assert.LessOrEqual(-caption.anchoredPosition.y + caption.sizeDelta.y,
                            tile.sizeDelta.y - starts[i].rectTransform.anchoredPosition.y - starts[i].rectTransform.sizeDelta.y);
                    }
                    View(1920, 1080);
                    Assert.AreEqual(before, icons[0].rectTransform.sizeDelta);
                    Assert.That(labels[0].gameObject.activeSelf && labels[0].enabled, Is.True);
                    Assert.That(labels[1].gameObject.activeSelf && labels[1].enabled, Is.True);
                    Assert.That(labels[0].text, Is.EqualTo(HudContentText.SlotScaling(hud.HudContent, first)));
                }
                View(w, h);
                Call("UpdateInventoryHints", new InventoryView());
                Assert.AreEqual("", labels[0].text);
                Assert.AreEqual("Empty", names[0].text);
                View(1920, 1080);
                Assert.AreEqual("", labels[1].text);
            }
            finally
            {
                Object.DestroyImmediate(owner);
                Object.DestroyImmediate(canvas);
                UiTheme.Current = saved;
                art.SetValue(null, previous);
            }
        }
    }
}
