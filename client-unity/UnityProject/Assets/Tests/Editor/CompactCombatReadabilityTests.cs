using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net.Ui;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Roguehalla.Client.Tests
{
    /// <summary>Compact visual reflow of real HUD objects. No session, preferences or game input are changed.</summary>
    public sealed class CompactCombatReadabilityTests
    {
        const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        GameObject _canvas, _owner;
        MatchHud _hud;
        UiTheme _theme;

        [SetUp]
        public void SetUp()
        {
            _theme = UiTheme.Current; UiTheme.Current = UiTheme.Placeholder();
            _canvas = new GameObject("Compact canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            _owner = new GameObject("Compact HUD"); _hud = _owner.AddComponent<MatchHud>();
            Set("_root", _canvas.GetComponent<RectTransform>());
            Call("EnsureStage"); Call("CreateTopAndToastPills"); Call("CreateLegacyChrome"); Call("CreateCombatHud");
        }

        [TearDown]
        public void TearDown()
        {
            if (_canvas != null) Object.DestroyImmediate(_canvas);
            if (_owner != null) Object.DestroyImmediate(_owner);
            UiTheme.Current = _theme;
        }

        object Get(string n) => typeof(MatchHud).GetField(n, Any).GetValue(_hud);
        void Set(string n, object v) => typeof(MatchHud).GetField(n, Any).SetValue(_hud, v);
        void Call(string n) => typeof(MatchHud).GetMethod(n, Any).Invoke(_hud, null);

        void Layout(float w, float h, float rowScale)
        {
            Set("_viewport", HudLayout.Viewport(w, h));
            var bar = (RectTransform)Get("_weaponBar");
            bar.localScale = new Vector3(rowScale, rowScale, 1);
            Call("FitCompactCombatStrip");
        }

        static RectTransform Child(RectTransform p, string name) => (RectTransform)p.Find(name);
        static TMP_Text Label(RectTransform p, string name) => Child(p, name).GetComponentInChildren<TMP_Text>(true);

        [TestCase(640f, 400f, .6f)]
        [TestCase(960f, 600f, 1f)]
        public void CompactKeysAndButtonsStayDistinctInsideTheOriginalBar(float w, float h, float rowScale)
        {
            Layout(w, h, rowScale);
            var bar = (RectTransform)Get("_weaponBar");
            Assert.That(bar.sizeDelta.x, Is.EqualTo(HudRegions.AbilityWidth));
            string[] names = { "Slot1", "QSwap", "Slot2", "WishTile", "QuestSpell1", "QuestSpell2" };
            float[] left = { 0, 73, 127, 200, 288, 376 };
            float[] width = { 67, 48, 67, 82, 82, 82 };
            for (int i = 0; i < names.Length; i++)
            {
                var r = Child(bar, names[i]);
                Assert.That(r.anchoredPosition.x, Is.EqualTo(left[i]).Within(.01f), names[i]);
                Assert.That(r.sizeDelta.x, Is.EqualTo(width[i]).Within(.01f), names[i]);
                Assert.That(r.GetComponent<Button>(), Is.Not.Null, names[i] + " keeps its button");
                if (i > 0) Assert.That(left[i] - left[i - 1] - width[i - 1], Is.GreaterThanOrEqualTo(6f));
            }
            var tile = Child(bar, "WishTile");
            Assert.That(Label(tile, "Key").text, Is.EqualTo("R"));
            Assert.That(Label(tile, "Key").fontSize * HudLayout.Viewport(w, h).Scale * rowScale, Is.GreaterThanOrEqualTo(8f));
            Assert.That(Label(Child(bar, "QSwap"), "Key").text, Is.EqualTo("Space"));
            var row = Child(bar, "Consumables");
            Assert.That(row.sizeDelta.x, Is.EqualTo(458f));
            Assert.That(Child(row, "Potion").GetComponent<Button>(), Is.Not.Null);
            Assert.That(Label(Child(row, "Potion"), "Key").text, Is.EqualTo("E"));
        }

        [Test]
        public void ReturningToWideRestoresNativeGeometryAndText()
        {
            Layout(640, 400, .6f);
            Layout(1920, 1080, 1);
            var bar = (RectTransform)Get("_weaponBar");
            Assert.That(Child(bar, "Slot1").sizeDelta.x, Is.EqualTo(HudRegions.WeaponSlotWidth));
            Assert.That(Child(bar, "WishTile").sizeDelta.x, Is.EqualTo(HudRegions.TileSize));
            Assert.That(Child(bar, "Consumables").sizeDelta.y, Is.EqualTo(HudRegions.ConsumablesHeight));
            Assert.That(Label(Child(bar, "QSwap"), "Key").text, Is.EqualTo("Space"));
        }
    }
}
