using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using Roguehalla.Net.Ui;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Roguehalla.Client.Tests
{
    /// <summary>Fit public rewards beside the artwork without touching map geometry or player choices.</summary>
    public sealed class SculptedWayfindingTests
    {
        static readonly PropertyInfo Mode = typeof(Bootstrap).GetProperty("UseSculpture", BindingFlags.Static | BindingFlags.NonPublic);
        static readonly ushort[] Amounts = { 10000, 10000, 100, 100, 25, 100, 12500, 15000, 50 };
        object _oldMode;
        bool _oldHidden;
        GameObject _owner;
        RectTransform _stage, _canvas;
        TacticalMapController _view;
        Fix3Transport _wire;
        WireCamp[] _rows;
        TacticalMapSurface _large;
        Transform Panel => _canvas.Find("TacticalMap");

        [SetUp]
        public void Create()
        {
            _oldMode = Mode.GetValue(null);
            _oldHidden = WorldLabelVisibility.Hidden;
            Mode.SetValue(null, true);
            _owner = new GameObject("Controls");
            _canvas = (RectTransform)new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster)).transform;
            _stage = (RectTransform)new GameObject("Stage", typeof(RectTransform)).transform;
            _stage.SetParent(_canvas, false);
        }

        [TearDown]
        public void Dispose()
        {
            Object.DestroyImmediate(_owner);
            Object.DestroyImmediate(_canvas.gameObject);
            Mode.SetValue(null, _oldMode);
            WorldLabelVisibility.Hidden = _oldHidden;
        }

        void Resize(int width, int height)
        {
            _canvas.sizeDelta = new Vector2(width, height);
            float unit = Mathf.Clamp(Mathf.Min(width / 1280f, height / 800f), .8f, 1.5f);
            _stage.localScale = new Vector3(unit, unit, 1f);
            _stage.sizeDelta = new Vector2(width / unit, height / unit);
        }

        void Present()
        {
            _view.Tick();
            Canvas.ForceUpdateCanvases();
        }

        void Open(int width, int height, bool planning, bool mixed = false)
        {
            Resize(width, height);
            var camps = new MapCamp[10];
            _rows = new WireCamp[camps.Length];
            for (int i = 0; i < camps.Length; i++)
            {
                camps[i] = new MapCamp((ushort)(72 + i % 5 * 108), (ushort)(128 + i / 5 * 266), 8, 1);
                byte k = (byte)(i == 9 ? 2 : i);
                var amount = i == 9 && mixed ? (ushort)50 : Amounts[k];
                _rows[i] = new WireCamp { MobType = 0, Alive = 3, Elite = (byte)(i == 1 ? 1 : 0),
                    Reward = new WireCampReward { Stat = k, Amount = amount } };
            }
            var me = new WireSelf { Id = 1, Faction = 4, X = 48, Y = 48, Hp = 100, MaxHp = 100, Status = 1, Weapon = (byte)WeaponId.Wand };
            _wire = new Fix3Transport();
            var map = new MapBlob(18, 18, new byte[324], null, new byte[324]).WithPublic(camps, null, null, null, null);
            var session = Fix3Transport.Join(_wire, map, me);
            var client = _owner.AddComponent<MatchClient>();
            client.enabled = false; client.Url = "ws://localhost/wayfinding";
            _view = _owner.AddComponent<TacticalMapController>();
            _view.Initialize(client, _canvas, new UiDisplayPreferences(), _stage);
            _view.Bind(session);
            _wire.Deliver(new ServerMsg.State { Tick = 2, Items = new StateItem[] { new CampsState { Rows = _rows } } });
            if (planning)
            {
                _wire.Deliver(new ServerMsg.Snapshot { Tick = 3, ServerTimeOverrideMs = 150, Phase = (byte)MatchPhase.Planning, Me = me });
                var plan = new WirePlan { EndsAt = 10000, Spawn0 = 5, Spawn1 = 8, Pick = 1, Boon = 0, Boons = new[] { "First boon", "Second boon" },
                    Option0 = new WirePlanOption { Index = 5, X = 64, Y = 64, Zone = 1 },
                    Option1 = new WirePlanOption { Index = 8, X = 96, Y = 96, Zone = 2 } };
                _wire.Deliver(new ServerMsg.State { Tick = 3, Items = new StateItem[] { new PlanState { Value = plan } } });
            }
            else _view.SetOpen(true);
            Present();
            _large = Panel.Find("MapFrame").GetComponentInChildren<TacticalMapSurface>(true);
            Assert.AreEqual(planning, _view.IsPlanning);
            Assert.AreEqual(10, _large.Marks.CampMarkerCount);
        }

        [TestCase(640, 400, false)]
        [TestCase(640, 400, true)]
        [TestCase(800, 450, false)]
        [TestCase(960, 540, true)]
        [TestCase(1280, 800, true)]
        [TestCase(1280, 800, false)]
        public void EachFixedFactIsVisibleOnceAndTheWholePlaneKeepsItsInverse(int width, int height, bool planning)
        {
            Open(width, height, planning);
            var marks = _large.Marks;
            Assert.IsTrue(marks.CampFactsInKey);
            Assert.AreEqual(9, marks.CampKey.Count);
            var words = Panel.GetComponentsInChildren<TMP_Text>();
            for (int i = 0; i < CampAmountKey.Kinds; i++)
            {
                var word = words.Single(t => t.text == marks.CampKey.CellText(i));
                var image = word.transform.parent.Find("Icon").GetComponent<Image>();
                Assert.AreEqual("Ink HUD / Stat " + i, image.sprite.name);
                Assert.IsFalse(image.raycastTarget);
                Assert.IsFalse(word.raycastTarget);
            }
            Assert.AreEqual(0, words.Count(t => t.name.StartsWith("CampBadgeText")));
            Assert.AreEqual(10, marks.GetComponentsInChildren<Image>().Count(x => x.name.StartsWith("CampBadgeIcon")));
            Assert.IsTrue(_large.GetComponent<Graphic>().raycastTarget);
            var surface = _large.Rect;
            for (int x = 1; x < 10; x++) for (int y = 1; y < 10; y++)
            {
                var p = Rect.NormalizedToPoint(surface.rect, new Vector2(x / 10f, y / 10f));
                var screen = RectTransformUtility.WorldToScreenPoint(null, surface.TransformPoint(p));
                Assert.IsTrue(_large.ScreenWorld(screen, null, out var world));
                Assert.That(world.x, Is.EqualTo(18f * 32 * x / 10f).Within(.05f));
                Assert.That(world.y, Is.EqualTo(18f * 32 * (10 - y) / 10f).Within(.05f));
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void AVariableKindKeepsBothNumbersOnTheirCamps(bool planning)
        {
            Open(640, 400, planning, true);
            Assert.IsFalse(_large.Marks.CampKey.IsFixed(2));
            var words = Panel.GetComponentsInChildren<TMP_Text>().Where(x => x.name.StartsWith("CampBadgeText")).Select(x => x.text);
            CollectionAssert.AreEquivalent(new[] { "+3%", "+1.5%" }, words.ToArray());
            var marks = _large.Marks;
            var images = marks.GetComponentsInChildren<Image>();
            foreach (int index in new[] { 2, 9 })
            {
                var box = marks.CampTextRect(index);
                Assert.IsTrue(box.HasValue);
                var owner = images.Single(x => x.name == "CampBadgeIcon" + index).rectTransform;
                var at = owner.anchoredPosition;
                var r = box.Value;
                var edge = new Vector2(Mathf.Clamp(at.x, r.xMin, r.xMax), Mathf.Clamp(at.y, r.yMin, r.yMax));
                float gap = Vector2.Distance(edge, at) - owner.rect.width * .5f;
                Assert.That(gap, Is.InRange(0f, 4f), "amount must stay attached to its own icon");
                Assert.IsTrue(marks.rectTransform.rect.Contains(r.center));
            }
            Assert.IsFalse(marks.CampTextRect(2).Value.Overlaps(marks.CampTextRect(9).Value));
        }

        [Test]
        public void ResizingReusesThePublicCellsAndRestoresTheStandardKey()
        {
            Open(640, 400, false);
            var strip = Panel.Find("CampRewards");
            Assert.IsTrue(strip.gameObject.activeInHierarchy);
            var before = strip.Find("KindCell2");
            Resize(1280, 800); Present();
            Assert.IsFalse(strip.gameObject.activeInHierarchy);
            Assert.IsTrue(before.gameObject.activeInHierarchy);
            Assert.AreEqual("Key", before.parent.name);
            Resize(640, 400); Present();
            Assert.AreSame(before, strip.Find("KindCell2"));
            Assert.IsTrue(strip.gameObject.activeInHierarchy);
        }

        [Test]
        public void CompactPlanKeepsAllNamesWithTheirSymbolsAndRestoresThemAfterResize()
        {
            Open(640, 400, true);
            var key = Panel.Find("ZoneLegend");
            Assert.IsTrue(key.gameObject.activeInHierarchy);
            Assert.AreEqual(MapZones.Count, key.GetComponentsInChildren<TMP_Text>().Length);
            for (int r = 1; r <= MapZones.Count; r++)
            {
                var chip = key.Find("Zone" + r);
                Assert.AreEqual(MapZones.Name(r), chip.Find("Name").GetComponent<TMP_Text>().text);
                var icon = chip.Find("Icon").GetComponent<Image>();
                Assert.IsNotNull(icon.sprite);
                Assert.IsFalse(icon.raycastTarget);
            }
            Resize(1280, 800); Present();
            Assert.IsFalse(key.gameObject.activeInHierarchy);
            Resize(640, 400); Present();
            Assert.IsTrue(key.gameObject.activeInHierarchy);
            Assert.AreEqual(MapZones.Count, key.GetComponentsInChildren<TMP_Text>().Length);
        }

        [Test]
        public void ASpawnSealStaysInsideItsOriginalButtonAndDoesNotBlockInput()
        {
            Open(640, 400, true, true);
            var pins = Panel.GetComponentsInChildren<Button>().Where(b => b.name.StartsWith("SpawnMarker")).ToArray();
            Assert.AreEqual(2, pins.Length);
            var anchors = pins.Select(b => b.image.rectTransform.anchorMin).ToArray();
            foreach (int w in new[] { 640, 1280, 640 })
            {
                Resize(w, w * 5 / 8);
                Present();
                for (int i = 0; i < pins.Length; i++)
                {
                    var pin = pins[i].image;
                    var button = pin.rectTransform;
                    Assert.IsTrue(pin.raycastTarget);
                    Assert.AreEqual(new Vector2(44f, 34f), button.rect.size);
                    Assert.AreEqual(anchors[i], button.anchorMin);
                    Assert.AreEqual(button.anchorMin, button.anchorMax);
                    Assert.AreEqual(Vector2.zero, button.anchoredPosition);
                    var seal = (RectTransform)button.Find("Seal");
                    Assert.IsTrue(seal.GetComponentsInChildren<Graphic>().All(g => !g.raycastTarget));
                    var label = seal.GetComponentInChildren<TMP_Text>();
                    Assert.AreEqual((i + 1).ToString(), label.text);
                    Assert.LessOrEqual(Mathf.Abs(seal.anchoredPosition.x) + seal.rect.width * .5f, 22.01f);
                    Assert.LessOrEqual(Mathf.Abs(seal.anchoredPosition.y) + seal.rect.height * .5f, 17.01f);
                }
            }
        }

        [Test]
        public void ComparisonModeKeepsInlinePlanningValues()
        {
            Mode.SetValue(null, false);
            Open(640, 400, true);
            Assert.IsFalse(_large.Marks.CampFactsInKey);
            Assert.IsNull(Panel.Find("CampRewards"));
            Assert.GreaterOrEqual(Panel.GetComponentsInChildren<TMP_Text>().Count(t => t.name.StartsWith("CampBadgeText")), 10);
        }

        [Test]
        public void SmallHallPreservesEveryInstructionInTwoLines()
        {
            Resize(640, 400);
            var hall = _owner.AddComponent<HubAtriumView>();
            hall.Initialize(_stage, null);
            hall.SetVisible(true);
            hall.ApplyArea(0, 0, 432, 346);
            var text = _stage.GetComponentsInChildren<TMP_Text>().Single(x => x.name == "StationMessage");
            foreach (float scale in new[] { 1f, 1.5f })
            {
                MythicUi.ApplyTextScale(_stage, scale);
                Canvas.ForceUpdateCanvases();
                text.ForceMeshUpdate();
                Assert.IsFalse(text.isTextOverflowing);
                Assert.AreEqual(2, text.textInfo.lineCount);
                Assert.That(text.fontSize, Is.GreaterThanOrEqualTo(12f));
                Assert.AreEqual(HubAtriumView.DefaultHint, hall.Prompt);
            }
            hall.ApplyArea(0, 0, 820, 610);
            Assert.AreEqual(HubAtriumView.DefaultHint, text.text);
        }
    }
}
