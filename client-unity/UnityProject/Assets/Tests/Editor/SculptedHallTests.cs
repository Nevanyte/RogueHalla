using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using Roguehalla.Net.Ui;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedHallTests
    {
        const BindingFlags Static = BindingFlags.Static | BindingFlags.NonPublic;

        static void Imported(Sprite sprite, string key)
        {
            Assert.That(sprite != null, Is.True, key);
            var texture = sprite.texture;
            Assert.That(AssetDatabase.GetAssetPath(texture), Does.StartWith("Assets/Resources/PaperHall/"), key);
            var r = sprite.rect;
            Assert.That(r.xMin >= 0 && r.yMin >= 0 && r.width > 0 && r.height > 0 &&
                r.xMax <= texture.width && r.yMax <= texture.height, Is.True, key);
            Assert.That(sprite.border.x + sprite.border.z, Is.LessThan(r.width), key);
            Assert.That(sprite.border.y + sprite.border.w, Is.LessThan(r.height), key);
        }

        [Test]
        public void EveryExportedSpriteAndTintMaskIsInsideTheImportedPage()
        {
            var index = typeof(PaperHallArt).Assembly.GetType("Roguehalla.Client.PaperHallIndex");
            var sprites = (IDictionary)index.GetField("Sprites", Static).GetValue(null);
            var pages = new HashSet<Texture2D>();
            foreach (DictionaryEntry item in sprites)
            {
                var key = (string)item.Key;
                var colour = PaperHallArt.Get(key);
                Imported(colour, key);
                pages.Add(colour.texture);
                Assert.That(PaperHallArt.Get(key), Is.SameAs(colour));
                var neutral = (int)item.Value.GetType().GetField("neutral",
                    BindingFlags.Instance | BindingFlags.NonPublic).GetValue(item.Value);
                var mask = PaperHallArt.Get(key, true);
                if (neutral < 0) { Assert.That(mask, Is.Null); continue; }
                Imported(mask, key);
                Assert.That(mask.rect, Is.EqualTo(colour.rect));
                Assert.That(PaperHallArt.Get(key, true), Is.SameAs(mask));
                pages.Add(mask.texture);
            }
            long bytes = 0;
            foreach (var p in pages)
            {
                bytes += (long)p.width * p.height * 4;
                Assert.That(p.isReadable, Is.False, p.name);
                Assert.That(p.mipmapCount, Is.EqualTo(1));
                Assert.That(p.filterMode, Is.EqualTo(FilterMode.Bilinear));
                Assert.That(p.wrapMode, Is.EqualTo(TextureWrapMode.Clamp));
                Assert.That(p.isDataSRGB, Is.True);
            }
            Assert.That(pages.Count, Is.GreaterThanOrEqualTo(23));
            Assert.That(sprites.Count, Is.GreaterThanOrEqualTo(399));
            Assert.That(bytes, Is.LessThanOrEqualTo(72L * 1024 * 1024));
        }

        static void Catalog<T>(Func<T, Sprite> get) where T : Enum
        {
            var seen = new HashSet<(Texture2D, Rect)>();
            foreach (T id in Enum.GetValues(typeof(T)))
            {
                var image = get(id);
                Imported(image, id.ToString());
                Assert.That(seen.Add((image.texture, image.rect)), Is.True, id.ToString());
                Assert.That(get(id), Is.SameAs(image));
            }
        }

        [Test]
        public void NativeButtonsUseTheirOwnCachedBindingsAndLeaveWorldUvsIntact()
        {
            var world = MapGlyphs.Texture;
            Catalog<LaunchIcon>(LaunchIcons.Sprite);
            Catalog<HudActionGlyph>(PaperHallArt.Hud);
            Catalog<MythicGlyph>(MythicUi.GlyphSprite);
            Catalog<WeaponId>(PaperHallArt.Weapon);
            Catalog<AbilityId>(PaperHallArt.Ability);
            Catalog<BoostId>(PaperHallArt.Boost);
            Assert.That(PaperHallArt.Boost(BoostId.Shield), Is.SameAs(PaperHallArt.Get("G.icon.stat.shield", true)));
            Catalog<TrophyStatKey>(PaperHallArt.Trophy);
            Catalog<StatusKind>(PaperHallArt.Status);
            Catalog<MapGlyph>(MapGlyphs.Sprite);
            foreach (MapGlyph shape in Enum.GetValues(typeof(MapGlyph)))
            {
                var view = MapGlyphs.Sprite(shape);
                Assert.That(view.texture, Is.Not.SameAs(world));
                Assert.That(view, Is.SameAs(PaperHallArt.Map(shape)));
                Assert.That(view.rect.width, Is.EqualTo(MapGlyphs.Cell));
            }
            Assert.That(MapGlyphs.Texture, Is.SameAs(world));
        }

        [Test]
        public void EachChestCardUsesTheDisplayCatalogIdIncludingTheNativeAppendix()
        {
            var seen = new HashSet<(Texture2D, Rect)>();
            for (int i = 0; i < 94; i++)
            {
                var key = "G.card." + CardDisplayCatalog.Get(i).Id.ToLowerInvariant();
                var image = PaperHallArt.Card(i);
                Imported(image, key);
                Assert.That(image, Is.SameAs(PaperHallArt.Get(key)), key);
                Assert.That(seen.Add((image.texture, image.rect)), Is.True);
            }
        }

        [Test]
        public void QuestNamesAndAllPublicRewardIdsResolveWithoutGuessingAnUnknownValue()
        {
            const string keys = "the_warden hold_the_fort bounty_hunter smugglers_run two_banners ember_walk " +
                "the_burning_crown let_him_cook elite_slayer tuber_eats barrow_run the_bargain a_cruel_joke " +
                "a_bone_to_pick feed_or_hunt rime_hunt watchtowers whispers_in_the_brush even_skeletons_get_cold " +
                "lost_brother pilgrims_path gatecrasher letters stay_a_while trade_up";
            foreach (var def in keys.Split(' ')) Imported(PaperHallArt.Quest(def), def);
            var choices = new HashSet<(Texture2D, Rect)>();
            for (byte i = 0; i < 26; i++)
            {
                var image = PaperHallArt.QuestReward(i);
                Imported(image, i.ToString());
                Assert.That(choices.Add((image.texture, image.rect)), Is.True, "Duplicated reward " + i);
            }
            Assert.That(PaperHallArt.QuestReward(20), Is.SameAs(PaperHallArt.Get("G.reward.wallbuster")));
            Assert.That(PaperHallArt.QuestReward(21), Is.SameAs(PaperHallArt.Get("G.reward.blindrage")));
            Assert.That(PaperHallArt.QuestReward(22), Is.SameAs(PaperHallArt.Get("G.reward.stillmind")));
            for (int i = 0; i < 5; i++) Imported(PaperHallArt.Portrait(i), i.ToString());
            foreach (var id in "fire sentenced plague frost holy sword axe bow wand shield".Split(' '))
                Imported(PaperHallArt.Equipment("gilded-" + id), id);
            Assert.That(PaperHallArt.Get(null), Is.Null);
            Assert.That(PaperHallArt.Quest("NEW_QUEST"), Is.Null);
            Assert.That(PaperHallArt.Quest(null), Is.Null);
            Assert.That(PaperHallArt.QuestReward(26), Is.Null);
            Assert.That(PaperHallArt.Card(-1), Is.Null);
            Assert.That(PaperHallArt.Card(94), Is.Null);
            Assert.That(PaperHallArt.Portrait(5), Is.Null);
            Assert.That(PaperHallArt.Weapon((WeaponId)255), Is.Null);
            Assert.That(PaperHallArt.Equipment(null), Is.Null);
        }

        [Test]
        public void ReusingAnOfferReplacesThePictureAndClearsAnUnknownChoice()
        {
            var root = new GameObject("Card", typeof(RectTransform));
            try
            {
                var badge = (Image)typeof(PaperHallArt).GetMethod("Badge", Static)
                    .Invoke(null, new object[] { (RectTransform)root.transform });
                void Paint(RewardOptionView option) => typeof(PaperHallArt).GetMethod("Chest", Static)
                    .Invoke(null, new object[] { badge, option });
                Assert.That(badge.raycastTarget || badge.enabled, Is.False);
                Paint(new RewardOptionView { Card = (CardId)93 });
                Assert.That(badge.sprite, Is.SameAs(PaperHallArt.Card(93)));
                Paint(new RewardOptionView { Boost = BoostId.MoveSpeed, Taken = true });
                Assert.That(badge.sprite, Is.SameAs(PaperHallArt.Boost(BoostId.MoveSpeed)));
                Assert.That(badge.color.a, Is.LessThan(.5f));
                Paint(new RewardOptionView { KillKey = TrophyStatKey.Leech });
                Assert.That(badge.sprite, Is.SameAs(PaperHallArt.Trophy(TrophyStatKey.Leech)));
                Paint(new RewardOptionView { Card = (CardId)254 });
                Assert.That(badge.sprite, Is.Null);
                Assert.That(badge.enabled || badge.raycastTarget, Is.False);
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void ThePaintedDrawerAppliesOneTintEvenWhenAChoiceMoves()
        {
            var root = new GameObject("Menu", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
            try
            {
                var book = root.AddComponent<BuildDrawer>();
                book.Initialize(root.transform);
                book.SetVisible(true);
                var first = book.Content.Find("Card00").GetComponent<Button>();
                var next = book.Content.Find("Card01").GetComponent<Button>();
                var neutral = first.colors.normalColor;
                Assert.That(first.targetGraphic.color, Is.EqualTo(Color.white));
                first.onClick.Invoke();
                Assert.That(first.colors.normalColor, Is.Not.EqualTo(neutral));
                next.onClick.Invoke();
                Assert.That(first.colors.normalColor, Is.EqualTo(neutral));
                Assert.That(book.SelectedIndex, Is.EqualTo(1));
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void APlatePreservesTheExistingHitTargetColourAndBounds()
        {
            var root = new GameObject("Slot", typeof(RectTransform), typeof(Image));
            try
            {
                var image = root.GetComponent<Image>();
                image.raycastTarget = true;
                image.color = Color.blue;
                var rect = image.rectTransform.rect;
                Assert.That(PaperHallArt.Plate(image, "paper:plate.offer"), Is.True);
                var original = image.sprite;
                Assert.That(PaperHallArt.Plate(image, "absent"), Is.False);
                Assert.That(image.sprite, Is.SameAs(original));
                Assert.That(image.type, Is.EqualTo(Image.Type.Sliced));
                Assert.That(image.raycastTarget, Is.True);
                Assert.That(image.color, Is.EqualTo(Color.blue));
                Assert.That(image.rectTransform.rect, Is.EqualTo(rect));
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
}
