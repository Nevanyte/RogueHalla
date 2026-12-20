using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using Roguehalla.Net.Ui;
using UnityEngine;
using UnityEngine.UI;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedFramingTests
    {
        static readonly PropertyInfo Mode = typeof(Bootstrap).GetProperty("UseSculpture", BindingFlags.Static | BindingFlags.NonPublic);
        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        object _old;
        bool _priorHidden;
        GameObject _owner;
        RectTransform _canvas;

        [SetUp]
        public void Make()
        {
            _priorHidden = WorldLabelVisibility.Hidden;
            _old = Mode.GetValue(null);
            Mode.SetValue(null, true);
            _owner = new GameObject("Framing");
            _canvas = (RectTransform)new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster)).transform;
            _canvas.sizeDelta = new Vector2(1280f, 800f);
        }

        [TearDown]
        public void Remove()
        {
            Object.DestroyImmediate(_owner);
            Object.DestroyImmediate(_canvas.gameObject);
            Mode.SetValue(null, _old);
            WorldLabelVisibility.Hidden = _priorHidden;
        }

        static void CheckBrush(MapFrameInk edge)
        {
            Assert.IsFalse(edge.raycastTarget, edge.transform.parent.name);
            if (!edge.isActiveAndEnabled) return;
            var mesh = new Mesh();
            try
            {
                using (var vertices = new VertexHelper())
                {
                    typeof(MapFrameInk).GetMethod("OnPopulateMesh", Private, null, new[] { typeof(VertexHelper) }, null)
                        .Invoke(edge, new object[] { vertices });
                    vertices.FillMesh(mesh);
                }
                Assert.That(mesh.vertexCount, Is.InRange(4, 1800), edge.transform.parent.name);
                foreach (var p in mesh.vertices) Assert.IsFalse(float.IsNaN(p.sqrMagnitude) || float.IsInfinity(p.sqrMagnitude));
            }
            finally { Object.DestroyImmediate(mesh); }
        }

        [TestCase(640, 400, false)]
        [TestCase(640, 400, true)]
        [TestCase(800, 450, true)]
        [TestCase(960, 600, false)]
        [TestCase(1280, 800, true)]
        [TestCase(1920, 1080, false)]
        public void MapFrameStaysPassiveAndPlanningControlsFit(int width, int height, bool planning)
        {
            float unit = Mathf.Clamp(Mathf.Min(width / 1280f, height / 800f), .8f, 1.5f);
            var stage = (RectTransform)new GameObject("Stage", typeof(RectTransform)).transform;
            stage.SetParent(_canvas, false);
            stage.sizeDelta = new Vector2(width / unit, height / unit);
            stage.localScale = Vector3.one * unit;
            var wire = new Fix3Transport();
            var me = new WireSelf { Id = 1, Faction = 4, X = 384, Y = 384, Hp = 100, MaxHp = 100, Status = 1, Weapon = (byte)WeaponId.Wand };
            var session = Fix3Transport.Join(wire, new MapBlob(4, 4, new byte[16]), me);
            var client = _owner.AddComponent<MatchClient>(); client.enabled = false; client.Url = "ws://localhost/framing"; client.Profile = "frame";
            var view = _owner.AddComponent<TacticalMapController>();
            view.Initialize(client, _canvas, new UiDisplayPreferences(), stage);
            view.Bind(session);
            if (planning)
            {
                wire.Deliver(new ServerMsg.Snapshot { Tick = 2, ServerTimeOverrideMs = 100, Phase = (byte)MatchPhase.Planning, Me = me });
                var choice = new WirePlan { EndsAt = 16000, Spawn0 = 5, Spawn1 = 8, Pick = 1, Boon = 0, Boons = new[] { "Health", "Attack speed" },
                    Option0 = new WirePlanOption { Index = 5, X = 256, Y = 768, Zone = 1 },
                    Option1 = new WirePlanOption { Index = 8, X = 768, Y = 768, Zone = 2 } };
                wire.Deliver(new ServerMsg.State { Tick = 2, Items = new StateItem[] { new PlanState { Value = choice } } });
            }
            else view.SetOpen(true);
            view.Tick();
            Canvas.ForceUpdateCanvases();
            Assert.AreEqual(planning, view.IsPlanning);
            var panel = (RectTransform)_canvas.Find("TacticalMap");
            var edges = _canvas.GetComponentsInChildren<MapFrameInk>(true);
            Assert.Greater(edges.Length, 10);
            foreach (var edge in edges) CheckBrush(edge);
            var surface = panel.Find("MapFrame").GetComponentInChildren<TacticalMapSurface>();
            Assert.IsTrue(surface.GetComponent<Graphic>().raycastTarget);
            var rect = surface.Rect;
            var expected = MapScreenLayout.Compute(stage.sizeDelta.x, stage.sizeDelta.y, planning ? MapScreenMode.Planning : MapScreenMode.Tab,
                Mathf.Clamp(ShowcaseSettings.Current != null ? ShowcaseSettings.Current.TextScale : 1f, 1f, 1.5f));
            Assert.AreEqual(expected.Map.W, rect.rect.width, .02f);
            Assert.AreEqual(expected.Map.H, rect.rect.height, .02f);
            for (int x = 1; x <= 9; x++)
                for (int y = 1; y <= 9; y++)
                {
                    var world = rect.TransformPoint(Rect.NormalizedToPoint(rect.rect, new Vector2(x / 10f, y / 10f)));
                    Assert.IsTrue(surface.ScreenWorld(RectTransformUtility.WorldToScreenPoint(null, world), null, out var point));
                    Assert.AreEqual(128 * x / 10f, point.x, .01f);
                    Assert.AreEqual(128 * (10 - y) / 10f, point.y, .01f);
                }
            int count = 0;
            foreach (var button in panel.GetComponentsInChildren<Button>())
            {
                if (button.name != "UndoRoute" && button.name != "ClearRoute" && button.name != "Ready" &&
                    button.name != "Spawn0" && button.name != "Spawn1" && button.name != "Boon0" && button.name != "Boon1") continue;
                var corners = new Vector3[4]; ((RectTransform)button.transform).GetWorldCorners(corners);
                foreach (var corner in corners)
                {
                    var p = panel.InverseTransformPoint(corner);
                    Assert.That(p.x, Is.InRange(panel.rect.xMin - .1f, panel.rect.xMax + .1f), button.name);
                    Assert.That(p.y, Is.InRange(panel.rect.yMin - .1f, panel.rect.yMax + .1f), button.name);
                }
                count++;
            }
            Assert.AreEqual(planning ? 7 : 2, count);
        }

        static float Light(Color source)
        {
            var c = source.linear;
            return .2126f * c.r + .7152f * c.g + .0722f * c.b;
        }

        [Test]
        public void EveryFocusedCardKeepsIvoryAndMutedTextLegible()
        {
            var drawer = _owner.AddComponent<BuildDrawer>();
            drawer.Initialize(_canvas);
            Assert.AreEqual(80, drawer.CardCount);
            for (int i = 0; i < drawer.CardCount; i++)
            {
                var button = drawer.Content.Find("Card" + i.ToString("00")).GetComponent<Button>();
                var c = button.colors;
                foreach (var bg in new[] { c.selectedColor, c.highlightedColor, c.pressedColor })
                    foreach (var fg in new[] { ShowcasePalette.Text, ShowcasePalette.MutedText })
                        Assert.GreaterOrEqual((Light(fg) + .05f) / (Light(bg) + .05f), 4.5f, button.name);
            }
        }

        [Test]
        public void QuietLobbyShortensOnlyTheVisibleWash()
        {
            var stage = (RectTransform)new GameObject("Stage", typeof(RectTransform)).transform;
            stage.SetParent(_canvas, false);
            var layout = stage.gameObject.AddComponent<HudStage>();
            layout.Apply(1280f, 800f, 1f);
            var lobby = _owner.AddComponent<HubLobbyActivityView>();
            lobby.Initialize(_canvas, null);
            lobby.ApplyViewport(layout.Viewport);
            const string data = "{\"serverNow\":1,\"rooms\":[],\"waiting\":[],\"onlineCount\":0,\"arenaLimit\":16,\"arenaRoomCount\":0,\"arenaAvailable\":true}";
            typeof(HubLobbyActivityView).GetField("_model", Private).SetValue(lobby, LobbyActivity.Parse(data));
            typeof(HubLobbyActivityView).GetField("_receivedAt", Private).SetValue(lobby, Time.realtimeSinceStartup);
            lobby.SetHub(true, true);
            var panel = (RectTransform)_canvas.Find("HubLobbyActivityPanel");
            var box = panel.rect;
            Canvas.ForceUpdateCanvases();
            typeof(HubLobbyActivityView).GetMethod("LateUpdate", Private).Invoke(lobby, null);
            Assert.AreEqual(box, panel.rect);
            var paint = (RectTransform)panel.Find("__HubPaint");
            Assert.That(paint.rect.height, Is.InRange(55f, box.height - 5f));
            Assert.AreEqual(paint.offsetMin, ((RectTransform)panel.Find("__HubEdge")).offsetMin);
            Assert.IsFalse(paint.GetComponent<Graphic>().raycastTarget);
        }
    }
}
