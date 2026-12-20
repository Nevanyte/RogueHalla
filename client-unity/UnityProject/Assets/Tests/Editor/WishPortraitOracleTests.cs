using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using Roguehalla.Net.Ui;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Roguehalla.Client.Tests
{
    /// <summary>Check the separate in-game portrait and atlas mark through their public inputs.</summary>
    public sealed class WishPortraitOracleTests
    {
        const BindingFlags Member = BindingFlags.Instance | BindingFlags.NonPublic;
        const BindingFlags Shared = BindingFlags.Static | BindingFlags.NonPublic;
        static readonly PropertyInfo Mode = typeof(Bootstrap).GetProperty("UseSculpture", Shared);
        readonly MethodInfo _refresh = typeof(MatchHud).GetMethod("RefreshWishTile", Member);
        GameObject _screen;
        MatchHud _hud;
        AbilityTile _tile;
        bool _prior;

        [SetUp]
        public void Create()
        {
            _prior = (bool)Mode.GetValue(null);
            Mode.SetValue(null, true);
            _screen = new GameObject("Wish portrait", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
            _screen.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            _hud = _screen.AddComponent<MatchHud>();
            var type = typeof(MatchHud);
            type.GetField("_root", Member).SetValue(_hud, _screen.transform);
            type.GetMethod("CreateCombatHud", Member).Invoke(_hud, null);
            type.GetMethod("InitializeQuestRewardHud", Member).Invoke(_hud, null);
            _tile = (AbilityTile)type.GetField("_wishAbilityTile", Member).GetValue(_hud);
        }

        [TearDown]
        public void Close()
        {
            Object.DestroyImmediate(_screen);
            Mode.SetValue(null, _prior);
        }

        Sprite Draw(int? term, AbilityId? ability = AbilityId.Freeze, bool cooling = false)
        {
            _hud.HudContent = term.HasValue ? new WireHudContent
            {
                Terms = new[] { new WireHudTerm { Code = (byte)HudTerm.FrostWish, Value = term.Value } }
            } : null;
            WishView? wish = ability.HasValue ? new WishView
            {
                Ability = ability.Value, ReadyAt = cooling ? 1500 : 0, RechargeMs = 1000, MaxCharges = 2
            } : (WishView?)null;
            _refresh.Invoke(_hud, new object[] { wish, 1000d, UiTheme.Current });
            Assert.IsFalse(_tile.Icon.raycastTarget);
            return _tile.Icon.sprite;
        }

        static object Ink(string type, string method, params object[] args)
        {
            return typeof(Bootstrap).Assembly.GetType("Roguehalla.Client." + type, true)
                .GetMethod(method, Shared).Invoke(null, args);
        }

        [Test]
        public void PortraitUsesTheSixtyFourPixelPaintAtBothOpacitiesWithoutMutatingTheSpellPage()
        {
            var page = (Sprite)Ink("FrostWallInk", "Get");
            var face = Draw(1, cooling: true);
            Assert.AreNotSame(page, face, "the HUD has a full portrait, the spell page has an atlas slice");
            Assert.AreEqual("Frost Wall", face.name);
            Assert.AreEqual("Assets/Resources/SpellArt/FrostWall.png", AssetDatabase.GetAssetPath(face.texture));
            Assert.AreEqual(new Vector2(64, 64), face.rect.size);
            Assert.AreEqual(64, face.texture.width);
            Assert.AreEqual(64, face.texture.height);
            Assert.IsFalse(face.texture.isReadable, "no retained CPU texture");
            Assert.IsTrue((bool)Ink("CombatControlInk", "IsPainted", face));
            Assert.AreEqual(new Color(1, 1, 1, .3f), _tile.Icon.color);
            Assert.That(_tile.Sweep.fillAmount, Is.EqualTo(.5f).Within(.002f));
            Assert.AreSame(face, Draw(1));
            Assert.AreEqual(Color.white, _tile.Icon.color);
            Assert.AreSame(page, Ink("FrostWallInk", "Get"));
            Assert.AreEqual("Spell mark / IceWall", page.name);
            Assert.AreEqual(new Vector2(48, 48), page.rect.size);
            Assert.AreEqual("Assets/Resources/SpellArt/Marks.png", AssetDatabase.GetAssetPath(page.texture));
            Assert.IsTrue((bool)Ink("CombatControlInk", "IsPainted", page));
        }

        [Test]
        public void OnlyAnExplicitWallVariantOfFreezeSelectsThePortrait()
        {
            var frozen = Draw(null);
            var face = Draw(1);
            Assert.AreNotSame(face, frozen);
            foreach (int? term in new int?[] { 0, 2, -1, null })
            {
                Assert.AreSame(frozen, Draw(term));
                Assert.AreSame(face, Draw(1));
            }
            foreach (var ability in new[] { AbilityId.Blaze, AbilityId.Trial, AbilityId.Swarm, AbilityId.LastStand })
            {
                var other = Draw(null, ability);
                Assert.AreNotSame(face, other);
                Assert.AreSame(other, Draw(1, ability));
            }
            Assert.AreNotSame(face, Draw(1, null));
            Mode.SetValue(null, false);
            Assert.AreNotSame(face, Draw(1));
            Mode.SetValue(null, true);
            Assert.AreSame(face, Draw(1));
        }
    }
}
