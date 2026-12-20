using System.Collections.Generic;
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
    /// <summary>Drive Unity's ScrollRect and inspect the real public reward graphics across viewport changes.</summary>
    public sealed class RewardViewportOracleTests
    {
        const BindingFlags Secret = BindingFlags.NonPublic | BindingFlags.Static;
        const BindingFlags Local = BindingFlags.NonPublic | BindingFlags.Instance;
        static readonly PropertyInfo Mode = typeof(Bootstrap).GetProperty("UseSculpture", Secret);
        static readonly FieldInfo Settings = typeof(ShowcaseSettings).GetField("_current", Secret);
        static readonly FieldInfo TextScale = typeof(ShowcaseSettings).GetField("_textScale", Local);
        static readonly MethodInfo ScrollFrame = typeof(ScrollRect).GetMethod("LateUpdate", Local);
        static readonly ushort[] Amounts = { 10000, 10000, 100, 100, 25, 100, 12500, 15000, 50 };
        object _oldMode, _prior;
        bool _oldHidden;
        GameObject _owner, _preferences;
        RectTransform _canvas, _panel;
        HudStage _stage;
        TacticalMapController _map;
        ScrollRect _scroll;
        float _ratio;

        [SetUp]
        public void Open()
        {
            _oldMode = Mode.GetValue(null);
            _prior = Settings.GetValue(null);
            _oldHidden = WorldLabelVisibility.Hidden;
            Mode.SetValue(null, true);
            _owner = new GameObject("Map host");
            _preferences = new GameObject("Local display");
            _preferences.SetActive(false);
            Settings.SetValue(null, _preferences.AddComponent<ShowcaseSettings>());
            _canvas = (RectTransform)new GameObject("Screen", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster)).transform;
            _stage = new GameObject("Stage", typeof(RectTransform), typeof(HudStage)).GetComponent<HudStage>();
            _stage.transform.SetParent(_canvas, false);
        }

        [TearDown]
        public void Close()
        {
            Object.DestroyImmediate(_owner);
            Object.DestroyImmediate(_canvas.gameObject);
            Object.DestroyImmediate(_preferences);
            Settings.SetValue(null, _prior);
            Mode.SetValue(null, _oldMode);
            WorldLabelVisibility.Hidden = _oldHidden;
        }

        void Size(int width, int height)
        {
            _canvas.sizeDelta = new Vector2(width, height) * _ratio;
            _stage.Apply(width, height, _ratio, 1f);
            if (_map == null) return;
            _map.ApplyViewport(_stage.Viewport, 1f);
            _map.Tick();
            Canvas.ForceUpdateCanvases();
        }

        void Bind(int width, int height, float scale, float ratio)
        {
            _ratio = ratio;
            TextScale.SetValue(Settings.GetValue(null), scale);
            Size(width, height);
            var camps = new MapCamp[Amounts.Length];
            var rows = new WireCamp[camps.Length];
            for (int i = 0; i < camps.Length; i++)
            {
                camps[i] = new MapCamp((ushort)(80 + i % 3 * 192), (ushort)(80 + i / 3 * 192), 8, 1);
                rows[i] = new WireCamp { Alive = 3, Reward = new WireCampReward { Stat = (byte)i, Amount = Amounts[i] } };
            }
            var wire = new Fix3Transport();
            var me = new WireSelf { Id = 1, Faction = 4, X = 48, Y = 48, Hp = 100, MaxHp = 100, Status = 1, Weapon = (byte)WeaponId.Wand };
            var blob = new MapBlob(18, 18, new byte[324], null, new byte[324]).WithPublic(camps, null, null, null, null);
            var session = Fix3Transport.Join(wire, blob, me);
            var client = _owner.AddComponent<MatchClient>();
            client.enabled = false;
            client.Url = "ws://localhost/rail-test";
            _map = _owner.AddComponent<TacticalMapController>();
            _map.Initialize(client, _canvas, new UiDisplayPreferences(), _stage.transform);
            _map.Bind(session);
            wire.Deliver(new ServerMsg.State { Tick = 2, Items = new StateItem[] { new CampsState { Rows = rows } } });
            _map.SetOpen(true);
            Size(width, height);
            _panel = (RectTransform)_canvas.Find("TacticalMap");
            _scroll = _panel.Find("TacticalInformation/ContactsPage/CompactMapKeyScroll").GetComponent<ScrollRect>();
            Assert.IsTrue(_scroll.isActiveAndEnabled);
            Assert.IsTrue(_scroll.content.Find("Legend0/QuestPin").gameObject.activeInHierarchy);
        }

        void ScrollTo(float progress)
        {
            _scroll.StopMovement();
            _scroll.verticalNormalizedPosition = 1f - progress;
            ScrollFrame.Invoke(_scroll, null);
            Canvas.ForceUpdateCanvases();
        }

        static Rect Bounds(RectTransform target, Transform canvas)
        {
            var p = canvas.InverseTransformPoint(target.TransformPoint(target.rect.min));
            var q = canvas.InverseTransformPoint(target.TransformPoint(target.rect.max));
            return Rect.MinMaxRect(p.x, p.y, q.x, q.y);
        }

        [TestCase(640, 400, 1f, 1f)]
        [TestCase(640, 400, 1.5f, 1f)]
        [TestCase(750, 444, 1f, 1f)]
        [TestCase(800, 450, 1f, 1f)]
        [TestCase(960, 540, 1f, 2f)]
        [TestCase(960, 600, 1f, 2f)]
        [TestCase(960, 600, 1.5f, 2f)]
        public void TheSingleRealStripScrollsClipsReopensAndReturnsToKey(int width, int height, float scale, float ratio)
        {
            Bind(width, height, scale, ratio);
            var strip = (RectTransform)_panel.Find("CampRewards");
            Assert.NotNull(strip, "the tactical panel owns the real reward strip even while scrolling");
            Assert.IsTrue(strip.gameObject.activeInHierarchy);
            var icons = Enumerable.Range(0, 9).Select(i => strip.Find("KindCell" + i + "/Icon").GetComponent<Image>()).ToArray();
            Assert.AreEqual(9, _panel.GetComponentsInChildren<Image>().Count(i => i.name == "Icon" && i.transform.parent.name.StartsWith("KindCell")));
            var visible = new HashSet<int>();
            int clipped = 0, partial = 0, complete = 0;
            ScrollTo(0f);
            float original = Bounds(strip, _canvas).yMax - Bounds(_scroll.content, _canvas).yMax;
            Assert.Less(original, -1f);
            var viewport = Bounds(_scroll.viewport, _canvas);
            for (int stop = 0; stop <= 48; stop++)
            {
                ScrollTo(stop / 48f);
                if (stop == 34)
                {
                    var before = Bounds(strip, _canvas);
                    _map.SetOpen(false);
                    Canvas.ForceUpdateCanvases();
                    Assert.IsFalse(strip.gameObject.activeInHierarchy);
                    _map.SetOpen(true);
                    _map.Tick();
                    Canvas.ForceUpdateCanvases();
                    Assert.AreSame(strip, _panel.Find("CampRewards"));
                    Assert.That(Bounds(strip, _canvas).yMin, Is.EqualTo(before.yMin).Within(.15f));
                }
                float offset = Bounds(strip, _canvas).yMax - Bounds(_scroll.content, _canvas).yMax;
                Assert.That(offset, Is.EqualTo(original).Within(.15f), "scroll stop " + stop);
                for (int i = 0; i < icons.Length; i++)
                {
                    var icon = icons[i];
                    Assert.IsFalse(icon.raycastTarget);
                    var rect = Bounds(icon.rectTransform, _canvas);
                    if (rect.yMax < viewport.yMin - .2f || rect.yMin > viewport.yMax + .2f)
                    {
                        Assert.IsTrue(icon.canvasRenderer.cull, "off viewport " + i + " at " + stop);
                        clipped++;
                        continue;
                    }
                    if (rect.yMax <= viewport.yMin + .2f || rect.yMin >= viewport.yMax - .2f) continue;
                    Assert.IsFalse(icon.canvasRenderer.cull, "inside viewport " + i + " at " + stop);
                    Assert.IsTrue(icon.canvasRenderer.hasRectClipping);
                    if (rect.yMin >= viewport.yMin && rect.yMax <= viewport.yMax)
                    {
                        visible.Add(i);
                        complete++;
                    }
                    else
                    {
                        var masks = new List<RectMask2D>();
                        var nearest = MaskUtilities.GetRectMaskForClippable(icon);
                        Assert.IsNotNull(nearest);
                        MaskUtilities.GetRectMasksForClip(nearest, masks);
                        var clip = Clipping.FindCullAndClipWorldRect(masks, out bool valid);
                        Assert.IsTrue(valid);
                        Assert.That(clip.yMin, Is.GreaterThanOrEqualTo(viewport.yMin - .15f));
                        Assert.That(clip.yMax, Is.LessThanOrEqualTo(viewport.yMax + .15f));
                        partial++;
                    }
                }
            }
            Assert.AreEqual(9, visible.Count, "each reward can be seen whole");
            // This height fits every fact throughout the short scroll. The shorter 960-wide
            // fixture and enlarged type exercise both edges of the viewport.
            if (width == 960 && height == 600 && scale == 1f)
            {
                Assert.AreEqual(9 * 49, complete);
                Assert.AreEqual(0, clipped);
                Assert.AreEqual(0, partial);
            }
            else
            {
                Assert.Greater(clipped, 0);
                Assert.Greater(partial, 0);
            }
            Size(1280, 800);
            Assert.IsFalse(strip.gameObject.activeInHierarchy);
            foreach (var icon in icons)
            {
                Assert.AreEqual("Key", icon.transform.parent.parent.name);
                Assert.IsTrue(icon.gameObject.activeInHierarchy);
                Assert.IsFalse(icon.canvasRenderer.cull);
            }
            Size(width, height);
            ScrollTo(.75f);
            for (int i = 0; i < icons.Length; i++)
                Assert.AreSame(icons[i], strip.Find("KindCell" + i + "/Icon").GetComponent<Image>());
            Assert.That(Bounds(strip, _canvas).yMax - Bounds(_scroll.content, _canvas).yMax, Is.EqualTo(original).Within(.15f));
        }
    }
}
