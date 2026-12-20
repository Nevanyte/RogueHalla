using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using Roguehalla.Net.Ui;
using TMPro;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class WideWeaponOracleTests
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

        // TMP geometry in local slot units, after the real fit and line wrapping.
        static Rect Ink(TMP_Text text, RectTransform tile)
        {
            text.ForceMeshUpdate(true, true);
            var info = text.textInfo;
            var lo = new Vector2(float.MaxValue, float.MaxValue);
            var hi = -lo;
            for (int i = 0; i < info.characterCount; i++)
            {
                var g = info.characterInfo[i];
                if (!g.isVisible) continue;
                lo = Vector2.Min(lo, tile.InverseTransformPoint(text.transform.TransformPoint(g.bottomLeft)));
                hi = Vector2.Max(hi, tile.InverseTransformPoint(text.transform.TransformPoint(g.topRight)));
            }
            Assert.Less(lo.y, hi.y, "expected visible glyphs");
            return Rect.MinMaxRect(lo.x, lo.y, hi.x, hi.y);
        }

        [TestCase(1280,720,.85f, WeaponId.Sword)]
        [TestCase(1280,720,1f, WeaponId.Sword)]
        [TestCase(1920,1080,1.37f, WeaponId.Sword)]
        [TestCase(1920,1080,1.5f, WeaponId.Sword)]
        [TestCase(1920,1080,1.5f, WeaponId.Shield)]
        [TestCase(1920,1080,1.5f, WeaponId.Wand)]
        [TestCase(1920,1080,1.5f, WeaponId.Axe)]
        [TestCase(1280,720,1f, WeaponId.Bow)]
        public void CoefficientsClearTheNameAndMeterInBothSlots(int w, int h, float scale, WeaponId weapon)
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

                foreach (bool returnFromCompact in new[] { false, true })
                {
                    if (returnFromCompact) View(640, 400);
                    View(w, h);
                    Assert.IsFalse(Read<bool>("_compactCombatApplied"));
                    foreach (byte active in new byte[] { 0, 1 })
                    {
                        var other = weapon == WeaponId.Bow ? WeaponId.Shield : WeaponId.Bow;
                        var carried = new InventoryView {
                            Slot0 = active == 0 ? weapon : other, Slot1 = active == 1 ? weapon : other, ActiveSlot = active
                        };
                        Call("UpdateInventoryHints", carried);
                        foreach (var fit in bar.GetComponentsInChildren<MythicTextScale>(true)) fit.Apply(scale);
                        Canvas.ForceUpdateCanvases();
                        string line = HudContentText.SlotScaling(hud.HudContent, weapon);
                        int k = active;
                        Assert.AreEqual(weapon.ToString(), names[k].text);
                        Assert.AreEqual(line, labels[k].text);
                        Assert.That(hints[k].Text, Does.Contain("Scales with " + line));
                        Assert.IsTrue(labels[k].gameObject.activeSelf && labels[k].enabled);
                        var icon = icons[k].rectTransform;
                        var tile = (RectTransform)icon.parent;
                        var meter = starts[k].rectTransform;
                        Assert.That(meter.anchoredPosition, Is.EqualTo(new Vector2(6, 4)));
                        Assert.That(meter.sizeDelta, Is.EqualTo(new Vector2(HudRegions.WeaponSlotWidth - 12f, 3)));
                        var name = Ink(names[k], tile);
                        var scaling = Ink(labels[k], tile);
                        var iconBottom = tile.InverseTransformPoint(icon.TransformPoint(icon.rect.min)).y;
                        var meterTop = tile.InverseTransformPoint(meter.TransformPoint(meter.rect.max)).y;
                        Assert.Greater(iconBottom - name.yMax, 0f, "icon must clear caption");
                        Assert.Greater(name.yMin - scaling.yMax, 0f, "caption must clear scaling text");
                        Assert.Greater(scaling.yMin - meterTop, 0f, "the complete coefficient must clear the attack bar");
                        Assert.GreaterOrEqual(scaling.xMin, tile.rect.xMin);
                        Assert.LessOrEqual(scaling.xMax, tile.rect.xMax);
                    }
                }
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
