using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Roguehalla.Client.Tests
{
    /// <summary>
    /// P-UI-SMALL-1 review fixes: the lobby after a resize, after a faction pick and at its smallest window, under the game's own
    /// 1920x1080 canvas scaler. Nothing here refits text by hand, so a label left small by the code stays small.
    /// </summary>
    public sealed class LobbySmallWindowEditModeTests
    {
        GameObject _canvas, _owner, _activity;
        RectTransform _root;
        LaunchScreenView _view;
        bool _art;
        float _factor;

        [SetUp]
        public void SetUp() => _art = WindowSizeSweep.Sculpture(true);

        [TearDown]
        public void TearDown()
        {
            if (_activity != null) Object.DestroyImmediate(_activity);
            if (_owner != null) Object.DestroyImmediate(_owner);
            if (_canvas != null) Object.DestroyImmediate(_canvas);
            WindowSizeSweep.Sculpture(_art);
        }

        void Open(int width, int height)
        {
            _canvas = new GameObject("Small lobby", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            _canvas.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            var scaler = _canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = .5f;
            _root = (RectTransform)_canvas.transform;
            var menu = (RectTransform)new GameObject("JoinMenu", typeof(RectTransform)).transform;
            menu.SetParent(_root, false);
            menu.anchorMin = Vector2.zero; menu.anchorMax = Vector2.one; menu.offsetMin = menu.offsetMax = Vector2.zero;
            _owner = new GameObject("Lobby owner");
            _view = _owner.AddComponent<LaunchScreenView>();
            _view.Build(menu);
            _activity = new GameObject("Lobby activity owner");
            var activity = _activity.AddComponent<HubLobbyActivityView>();
            activity.Initialize(_root, null);
            activity.SetHub(true, true);
            _view.StageScaler.ViewportChanged += activity.ApplyViewport;
            Resize(width, height);
            _view.Atrium.SetVisible(true);
            Canvas.ForceUpdateCanvases();
        }

        void Resize(int width, int height)
        {
            _factor = HudLayout.CanvasScalerFactor(width, height);
            _root.sizeDelta = new Vector2(width / _factor, height / _factor);
            _view.StageScaler.Apply(width, height, _factor);
            Canvas.ForceUpdateCanvases();
        }

        /// <summary>Em size in window pixels: the root's units are canvas units.</summary>
        float Pixels(TMP_Text text) => WindowSizeSweep.Pixels(_root, text) * _factor;

        static Rect World(RectTransform item)
        {
            var corners = new Vector3[4];
            item.GetWorldCorners(corners);
            return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
        }

        [Test]
        public void TheRecordIsDrawnAfterASmallWindowGrows()
        {
            Open(640, 360);
            _view.SetRecordEmpty("Choose a callsign");
            Canvas.ForceUpdateCanvases();
            Resize(1440, 900);
            _view.SetRecord("12,480", "37 runs");
            Canvas.ForceUpdateCanvases();
            var shown = _view.Panel.Find("RecordCard").GetComponentsInChildren<TMP_Text>(false).Where(t => t.text == "12,480" || t.text == "37 runs").ToList();
            Assert.That(shown.Count, Is.EqualTo(2), "premise: the balance and the run count");
            foreach (var text in shown) Assert.That(text.canvasRenderer.cull, Is.False, text.text + " is drawn");
        }

        [TestCase(640, 360)]
        [TestCase(800, 450)]
        public void ABackedStationNameSitsOnItsPlateAndNotUnderIt(int width, int height)
        {
            Open(width, height);
            _view.SetFaction(2);
            Canvas.ForceUpdateCanvases();
            var backed = new List<string>();
            foreach (var button in _view.Atrium.Room.GetComponentsInChildren<Button>(false))
            {
                var plate = button.transform.Find("NameBacking") as RectTransform;
                if (plate == null || !plate.gameObject.activeSelf) continue;
                backed.Add(button.name);
                var box = button.transform.Find("NameBox");
                Assert.That(plate.GetSiblingIndex(), Is.LessThan(box.GetSiblingIndex()), button.name + ": the plate is drawn before the name");
                var ink = WindowSizeSweep.Ink(_root, box.GetComponentInChildren<TMP_Text>());
                Assert.That(WindowSizeSweep.In(_root, plate).Contains(ink.center), Is.True, button.name + ": the name is on its plate");
            }
            Assert.That(backed, Does.Contain("Station_Training").And.Contain("Station_Achievements"), "premise: the names that overhang");
        }

        [TestCase(640, 360)]
        [TestCase(800, 450)]
        [TestCase(960, 600)]
        public void EveryStationLabelStaysReadableThroughFactionPicks(int width, int height)
        {
            Open(width, height);
            var faults = new List<string>();
            void Check(string when)
            {
                var labels = _view.Atrium.Room.GetComponentsInChildren<TMP_Text>(false).Where(t => t.enabled && !string.IsNullOrEmpty(t.text)).ToList();
                Assert.That(labels.Count, Is.GreaterThanOrEqualTo(13), "premise: the stations have their names");
                faults.AddRange(labels.Where(t => Pixels(t) < WindowSizeSweep.MinTextPx - .05f).Select(t => when + ": '" + t.text + "' " + Pixels(t).ToString("0.0") + "px"));
            }
            Check("start-up");
            foreach (int faction in new[] { 0, 2, 4, 1 })
            {
                _view.SetFaction(faction);
                Check("faction " + faction);
            }
            Assert.That(faults, Is.Empty, string.Join("\n", faults));
        }

        [Test]
        public void ThePlayerCountCardCoversNoStationAndReadsAtTheSmallestWindow()
        {
            Open(640, 360);
            var card = (RectTransform)_root.Find("HubLobbyActivityPanel");
            var box = World(card);
            var stations = _view.Atrium.Room.GetComponentsInChildren<Button>(false);
            Assert.That(stations.Length, Is.EqualTo(13), "premise: the room's stations");
            var covered = stations.Where(s => World((RectTransform)s.transform).Overlaps(box)).Select(s => s.name).ToList();
            Assert.That(covered, Is.Empty, string.Join(", ", covered));
            var body = card.GetComponentInChildren<TMP_Text>();
            body.ForceMeshUpdate();
            Assert.That(Pixels(body), Is.GreaterThanOrEqualTo(WindowSizeSweep.MinTextPx - .05f));
            Assert.That(body.textInfo.characterInfo.Take(body.textInfo.characterCount).Count(c => c.isVisible), Is.GreaterThan(10), "the count line is drawn");
        }
    }
}
