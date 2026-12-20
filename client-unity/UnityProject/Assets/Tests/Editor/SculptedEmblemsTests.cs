using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net.Ui;
using UnityEngine;
using UObj = UnityEngine.Object;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedEmblemsTests
    {
        [Test]
        public void AWorldPairKeepsItsRewardColoursSpacingAndOriginalPoolAcrossMapVisibility()
        {
            bool hidden = WorldLabelVisibility.Hidden;
            var theme = UiTheme.Current;
            var root = new GameObject("World pair");
            try
            {
                UiTheme.Current = UiTheme.Placeholder();
                ShowcaseSprites.Initialize();
                var presenter = new CampRespawnLabels(root.transform);
                var rewards = new List<CampBadgeRow>();
                var labels = new List<CampWorldLabel>();
                var wards = new List<CampWardRow>();
                SpriteRenderer[] active = null;
                for (byte key = 0; key < 9; key++)
                {
                    WorldLabelVisibility.Hidden = false;
                    rewards.Clear();
                    rewards.Add(new CampBadgeRow {
                        Index = 7, WorldX = 704, WorldY = 224, IconKey = CampBadges.IconKey(key), IconRgb = CampBadges.IconRgb(key),
                        EliteIconKey = CampBadges.IconKey(1), EliteIconRgb = CampBadges.IconRgb(1)
                    });
                    presenter.Draw(labels, wards, rewards, .25f);
                    Assert.AreEqual(2, presenter.BadgesUsed);
                    var pair = root.GetComponentsInChildren<SpriteRenderer>().Where(r => r.name == "Camp reward badge")
                        .OrderBy(r => r.transform.position.x).ToArray();
                    Assert.AreEqual(2, pair.Length);
                    if (active != null) CollectionAssert.AreEqual(active, pair);
                    active = pair;
                    Assert.AreEqual(.62f, pair[1].transform.position.x - pair[0].transform.position.x, .001f);
                    Assert.IsFalse(pair[0].bounds.Intersects(pair[1].bounds));
                    for (int i = 0; i < 2; i++)
                    {
                        byte id = i == 0 ? key : (byte)1;
                        Assert.AreSame(CampRespawnLabels.Art(CampBadges.IconKey(id)), pair[i].sprite);
                        Color32 tint = pair[i].color;
                        Assert.AreEqual(CampBadges.IconRgb(id), (uint)(tint.r << 16 | tint.g << 8 | tint.b));
                        Assert.AreEqual(255, tint.a);
                    }
                    WorldLabelVisibility.Hidden = true;
                    presenter.Draw(labels, wards, rewards, .1f);
                    Assert.AreEqual(0, presenter.BadgesUsed);
                    Assert.IsTrue(pair.All(v => !v.gameObject.activeSelf));
                }
            }
            finally { UiTheme.Current = theme; WorldLabelVisibility.Hidden = hidden; UObj.DestroyImmediate(root); }
        }

        [Test]
        public void MissingStatSheetUsesTheSamePaperGlyphAndKeepsTheChest()
        {
            const BindingFlags lookup = BindingFlags.NonPublic | BindingFlags.Static;
            Type ink = typeof(CampRespawnLabels).Assembly.GetType("Roguehalla.Client.InkHudArt", true);
            var page = ink.GetField("_stats", lookup);
            var attempted = ink.GetField("_triedStats", lookup);
            var marks = (Sprite[])ink.GetField("Marks", lookup).GetValue(null);
            var saved = (Sprite[])marks.Clone();
            var oldPage = page.GetValue(null);
            var oldAttempt = attempted.GetValue(null);
            try
            {
                Array.Clear(marks, 0, marks.Length);
                page.SetValue(null, null);
                attempted.SetValue(null, true);
                for (byte k = 0; k < 9; k++)
                {
                    var key = CampBadges.IconKey(k);
                    Assert.AreSame(MythicUi.GlyphSprite(CampRespawnLabels.StatGlyph(key)), CampRespawnLabels.Art(key));
                }
                Assert.AreSame(IndicatorArt.Get("crate"), CampRespawnLabels.Art("chest"));
            }
            finally
            {
                Array.Copy(saved, marks, marks.Length);
                page.SetValue(null, oldPage);
                attempted.SetValue(null, oldAttempt);
            }
        }
    }
}
