using System;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Roguehalla.Client;
using Obj=UnityEngine.Object;
using NUnit.Framework;

namespace Roguehalla.Client.Tests
{
    /// <summary>Fit detailed hints to the real buttons, public prompts and player area without changing typography.</summary>
    public sealed class SpellClearanceOracleTests
    {
        static readonly int[] Spells = { 0, 2, 3, 4, 5, 6, 7, 8, 9, 12, 13, 15, 16, 17, 18, 19, 20, 21, 22 };

        [TestCase(640, 400, 1f)]
        [TestCase(640, 400, 1.5f)]
        [TestCase(750, 444, 1.5f)]
        [TestCase(800, 450, 1.5f)]
        [TestCase(960, 540, 1.5f)]
        [TestCase(960, 600, 1f)]
        [TestCase(960, 600, 1.5f)]
        [TestCase(1440, 900, 1.5f)]
        public void BothSlotsKeepTheChampionAndPromptsClearAtTheRequestedType(int width, int height, float size)
        {
            var player = Rect.MinMaxRect(.46f * width, .423f * height, .54f * width, .612f * height);
            float mini = width < 900 ? 120f : 160f;
            float unit = Mathf.Sqrt(width / 1920f * (height / 1080f));
            for (int slot = 0; slot < 2; slot++)
            for (int lane = 0; lane < 3; lane++)
            using (var view = new SpellFitting(width, height, size, slot, lane))
            foreach (int spell in Spells)
            {
                var box = view.Show(spell);
                string where = "award " + spell + " slot " + slot + " lane " + lane;
                Assert.IsTrue(view.Visible);
                Assert.IsFalse(view.Label.raycastTarget);
                Assert.IsFalse(view.Box.GetComponent<Image>().raycastTarget);
                Assert.AreEqual(view.Copy, view.Label.text, where);
                Assert.IsFalse(view.Label.isTextTruncated, where);
                Assert.That(view.Pixels, Is.EqualTo(Mathf.Max(12f, 18f * unit) * size).Within(.05f));
                Assert.GreaterOrEqual(box.xMin, -0.01f);
                Assert.GreaterOrEqual(box.yMin, -0.01f);
                Assert.LessOrEqual(box.xMax, width + .01f);
                Assert.LessOrEqual(box.yMax, height + .01f);
                Assert.IsFalse(box.Overlaps(view.Target), "button " + where);
                Assert.IsFalse(box.Overlaps(player), "player " + where);
                if (lane != 0) Assert.IsFalse(box.Overlaps(view.Pickup), "cannon " + where);
                if (lane == 2) Assert.IsFalse(box.Overlaps(view.Action), "quest " + where);
                foreach (float side in new[] { mini, mini * .75f })
                    Assert.IsFalse(box.Overlaps(new Rect(width - 8 - side, height - 8 - side, side, side)), "map " + where);
                var normal = new Rect(view.Target.xMax - box.width, view.Target.yMin - 8 * unit - box.height, box.width, box.height);
                if (!normal.Overlaps(player) && (lane == 0 || !normal.Overlaps(view.Pickup))
                    && (lane != 2 || !normal.Overlaps(view.Action)))
                {
                    Assert.That(box.x, Is.EqualTo(normal.x).Within(.05f), where);
                    Assert.That(box.y, Is.EqualTo(normal.y).Within(.05f), where);
                }
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        public void PlainHintsKeepTheirAnchorAndClassicKeepsItsDetailedHint(bool sculpted)
        {
            using (var view = new SpellFitting(640, 400, 1.5f, 0, 2, sculpted))
            {
                float edge = view.Target.yMin - 8 * Mathf.Sqrt(640f / 1920f * (400f / 1080f));
                foreach (int control in new[] { -1, -2 })
                {
                    var box = view.Show(control);
                    Assert.That(box.center.x, Is.EqualTo(view.Target.center.x).Within(.05f));
                    Assert.That(box.yMax, Is.EqualTo(edge).Within(.05f));
                }
                if (!sculpted)
                {
                    var box = view.Show(0);
                    Assert.That(box.xMax, Is.EqualTo(view.Target.xMax).Within(.05f));
                    Assert.That(box.yMax, Is.EqualTo(edge).Within(.05f));
                }
            }
        }
    }

    // A CSS-size child in the overlay uses the same scaling law and the measured action positions.
    // The actual hint owns the font, scale, wrapping, content, visibility and panel placement.
    internal sealed class SpellFitting : IDisposable
    {
        const BindingFlags Common = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        static readonly PropertyInfo Mode = typeof(Bootstrap).GetProperty("UseSculpture", Common);
        static readonly MethodInfo Primary = typeof(MatchHud).GetMethod("QuestSpellText", Common);
        static readonly MethodInfo Tip = typeof(Bootstrap).Assembly.GetType("Roguehalla.Client.QuestSpellGuide", true).GetMethod("For", Common);
        static readonly MethodInfo Detail = typeof(HudIconHint).GetMethod("SetDetail", Hidden);
        static readonly FieldInfo Panel = typeof(HudIconHint).GetField("_panel", Hidden);
        readonly bool _old;
        readonly GameObject _host;
        readonly RectTransform _overlay;
        readonly HudIconHint _hint;
        readonly float _factor, _size;
        public readonly int Width, Height;
        public readonly Rect Target, Pickup, Action;
        public readonly int Slot;
        public readonly TMP_Text Label;
        public readonly RectTransform Box;
        public string Copy { get; private set; }

        public SpellFitting(int width, int height, float scale, int slot, int lane, bool sculpted = true)
        {
            Width = width;
            Height = height;
            Slot = slot;
            _old = (bool)Mode.GetValue(null);
            Mode.SetValue(null, sculpted);
            _host = new GameObject("Spell fit", typeof(RectTransform), typeof(Canvas));
            var canvas = _host.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _factor = Mathf.Sqrt(width / 1920f * (height / 1080f));
            canvas.scaleFactor = _factor;
            _size = scale;
            _overlay = HudUi.Box(_host.transform, "Hud", HudAnchor.Center, 0, 0, width / _factor, height / _factor);
            var hud = HudUi.Inset(_overlay, "PlayerHUD", 0, 0, 0, 0);
            var bar = HudUi.Inset(hud, "CombatActions", 0, 0, 0, 0);
            float top = height - (width >= 1280 ? 126f : width >= 960 ? 99f : 85f);
            float right = width * .5f + (width >= 1280 ? 179f + slot * 79f : width >= 960 ? 113f + slot * 70f : 94f + slot * 60f);
            Target = new Rect(right - 54, top, 54, 50);
            var owner = Place(bar, "QuestSpell" + (slot + 1), Target).gameObject.AddComponent<Button>();
            Pickup = new Rect(width * .5f - (lane == 2 ? 150 : 101), top - 21, lane == 2 ? 146 : 202, 17);
            Action = new Rect(width * .5f + 4, top - 35, 146, 31);
            Place(bar, "Pickup", Pickup).gameObject.SetActive(lane == 1 || lane == 2);
            var launcher = Place(hud, "QuestRewards", Action);
            HudUi.Inset(launcher, "QuestActionLauncher", 0, 0, 0, 0).gameObject.SetActive(lane == 2);
            launcher.gameObject.SetActive(lane == 2);
            _hint = HudIconHint.Attach(owner, _overlay, "Test");
            Box = (RectTransform)Panel.GetValue(_hint);
            Label = Box.GetComponentInChildren<TMP_Text>(true);
            Canvas.ForceUpdateCanvases();
        }

        RectTransform Place(Transform root, string name, Rect r) =>
            HudUi.At(root, name, r.x / _factor, r.y / _factor, r.width / _factor, r.height / _factor);

        public float Pixels => Label.fontSize * Box.localScale.y * _factor;
        public bool Visible => _hint.IsVisible;

        public Rect Show(int award)
        {
            var term = ((byte)Mathf.Max(0, award), (byte)1, 0d);
            string main = award < 0 ? (award == -1 ? "Terrain · BOG" : "Gained bonuses") :
                (string)Primary.Invoke(null, new object[] { Slot, term });
            string detail = award < 0 ? "" : (string)Tip.Invoke(null, new object[] { (byte)award });
            Copy = main + (string.IsNullOrEmpty(detail) ? "" : "\n" + detail);
            _hint.Text = main;
            Detail.Invoke(_hint, new object[] { detail });
            Label.GetComponent<MythicTextScale>().Apply(_size);
            _hint.OnPointerEnter(null);
            Label.ForceMeshUpdate(true);
            var extent = Vector2.Scale(Box.sizeDelta, Box.localScale) * _factor;
            var middle = Box.anchoredPosition * _factor;
            return new Rect(Width * .5f + middle.x - extent.x * .5f,
                Height * .5f - middle.y - extent.y * .5f, extent.x, extent.y);
        }

        public void Dispose()
        {
            Obj.DestroyImmediate(_host);
            Mode.SetValue(null, _old);
        }
    }
}
