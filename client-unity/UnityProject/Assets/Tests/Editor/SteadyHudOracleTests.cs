using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using Roguehalla.Net.Ui;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Roguehalla.Client.Tests
{
    /// <summary>Check sent-command feedback on the actual MatchHud input and tick methods.</summary>
    public sealed class SteadyHudOracleTests
    {
        const BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        GameObject _scene;
        MatchHud _hud;
        Button _potion, _pickup;
        Button[] _slots;
        double _now;
        bool? _prior;
        UiTheme _theme;

        void Send(string name, params object[] args) => typeof(MatchHud).GetMethod(name, Flags).Invoke(_hud, args);
        FieldInfo Find(string name) => typeof(MatchHud).GetField(name, Flags);
        void Press(WireCommand command) => Send("InputCue", command);
        void Pass(int ms) { _now += ms; Send("TickPulses"); }

        Button NewTile(string label)
        {
            var go = new GameObject(label, typeof(RectTransform), typeof(Image), typeof(Button));
            var r = (RectTransform)go.transform;
            r.SetParent(_scene.transform, false);
            r.anchorMin = r.anchorMax = Vector2.zero;
            r.pivot = new Vector2(.2f, .84f);
            r.sizeDelta = new Vector2(90, 42);
            r.anchoredPosition = new Vector2(96, 15);
            new GameObject("Quantity", typeof(RectTransform)).transform.SetParent(r, false);
            return go.GetComponent<Button>();
        }

        [SetUp] public void Start()
        {
            _theme = UiTheme.Current;
            UiTheme.Current = UiTheme.Placeholder();
            _prior = UiMotion.ReducedOverride;
            UiMotion.ReducedOverride = false;
            _scene = new GameObject("640-pixel action band", typeof(RectTransform));
            _hud = _scene.AddComponent<MatchHud>();
            _now = 2500;
            _hud.HudLocalMs = () => _now;
            Find("_potionButton").SetValue(_hud, _potion = NewTile("Drink"));
            Find("_pickup").SetValue(_hud, _pickup = NewTile("Take"));
            _slots = (Button[])Find("_slots").GetValue(_hud);
            _slots[0] = NewTile("Primary");
            _slots[1] = NewTile("Secondary");
        }

        [TearDown] public void End()
        {
            Object.DestroyImmediate(_scene);
            UiTheme.Current = _theme;
            UiMotion.ReducedOverride = _prior;
        }

        static Image Mark(Button b) => b.GetComponentsInChildren<Image>(true).SingleOrDefault(
            i => i.transform != b.transform && i.enabled && !i.raycastTarget && i.color.a > .05f);

        [TestCase("potion"), TestCase("pickup"), TestCase("swap"), TestCase("toggle")]
        public void ASecondPressHighlightsWithoutPushingTheCounter(string kind)
        {
            WireCommand cue = kind switch
            {
                "potion" => WireCommand.UseConsumable(),
                "pickup" => WireCommand.Pickup(new PickupHandle(12)),
                "swap" => WireCommand.Swap(0),
                _ => WireCommand.Swap()
            };
            var button = kind == "potion" ? _potion : kind == "pickup" ? _pickup : _slots[0];
            var tile = (RectTransform)button.transform;
            var p = tile.anchoredPosition;
            var count = tile.Find("Quantity");
            Press(cue);
            Pass(180);
            var counter = count.position;
            Press(cue);
            var light = Mark(button);
            Assert.NotNull(light, "A second sent command should be legible immediately");
            Assert.True(light.GetComponent<LayoutElement>().ignoreLayout);
            if (kind == "toggle") Assert.IsNotNull(Mark(_slots[1]));
            else Assert.IsNull(Mark(_slots[1]));
            int children = tile.childCount;
            for (int i = 0; i < 15; i++)
            {
                Pass(30);
                Assert.AreEqual(Vector3.one, tile.localScale);
                Assert.AreEqual(counter, count.position);
                Assert.AreEqual(p, tile.anchoredPosition);
                if (i % 3 == 2) Press(cue);
                Assert.AreSame(light, Mark(button));
                Assert.AreEqual(children, tile.childCount);
            }
            tile.anchoredPosition += new Vector2(50, -17);
            var moved = tile.anchoredPosition;
            Pass(300);
            Assert.IsNull(Mark(button));
            Assert.AreEqual(moved, tile.anchoredPosition);
            Pass(1500);
            Press(cue);
            Pass(75);
            Assert.That(tile.localScale.x, Is.GreaterThan(1).And.LessThanOrEqualTo(1.03f));
            Send("ClearPulses");
            Assert.IsNull(Mark(button));
            Assert.AreEqual(Vector3.one, tile.localScale);
            Assert.AreEqual(moved, tile.anchoredPosition);
        }

        [Test]
        public void QuietCommandsHaveAnImmediateStaticEdgeAndNoScale()
        {
            UiMotion.ReducedOverride = true;
            Press(WireCommand.UseConsumable());
            var edge = Mark(_potion);
            Assert.IsNotNull(edge);
            var tint = edge.color;
            Pass(76);
            Assert.AreEqual(Vector3.one, _potion.transform.localScale);
            Assert.AreEqual(tint, edge.color);
            Assert.AreEqual(0, ((HudPulses)Find("_pulses").GetValue(_hud)).Count);
            Pass(250);
            Assert.IsNull(Mark(_potion));
            Press(WireCommand.Cast(0, 0, 0));
            Assert.IsNull(Mark(_potion));
        }

        [Test]
        public void AQuickSecondPressDoesNotProlongTheOriginalMovement()
        {
            Press(WireCommand.Swap(1));
            Pass(80);
            Press(WireCommand.Swap(1));
            Pass(85);
            Assert.AreEqual(Vector3.one, _slots[1].transform.localScale);
            Assert.IsNotNull(Mark(_slots[1]));
        }
    }
}
