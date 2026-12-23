using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Roguehalla.Client.Tests
{
    /// <summary>
    /// P-UI-SMALL-1: the real lobby (launch panel, wordmark and hub room) with the shipped art, laid out on a canvas whose one unit is one
    /// window pixel. Text is at least the floor; nothing important leaves the window or lands on something else; every button can be hit.
    /// A control inside a ScrollRect may be scrolled out of sight, except the ones a player needs to start a run.
    /// </summary>
    public sealed class LobbyWindowSizeEditModeTests
    {
        const float MinHitPx = 16f;

        GameObject _canvas, _owner, _activity;
        RectTransform _root;
        LaunchScreenView _view;
        bool _art;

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

        void Open(Vector2Int window, bool returning)
        {
            _canvas = new GameObject("Lobby window", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
            _canvas.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            _root = (RectTransform)_canvas.transform;
            _root.sizeDelta = window;
            var menu = (RectTransform)new GameObject("JoinMenu", typeof(RectTransform)).transform;
            menu.SetParent(_root, false);
            menu.anchorMin = Vector2.zero; menu.anchorMax = Vector2.one; menu.offsetMin = menu.offsetMax = Vector2.zero;
            _owner = new GameObject("Lobby owner");
            _view = _owner.AddComponent<LaunchScreenView>();
            _view.Build(menu);
            _view.Atrium.SetVisible(true);      // as MatchHud does on the menu
            _activity = new GameObject("Lobby activity owner");
            var activity = _activity.AddComponent<HubLobbyActivityView>();
            activity.Initialize(_root, null);
            activity.SetHub(true, true);
            _view.StageScaler.ViewportChanged += activity.ApplyViewport;
            _view.StageScaler.Apply(window.x, window.y, 1f);
            if (returning) _view.SetRecord("12,480", "37 runs · 5 victories · 112 kills");
            else _view.SetRecordEmpty("Choose a callsign.\nThen select Start Run.");
            _view.SetPlay("START RUN", true, false);
            _view.SetMessages(null, returning ? "" : "Type a callsign to start.");
            Settle();
        }

        void Settle()
        {
            Canvas.ForceUpdateCanvases();
            foreach (var fit in _canvas.GetComponentsInChildren<MythicTextScale>(true)) if (fit.isActiveAndEnabled) fit.Refit();
            Canvas.ForceUpdateCanvases();
        }

        static IEnumerable<TMP_Text> Shown(GameObject root) => root.GetComponentsInChildren<TMP_Text>(false)
            .Where(t => t.enabled && t.color.a > .05f && t.text != null && t.text.Trim('\u200b', ' ', '\n').Length > 0);

        static string Path(Transform t) => t.parent == null || t.parent.name == "LaunchStage" ? t.name : Path(t.parent) + "/" + t.name;

        Rect Window => new Rect(-.5f, -.5f, _root.rect.width + 1f, _root.rect.height + 1f);
        bool OnScreen(Rect r) => r.xMin >= Window.xMin && r.yMin >= Window.yMin && r.xMax <= Window.xMax && r.yMax <= Window.yMax;

        /// <summary>On screen, or reachable by scrolling a viewport that is itself on screen and tall enough to use.</summary>
        bool Reachable(RectTransform item, Rect drawn)
        {
            var scroll = item.GetComponentInParent<ScrollRect>();
            if (scroll == null) return OnScreen(drawn);
            var view = WindowSizeSweep.In(_root, scroll.viewport != null ? scroll.viewport : (RectTransform)scroll.transform);
            var content = WindowSizeSweep.In(_root, scroll.content);
            return OnScreen(view) && view.height >= 40f && drawn.xMin >= view.xMin - 1f && drawn.xMax <= view.xMax + 1f
                && (scroll.vertical || (drawn.yMin >= view.yMin - 1f && drawn.yMax <= view.yMax + 1f))
                && drawn.yMin >= content.yMin - 1f && drawn.yMax <= content.yMax + 1f;
        }

        public static IEnumerable<TestCaseData> Cases()
        {
            foreach (var size in WindowSizeSweep.Sizes)
                foreach (bool returning in new[] { false, true })
                    yield return new TestCaseData(size, returning).SetName("{m}(" + size.x + "x" + size.y + (returning ? ",returning)" : ",first run)"));
        }

        [TestCaseSource(nameof(Cases))]
        public void LobbyTextIsAtLeastTheFloor(Vector2Int window, bool returning)
        {
            Open(window, returning);
            var small = Shown(_canvas).Select(t => (t, px: WindowSizeSweep.Pixels(_root, t)))
                .Where(x => x.px < WindowSizeSweep.MinTextPx - .05f)
                .Select(x => Path(x.t.transform) + " '" + x.t.text.Replace("\n", " ") + "' " + x.px.ToString("0.0") + "px").ToList();
            Assert.That(small, Is.Empty, "text under " + WindowSizeSweep.MinTextPx + " screen px:\n" + string.Join("\n", small));
        }

        [TestCaseSource(nameof(Cases))]
        public void LobbyTextStaysInTheWindowAndOffOtherText(Vector2Int window, bool returning)
        {
            Open(window, returning);
            var faults = new List<string>();
            var labels = Shown(_canvas).Where(t => !t.transform.parent.name.Contains("Shadow"))
                .Select(t => (t, ink: WindowSizeSweep.Ink(_root, t))).Where(x => x.ink != Rect.zero).ToList();
            Assert.That(labels.Count, Is.GreaterThan(10), "premise: the lobby has its words");
            foreach (var x in labels)
                if (!Reachable(x.t.rectTransform, x.ink)) faults.Add("off screen: " + Path(x.t.transform) + " " + x.ink);
            for (int i = 0; i < labels.Count; i++)
                for (int j = 0; j < i; j++)
                    if (WindowSizeSweep.Collide(labels[i].ink, labels[j].ink))
                        faults.Add("on each other: '" + labels[i].t.text + "' and '" + labels[j].t.text + "'");
            // A label inside a button stays inside it.
            foreach (var x in labels)
            {
                var button = x.t.GetComponentInParent<Button>();
                if (button == null) continue;
                var box = WindowSizeSweep.In(_root, (RectTransform)button.transform);
                if (x.ink.xMin < box.xMin - 1f || x.ink.xMax > box.xMax + 1f || x.ink.yMin < box.yMin - 2f || x.ink.yMax > box.yMax + 2f)
                    faults.Add("spills its button: '" + x.t.text + "' " + x.ink + " in " + box);
            }
            Assert.That(faults, Is.Empty, string.Join("\n", faults));
        }

        /// <summary>The last raycast graphic in draw order under a point: what a click there lands on.</summary>
        Graphic TopAt(Vector2 point)
        {
            Graphic top = null;
            foreach (var g in _canvas.GetComponentsInChildren<Graphic>(false))
            {
                if (!g.enabled || !g.raycastTarget || !WindowSizeSweep.In(_root, g.rectTransform).Contains(point)) continue;
                if (g.GetComponentsInParent<CanvasGroup>().Any(c => !c.blocksRaycasts)) continue;
                var mask = g.GetComponentInParent<RectMask2D>();
                if (mask != null && !WindowSizeSweep.In(_root, (RectTransform)mask.transform).Contains(point)) continue;
                top = g;
            }
            return top;
        }

        [TestCaseSource(nameof(Cases))]
        public void EveryLobbyButtonCanBeHit(Vector2Int window, bool returning)
        {
            Open(window, returning);
            var controls = _canvas.GetComponentsInChildren<Selectable>(false).Where(s => s.enabled && !(s is Scrollbar)).ToList();
            Assert.That(_view.Atrium.Room.GetComponentsInChildren<Button>(false).Length, Is.EqualTo(13), "premise: the room's stations are up");
            Assert.That(controls.Count, Is.GreaterThanOrEqualTo(28), "premise: the panel's controls and the room's stations");
            var needed = new List<Selectable> { _view.Callsign, _view.Load, _view.Play, _view.Training };
            needed.AddRange(_view.Houses);
            var faults = new List<string>();
            foreach (var need in needed)
                if (!need.gameObject.activeInHierarchy || !OnScreen(WindowSizeSweep.In(_root, (RectTransform)need.transform)))
                    faults.Add("needed to start a run but not on screen: " + Path(need.transform));
            foreach (var control in controls)
            {
                var rect = (RectTransform)control.transform;
                var box = WindowSizeSweep.In(_root, rect);
                if (!Reachable(rect, box)) { faults.Add("off screen: " + Path(rect) + " " + box); continue; }
                if (box.width < MinHitPx || box.height < MinHitPx) faults.Add("too small to hit: " + Path(rect) + " " + box.width.ToString("0") + "x" + box.height.ToString("0"));
                if (!OnScreen(box)) continue;      // scrolled out: checked for reach above
                var hit = TopAt(box.center);
                if (hit != null && !hit.transform.IsChildOf(rect)) faults.Add("covered: " + Path(rect) + " by " + Path(hit.transform));
            }
            Assert.That(faults, Is.Empty, string.Join("\n", faults));
        }
    }
}
