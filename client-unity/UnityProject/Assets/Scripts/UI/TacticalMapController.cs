using System;
using System.Collections.Generic;
using System.Text;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using Roguehalla.Net.Ui;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using MapRect = Roguehalla.Net.Ui.MapRect;   // Net.Protocol gained a MapRect (P-WIRE17-MAP-3): the map screen's is meant here
using UnityEngine.UI;

namespace Roguehalla.Client
{
    /// <summary>Local map/planning presentation. All selections go through the normal validated input sender.</summary>
    public sealed partial class TacticalMapController : MonoBehaviour
    {
        const float Tile = 32f;
        const double PreviewSpeed = 170d;
        /// <summary>Test seam (P-UI-TABMAP-FLOW-1): the controller's clock in seconds; the real unscaled clock unless a test replaces it.</summary>
        public static Func<double> SecondsClock = () => UnityEngine.Time.realtimeSinceStartupAsDouble;
        static double Now => SecondsClock();
        /// <summary>Test-visible: how many times the Tab map surface / the minimap surface was presented (marks rebuilt).</summary>
        public int LargePresentCount { get; private set; }
        public int MinimapPresentCount { get; private set; }
        void PresentLarge() { LargePresentCount++; _large.Present(_bound, ShowRoute ? _routePoints : null); if (_large.Map != null) _largeFresh = true; ApplyCampKey(); }
        void PresentMini()
        {
            MinimapPresentCount++;
            _mini.Present(_bound, ShowRoute ? _routePoints : null);
            ShowQuestStep(_miniMarks.Direction);
            if (_mini.Map != null) _miniFresh = true;
        }
        MatchClient _client;
        UiDisplayPreferences _prefs;
        Session _bound;
        RectTransform _panel, _miniRoot, _planningRail, _runRail;
        TacticalMapSurface _large, _mini;
        MapFrameInk _miniChrome;
        MapMarginInk _miniMargin;
        TacticalMapMarks _largeMarks, _miniMarks;
        QuestHandle? _trackedQuest;
        TMP_Text _title, _routeText, _contactsText;
        readonly RouteState _route = new RouteState();
        readonly UiInputGate _mapKeys = new UiInputGate();
        PlanningSelections _selections = new PlanningSelections();
        readonly MinimapGesture _miniGesture = new MinimapGesture();
        readonly List<InterpActor> _contacts = new List<InterpActor>();
        RoutePlanSnapshot _routePlan;
        IReadOnlyList<RoutePoint> _routePoints = Array.Empty<RoutePoint>();
        string _storageKey;
        uint _timelineEpoch;
        int _lastContactsSnapshot = -1;
        WeaponCounterGuide _counterGuide;
        RectTransform _contactRail, _counterRail;
        HudStage _counterStage;
        RectTransform _planningQuestBox;
        TMP_Text _planningQuestsText;
        bool _routeStorageDirty;
        double _nextPaint, _nextPath;
        bool _largeFresh, _miniFresh;
        const double HeartbeatSeconds = .25d;
        bool _factsDirty = true;
        bool _mapOpen;
        bool _minimapSuppressed;
        public bool ToggleMode => _prefs.MapToggle;
        public bool ShowRoute => _prefs.ShowRoute;
        public bool IsPlanning => _bound?.Collections.Plan != null && _bound.LastResult == null && (_bound.State == SessionState.InMatch || _bound.State == SessionState.Reconnecting || _bound.State == SessionState.HelloSent);
        public bool IsOpen => _panel != null && _panel.gameObject.activeSelf;
        public bool IsPeeking => _miniGesture.IsPeeking;
        public bool ContainsFocus => IsOpen && EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null && EventSystem.current.currentSelectedGameObject.transform.IsChildOf(_panel);
        public bool PointerBlocked => IsOpen || IsPeeking;
        public Vector2 PeekAt => _miniGesture.PeekPoint.HasValue ? new Vector2((float)_miniGesture.PeekPoint.Value.X, (float)_miniGesture.PeekPoint.Value.Y) : Vector2.zero;

        RectTransform _stage, _titleRect, _frameRect, _legendRect, _keyRoot, _zoneLegend, _planBar, _questScroll, _contactScroll;
        Image _planBarFill;
        TMP_Text _hint, _timer, _questsText, _inViewHeading, _questHeading;
        UnityEngine.UI.Button _close, _undo, _clear;
        readonly RectTransform[] _chips = new RectTransform[MapZones.Count + 1];
        readonly MinimapGesture _largeGesture = new MinimapGesture();
        MapScreenLayout _layout;
        Vector2 _layoutSize; MapScreenMode _layoutMode; float _layoutScale = -1f, _layoutPx = -1f;
        double _planTotalMs;
        int _ownZone = -1;

        static void Put(RectTransform rect, MapRect m) { HudUi.Place(rect, HudAnchor.TopLeft, m.X, m.Y, m.W, m.H); }

        static Image GlyphImage(Transform parent, string name, MapGlyph glyph, Color color, float size, float x, float y)
        {
            float full = size * 64f / 52f;
            var rect = HudUi.At(parent, name, x - (full - size) / 2f, y - (full - size) / 2f, full, full);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = MapGlyphs.Sprite(glyph); image.color = color; image.preserveAspect = true; image.raycastTarget = false;
            return image;
        }

        public void Initialize(MatchClient client, Transform root, UiDisplayPreferences preferences = null, Transform hudStage = null)
        {
            _client = client;
            _prefs = preferences ?? new UiDisplayPreferences();
            var theme = UiTheme.Current;
            _stage = hudStage as RectTransform;
            _counterStage = _stage != null ? _stage.GetComponent<HudStage>() : null;
            // The panel is a stage-sized, stage-scaled rect (legacy units), so every number below is in HUD units.
            _panel = MythicUi.Rect(root, "TacticalMap", Vector2.zero, Vector2.one);
            var scrim = HudUi.Fill(_panel, "Scrim", UiTheme.With(theme.OutlineDark, .5f), true);
            scrim.rectTransform.offsetMin = new Vector2(-4000f, -4000f); scrim.rectTransform.offsetMax = new Vector2(4000f, 4000f);
            _scrim = scrim;
            BuildSheet(theme);
            _titleRect = HudUi.Box(_panel, "MapTitle", HudAnchor.TopLeft, 0, 0, 100, 30);
            _title = HudUi.Label(_titleRect, "MapHeading", "TACTICAL MAP", 20f, theme.Accent, TextAlignmentOptions.MidlineLeft, false, UiFontRole.Display);
            _hint = HudUi.Label(_titleRect, "MapHint", "", 11f, theme.TextSecondary, TextAlignmentOptions.MidlineRight);
            BuildPhaseLabel(theme);
            _timer = HudUi.Label(_titleRect, "PlanTimer", "", 26f, theme.Accent, TextAlignmentOptions.MidlineRight, false, UiFontRole.Display);
            _close = HudUi.Button(_titleRect, "CloseMap", "Close · Tab", HudAnchor.TopRight, 0, 4, 84, 24, () => SetOpen(false), 11f);
            _planBar = HudUi.Box(_titleRect, "PlanProgress", HudAnchor.BottomLeft, 0, 0, 100, 3);
            HudUi.Fill(_planBar, "Track", UiTheme.With(theme.Border, .35f));
            _planBarFill = HudUi.Fill(_planBar, "Fill", theme.AccentDim);
            MapFrameInk.Attach(_titleRect, MapFrameInk.Finish.Header);
            MapFrameInk.Attach((RectTransform)_close.transform, MapFrameInk.Finish.Chip);

            _frameRect = HudUi.Box(_panel, "MapFrame", HudAnchor.TopLeft, 0, 0, 100, 100);
            HudUi.Surface(_frameRect, theme.SurfaceSunken, theme.CornerRadiusLarge, theme.Border, true, false);
            var mapRect = HudUi.Inset(_frameRect, "PublicMap", MapScreenLayout.FramePad, MapScreenLayout.FramePad, MapScreenLayout.FramePad, MapScreenLayout.FramePad);
            _publicMap = mapRect;
            _large = mapRect.gameObject.AddComponent<TacticalMapSurface>(); _large.LayoutOwnsRect = true; _large.Initialize();
            _largeMarks = _large.GetComponentInChildren<TacticalMapMarks>(); _largeMarks.Large = true;
            MapFrameInk.Attach(_frameRect, MapFrameInk.Finish.Map);
            _large.Pressed = LargePress; _large.Dragged = LargeDrag; _large.PointerReleased = LargeRelease; _large.Aborted = ReleaseLarge;
            // Zone legend under the map (Tab): icon + name per zone, so zones read without colour.
            _legendRect = HudUi.Box(_panel, "ZoneLegend", HudAnchor.TopLeft, 0, 0, 100, 30);
            _zoneLegend = _legendRect;
            for (int r = 1; r <= MapZones.Count; r++)
            {
                var chip = HudUi.Box(_legendRect, "Zone" + r, HudAnchor.TopLeft, 0, 0, 100, 26);
                HudUi.Surface(chip, theme.SurfaceRaised, theme.CornerRadiusSmall, theme.Border, false, false);
                MapFrameInk.Attach(chip, MapFrameInk.Finish.Chip);
                GlyphImage(chip, "Icon", MapGlyphs.ForShape(MapZones.Shape(r)), theme.ZoneColor(r), 14f, 6f, 6f);
                var name = HudUi.Label(chip, "Name", MapZones.Name(r), 11f, theme.TextPrimary, TextAlignmentOptions.MidlineLeft);
                ((RectTransform)name.transform).offsetMin = new Vector2(26f, ((RectTransform)name.transform).offsetMin.y);
                _chips[r] = chip;
            }

            BuildPlanningRail(theme);
            _planningQuestBox = HudUi.Box(_panel, "PlanningQuests", HudAnchor.TopLeft, 0, 0, 260, 240);
            HudUi.Surface(_planningQuestBox, theme.SurfaceRaised, theme.CornerRadiusSmall, theme.Border, false, false);
            var planningQuestHeading = HudUi.Label(_planningQuestBox, "Heading", "KNOWN QUESTS", 11f, theme.Accent, TextAlignmentOptions.MidlineLeft, false, UiFontRole.Display);
            HudUi.Place(planningQuestHeading.rectTransform, HudAnchor.TopLeft, 8f, 5f, 244f, 16f);
            _planningQuestsText = MythicUi.ScrollText(_planningQuestBox, "QuestList", "Waiting for public quest list…", Vector2.zero, Vector2.one, 12.5f);
            var planningQuestTextRect = (RectTransform)_planningQuestsText.transform.parent.parent;
            planningQuestTextRect.anchorMin = Vector2.zero; planningQuestTextRect.anchorMax = Vector2.one;
            planningQuestTextRect.offsetMin = new Vector2(8f, 6f); planningQuestTextRect.offsetMax = new Vector2(-8f, -24f);
            _routeText = HudUi.Label(_panel, "RouteSummary", "Click the map to add a route stop", 11f, theme.TextSecondary, TextAlignmentOptions.TopLeft, false, UiFontRole.Body, true);
            _undo = HudUi.Button(_panel, "UndoRoute", "Undo stop", HudAnchor.TopLeft, 0, 0, 100, 26, () => { _route.Undo(); _routeStorageDirty = true; _nextPath = 0; MarkNews(); }, 11f);
            _clear = HudUi.Button(_panel, "ClearRoute", "Clear route", HudAnchor.TopLeft, 0, 0, 100, 26, () => { _route.Clear(); _routeStorageDirty = true; _nextPath = 0; MarkNews(); }, 11f);

            // Tab columns: left = map key + contacts in view, right = weapon guide + quests/traders.
            _runRail = MythicUi.Rect(_panel, "TacticalInformation", Vector2.zero, Vector2.one);
            _contactRail = HudUi.Box(_runRail, "ContactsPage", HudAnchor.TopLeft, 0, 0, 250, 500);
            HudUi.Surface(_contactRail, theme.Surface, theme.CornerRadiusLarge, theme.Border, true, true);
            MapFrameInk.Attach(_contactRail, MapFrameInk.Finish.Rail);
            HudUi.Label(_contactRail, "KeyHeading", "MAP KEY", 13f, theme.Accent, TextAlignmentOptions.TopLeft, false, UiFontRole.Display).rectTransform.offsetMin = new Vector2(12f, -20f);
            ((RectTransform)_contactRail.Find("KeyHeading")).offsetMax = new Vector2(-12f, -10f);
            BuildKey(theme);
            _inViewHeading = HudUi.Label(_contactRail, "InViewHeading", "IN VIEW", 13f, theme.Accent, TextAlignmentOptions.TopLeft, false, UiFontRole.Display);
            _contactsText = MythicUi.ScrollText(_contactRail, "DeliveredContacts", "", Vector2.zero, Vector2.one, 7.7f);
            _contactScroll = (RectTransform)_contactsText.transform.parent.parent;
            _counterRail = HudUi.Box(_runRail, "WeaponsPage", HudAnchor.TopLeft, 0, 0, 250, 500);
            HudUi.Surface(_counterRail, theme.Surface, theme.CornerRadiusLarge, theme.Border, true, true);
            MapFrameInk.Attach(_counterRail, MapFrameInk.Finish.Rail);
            HudUi.Label(_counterRail, "WeaponHeading", "WEAPON COUNTERS", 13f, theme.Accent, TextAlignmentOptions.TopLeft, false, UiFontRole.Display).rectTransform.offsetMin = new Vector2(12f, -20f);
            ((RectTransform)_counterRail.Find("WeaponHeading")).offsetMax = new Vector2(-12f, -10f);
            var wheelFrame = HudUi.At(_counterRail, "Diagram", 10, 34, 230, 230);
            _counterGuide = new WeaponCounterGuide(wheelFrame, "fists", compactInk: true);
            _counterGuide.SetLayout(Vector2.zero, Vector2.one, Vector2.zero, Vector2.one);
            _counterGuide.LegendRoot.SetParent(_counterRail, false);
            foreach (var node in _counterGuide.WheelRoot.GetComponentsInChildren<UnityEngine.UI.Button>(true))
            {
                ((RectTransform)node.transform).sizeDelta = new Vector2(68f, 26f);
                foreach (var t in node.GetComponentsInChildren<TMP_Text>(true)) FixSize(t, 11f);
                MapFrameInkType.Weapon(node);
            }
            var legendText = _counterGuide.LegendRoot.GetComponentInChildren<TMP_Text>();
            legendText.text = "Arrows point to the weapon each one counters. + advantage, ! threat."; FixSize(legendText, 10f);
            _questHeading = HudUi.Label(_counterRail, "QuestHeading", "QUESTS & TRADERS", 13f, theme.Accent, TextAlignmentOptions.TopLeft, false, UiFontRole.Display);
            _questsText = MythicUi.ScrollText(_counterRail, "QuestList", "", Vector2.zero, Vector2.one, 11.5f);
            _questScroll = (RectTransform)_questsText.transform.parent.parent;

            // Legacy minimap: a square 12/12 from the bottom-right corner, no button strip, frame ring is the border (drawn rect = hit rect).
            _miniRoot = HudUi.Box(hudStage ?? root, "Minimap", HudAnchor.BottomRight, 12f, 12f, 270f, 270f);
            HudUi.Surface(_miniRoot, theme.SurfaceSunken, theme.CornerRadius, theme.Border, false, true);
            if (Bootstrap.UseSculpture) _miniMargin = MapMarginInk.Attach(_miniRoot);
            var miniFrame = MythicUi.Rect(_miniRoot, "TerrainFrame", Vector2.zero, Vector2.one);
            _mini = miniFrame.gameObject.AddComponent<TacticalMapSurface>(); _mini.Initialize();
            _miniMarks = _mini.GetComponentInChildren<TacticalMapMarks>();
            _mini.Pressed = MinimapPress; _mini.Dragged = MinimapDrag; _mini.PointerReleased = MinimapRelease; _mini.Aborted = EndMinimapGesture;
            _miniChrome = MapFrameInk.Attach(_miniRoot, MapFrameInk.Finish.Mini);
            BuildQuestStep();
            MapFrameInk.Attach((RectTransform)_undo.transform, MapFrameInk.Finish.Chip);
            MapFrameInk.Attach((RectTransform)_clear.transform, MapFrameInk.Finish.Chip);
            // Route controls draw over both the planning card and the Tab columns.
            _routeText.transform.SetAsLastSibling(); _undo.transform.SetAsLastSibling(); _clear.transform.SetAsLastSibling(); _status.transform.SetAsLastSibling();
            _layoutScale = -1f; _layoutPx = -1f;
            SyncStage(); ApplyLayout(true);
            _panel.gameObject.SetActive(false); _miniRoot.gameObject.SetActive(false);
        }
        Image _scrim;

        void BuildKey(UiTheme theme)
        {
            _keyRoot = HudUi.At(_contactRail, "Key", 0, CampKeyLayout.KeyTop, 250, CampKeyLayout.KeyH);
            float y = 0f;
            float textX = 34f;
            Func<string, RectTransform> row = text =>
            {
                var r = HudUi.At(_keyRoot, "KeyRow", 0, y, 250, 19);
                var l = HudUi.Label(r, "Text", text, 11f, theme.TextPrimary, TextAlignmentOptions.MidlineLeft);
                // Fit within the row spacing so large text cannot reach the adjacent key rows.
                l.rectTransform.offsetMin = new Vector2(textX, 1f);
                l.rectTransform.offsetMax = new Vector2(0f, -1f);
                l.GetComponent<MythicTextScale>().Refit();
                y += 19f; return r;
            };
            var r0 = row("You"); GlyphImage(r0, "Icon", MapGlyph.Disc, theme.Info, 12f, 14f, 3f);
            var r1 = row("Players");
            for (int f = 0; f < 5; f++)
            {
                MapGlyph g = f == 0 ? MapGlyph.Triangle : f == 1 ? MapGlyph.Diamond : f == 2 ? MapGlyph.Trefoil : f == 3 ? MapGlyph.Asterisk : MapGlyph.Ring;
                GlyphImage(r1, "Faction" + f, g, theme.Faction[f], 12f, 14f + f * 15f, 3f);
            }
            ((RectTransform)r1.Find("Text")).offsetMin = new Vector2(34f + 4f * 15f + 4f, ((RectTransform)r1.Find("Text")).offsetMin.y);
            var r2 = row("Creatures"); GlyphImage(r2, "Icon", MapGlyph.Disc, theme.TextSecondary, 8f, 16f, 5f);
            textX = 8f; row("Camp buff, each kill"); textX = 34f;   // the heading of the kind cells, which carry their own glyphs
            BuildCampCells(theme); y += 5f * CampKeyLayout.RowH;   // the grid's five rows are reserved whatever the kinds seen
            var re = row("Elite camp: augment chest"); GlyphImage(re, "Icon", MapGlyph.Diamond, theme.Accent, 12f, 14f, 3f);   // the gold of the map's elite diamond
            var r3 = row("Quest giver"); GlyphImage(r3, "Icon", MapGlyph.Diamond, theme.TextPrimary, 12f, 14f, 3f);
            var r4 = row("Trader"); GlyphImage(r4, "Icon", MapGlyph.Ring, theme.TextPrimary, 12f, 14f, 3f);
            var r5 = row("Next step");
            QuestInk.Compass(r5, 12, 1.5f);
            ((RectTransform)r5.Find("Text")).offsetMax = new Vector2(-144f, -1f);
            GlyphImage(r5, "Icon", MapGlyph.Cross, theme.TextPrimary, 12f, 113f, 3f);
            HudUi.Label(HudUi.At(r5, "Other", 132f, 1f, 110f, 17f),
                "Caption", "Other objective", 11f, theme.TextPrimary, TextAlignmentOptions.MidlineLeft);
            var rq = row("Public quest mark"); GlyphImage(rq, "Icon", MapGlyph.Ring, theme.Accent, 12f, 14f, 3f);
            var r6 = row("Reward chest"); GlyphImage(r6, "Icon", MapGlyph.Plus, theme.Accent, 12f, 14f, 3f);
            var r7 = row("Route stop"); GlyphImage(r7, "Icon", MapGlyph.Disc, theme.Accent, 8f, 16f, 5f);
            var r8 = row("Walk target (right-click)"); GlyphImage(r8, "Icon", MapGlyph.Ring, theme.Success, 12f, 14f, 3f);
        }

        /// <summary>Pins a Mythic text to an exact HUD size (its MythicTextScale would otherwise re-apply a larger base).</summary>
        static void FixSize(TMP_Text t, float size)
        {
            t.enableAutoSizing = false; t.fontSize = size;
            var scale = t.GetComponent<MythicTextScale>();
            if (scale != null) { scale.BaseSize = size; scale.Apply(1f); }
        }

        float TextScale() { var s = ShowcaseSettings.Current; return s != null ? Mathf.Clamp(s.TextScale, 1f, 1.5f) : 1f; }

        /// <summary>Gives the panel the stage's size and scale, so its children use legacy HUD units.</summary>
        void SyncStage()
        {
            if (_panel == null || _stage == null) return;
            _panel.anchorMin = _panel.anchorMax = _panel.pivot = new Vector2(.5f, .5f);
            _panel.anchoredPosition = Vector2.zero; _panel.sizeDelta = _stage.sizeDelta; _panel.localScale = _stage.localScale;
        }

        string _laidLegend;
        float _counterPixels;
        void ApplyLayout(bool force = false)
        {
            if (_panel == null) return;
            SyncStage();
            var size = _stage != null ? _stage.sizeDelta : _panel.rect.size;
            if (size.x < 2f || size.y < 2f) size = new Vector2(1280f, 800f);
            var plan = IsPlanning ? _bound.Collections.Plan : null;
            var mode = plan != null ? MapScreenMode.Planning : MapScreenMode.Tab;
            int choices = PlanningChoices(plan);
            float ts = TextScale();
            float px = _panel.lossyScale.x;
            // A camera canvas has a world transform. At high pixel ratios that
            // transform also differs from the CSS scale used for reading text.
            float hudPixels = _counterStage != null && _counterStage.Viewport.Scale > 0
                ? _counterStage.Viewport.Scale : Mathf.Abs(px);
            if (!force && Mathf.Approximately(hudPixels, _counterPixels) && size == _layoutSize && mode == _layoutMode && choices == _layoutChoices && Mathf.Approximately(ts, _layoutScale) && Mathf.Approximately(px, _layoutPx)) return;
            _counterPixels = hudPixels;
            _layoutSize = size; _layoutMode = mode; _layoutChoices = choices; _layoutScale = ts; _layoutPx = px;
            MarkNews();
            var L = _layout = MapScreenLayout.Compute(size.x, size.y, mode, ts);
            bool tab = mode == MapScreenMode.Tab;
            var theme = UiTheme.Current;
            _scrim.color = UiTheme.With(theme.OutlineDark, tab ? .86f : .84f);
            Put(_titleRect, L.Header); Put(_frameRect, L.Frame);
            PlaceRails(L, size, out var leftRail, out var rightRail);
            ApplySheet(L, tab && !L.Stacked);
            bool inKey = CampKeyLayout.InKey(tab, leftRail.W, leftRail.H) && (!Bootstrap.UseSculpture || hudPixels >= 1f);
            bool compactKey = Bootstrap.UseSculpture && tab && !inKey && leftRail.W >= 166f && leftRail.H >= 260f;
            SetCompactKeyMode(compactKey);
            PlaceRewardStrip(leftRail, tab, inKey);
            _large.SetMarkScale(MapMarkScale.Layer(L.Map.W, px));
            if (!tab) _close.gameObject.SetActive(false);
            _timer.gameObject.SetActive(!tab); _planBar.gameObject.SetActive(!tab);
            _planBar.sizeDelta = new Vector2(L.Title.W, 3f);
            if (!tab) { _hint.gameObject.SetActive(false); _phaseLabel.gameObject.SetActive(false); }
            PlaceZoneKey(tab, L, size.y, leftRail, rightRail); _planningRail.gameObject.SetActive(!tab); _planningQuestBox.gameObject.SetActive(!tab); _runRail.gameObject.SetActive(tab);
            var routeScale = _routeText.GetComponent<MythicTextScale>();
            routeScale.BaseSize = tab ? 11f : Bootstrap.UseSculpture ? 12f : 15f;
            routeScale.Apply(ts);
            if (tab)
            {
                PlaceZoneLegend(L.Legend, size.y);
                Put((RectTransform)_contactRail, leftRail); Put((RectTransform)_counterRail, rightRail);
                float lw = leftRail.W, lh = leftRail.H;
                var keyHeading = (RectTransform)_contactRail.Find("KeyHeading");
                _keyRoot.gameObject.SetActive(inKey);
                keyHeading.gameObject.SetActive(inKey);
                if (inKey)
                {
                    _keyRoot.sizeDelta = new Vector2(lw, CampKeyLayout.KeyH);
                    // The rail has room above the heading as text grows. Keep the key's rows in place.
                    float headingLift = Mathf.Lerp(0f, 4f, Mathf.InverseLerp(1f, 1.5f, ts));
                    keyHeading.offsetMin = new Vector2(keyHeading.offsetMin.x, -20f + headingLift);
                    keyHeading.offsetMax = new Vector2(keyHeading.offsetMax.x, -10f + headingLift);
                }
                float viewY = inKey ? CampKeyLayout.ViewY : 10f + _rewardHeight;
                var vh = (RectTransform)_inViewHeading.transform; vh.anchorMin = vh.anchorMax = vh.pivot = new Vector2(.5f, 1f); vh.sizeDelta = new Vector2(lw - 24f, 20f); vh.anchoredPosition = new Vector2(0f, -viewY);
                _contactScroll.anchorMin = Vector2.zero; _contactScroll.anchorMax = Vector2.one;
                _contactScroll.offsetMin = new Vector2(8f, 112f); _contactScroll.offsetMax = new Vector2(-8f, -(viewY + 22f));
                float rw = rightRail.W, rh = rightRail.H;
                float reserve = 74f + Mathf.Ceil(5f * 14f * ts);
                float sq = Mathf.Max(80f, Mathf.Min(rw - 20f, rh * .40f));
                // Screen-space label size, including the canvas scale, determines
                // when the circular guide becomes too small. Keep room for quests.
                bool rows = Bootstrap.UseSculpture && sq * hudPixels < 220f * ts
                    && rw >= 130f && rh >= 280f;
                // Hold back 40 units of quest scrolling and 54 for a two-line key.
                float rowHeight = Mathf.Min(34f * ts, (rh - 180f) / 5f);
                const float rowGap = 3f;
                if (!rows) sq = Mathf.Max(80f, Mathf.Min(sq, rh - reserve - 94f));
                float guideH = rows ? 5f * rowHeight + 4f * rowGap : sq;
                // Only a pentagonal diagram has spare corners above and below.
                bool tight = !rows && rh < 540f && ts > 1f;
                float diagramTop = 34f - (tight ? Mathf.Max(0f, .16f * sq - 17f) : 0);
                float footerTop = diagramTop + guideH + 2f - (tight ? Mathf.Max(0f, .22f * sq - 17f) : 0);
                // Allow room for the full label before the instruction scrolls.
                if (rows) reserve = Mathf.Clamp(rh - guideH - 94f, 114f, reserve);
                FixSize(_questsText, Bootstrap.UseSculpture && (hudPixels < 1f || rh < 610f) ? Mathf.Max(14f * ts, 10.5f / Mathf.Max(.5f, hudPixels)) : 11.5f * ts);
                var diagram = (RectTransform)_counterGuide.WheelRoot.parent;
                HudUi.Place(diagram, HudAnchor.TopLeft, rows ? 10f : (rw - sq) / 2f, diagramTop,
                    rows ? rw - 20f : sq, guideH);
                _counterGuide.SetMapRows(rows, rowHeight, rowGap, ts);
                // The legend takes the height its text needs (two to four lines once a weapon is highlighted); the quests heading follows it.
                var legendLabel = _counterGuide.LegendRoot.GetComponentInChildren<TMP_Text>();
                float legendH = 30f;
                if (legendLabel != null)
                {
                    legendH = Bootstrap.UseSculpture ? MapFrameInkType.Legend(legendLabel, rw - 20f, rh - guideH - reserve, ts, hudPixels) :
                        Mathf.Max(30f, Mathf.Ceil(legendLabel.GetPreferredValues(legendLabel.text, rw - 20f, 0f).y) + 4f);
                    _laidLegend = legendLabel.text;
                }
                HudUi.Place(_counterGuide.LegendRoot, HudAnchor.TopLeft, 10f, footerTop, rw - 20f, legendH);
                if (Bootstrap.UseSculpture && legendLabel != null) legendLabel.GetComponent<MythicTextScale>()?.Refit();
                float qy = footerTop + legendH + 6f;
                var qh = (RectTransform)_questHeading.transform; qh.anchorMin = qh.anchorMax = qh.pivot = new Vector2(.5f, 1f); qh.sizeDelta = new Vector2(rw - 24f, 20f); qh.anchoredPosition = new Vector2(0f, -qy);
                _questScroll.anchorMin = Vector2.zero; _questScroll.anchorMax = Vector2.one;
                _questScroll.offsetMin = new Vector2(8f, 10f); _questScroll.offsetMax = new Vector2(-8f, -(qy + 22f));
                // Route controls sit at the foot of the left column.
                Put((RectTransform)_routeText.transform, new MapRect(leftRail.X + 12f, leftRail.Bottom - 104f, lw - 24f, 44f));
                float bw = (lw - 30f) / 2f;
                HudUi.Place(_undo.GetComponent<RectTransform>(), HudAnchor.TopLeft, leftRail.X + 12f, leftRail.Bottom - 54f, bw, 28f);
                HudUi.Place(_clear.GetComponent<RectTransform>(), HudAnchor.TopLeft, leftRail.X + 18f + bw, leftRail.Bottom - 54f, bw, 28f);
                _status.gameObject.SetActive(false);
                if (compactKey) PlaceCompactKey(lw, lh, ts, hudPixels);
            }
            else
            {
                if (Bootstrap.UseSculpture)
                    FixSize(_planningQuestsText, size.y < 800f ? Mathf.Max(14f * ts, 10.5f / Mathf.Max(.5f, hudPixels)) : 18.75f * ts);
                ApplyPlanningLayout(L, rightRail, choices);
                PlaceKnownQuests(leftRail);
            }
        }

        public void Bind(Session session)
        {
            UnsubscribeMapFacts();
            ReleaseTransient(); _selections = new PlanningSelections(); _planTotalMs = 0d; _bound = session; _storageKey = null; _routeStorageDirty = false; _route.Clear(); _route.SetStart(null);
            MarkNews(); _lastContactsSnapshot = -1; _tacContactCount = -1; _contacts.Clear(); _contactsText.text = "";
            if (_bound != null)
            {
                _bound.SnapshotReceived += MapSnapshotChanged;
                _bound.CollectionsChanged += MapCollectionsChanged;
                _bound.StateChanged += MapStateChanged;
            }
            _large.SetMap(null); _mini.SetMap(null); _miniMargin?.SetMapSize(0, 0); _routePlan = null; _routePoints = Array.Empty<RoutePoint>();
            SetTrackedQuest(null);
            RefreshMinimapVisibility(); _nextPath = 0; MarkNews();
        }
        public void SetTrackedQuest(QuestHandle? handle)
        {
            if (Nullable.Equals(_trackedQuest, handle)) return;
            _trackedQuest = handle;
            _tacGuideCopy = null;
            // The newly tracked instruction is the first entry, even if the
            // player was previously reading the traders at the bottom.
            var list = _questScroll?.GetComponent<UnityEngine.UI.ScrollRect>();
            if (list != null) { list.StopMovement(); list.verticalNormalizedPosition = 1f; }
            _largeMarks.TrackedQuest = _miniMarks.TrackedQuest = handle;
            MarkNews(); RefreshDeliveredMarks();
        }
        void RefreshDeliveredMarks()
        {
            if (IsOpen) PresentLarge();
            if (_miniRoot != null && _miniRoot.gameObject.activeSelf) PresentMini();
        }
        public void SetToggleMode(bool value) { _prefs.SetMapToggle(value); ReleaseTransient(); }
        public void SetShowRoute(bool value) { _prefs.SetShowRoute(value); MarkNews(); }
        /// <summary>Sizes the minimap by the legacy formula for the laid-out HUD (units) and the user's minimap scale setting.</summary>
        public void ApplyViewport(HudViewport viewport, float userScale)
        {
            if (_miniRoot == null || viewport.UiWidth <= 0f) return;
            float size = HudLayout.MinimapSize(viewport.UiWidth, viewport.UiHeight, userScale);
            var newSize = new Vector2(size, size);
            if (_miniRoot.sizeDelta != newSize) { _miniRoot.sizeDelta = newSize; SizeQuestStep(); MarkNews(); }
            ApplyLayout();
        }
        public RectTransform MinimapRoot => _miniRoot;
        public void SetMinimapSuppressed(bool suppressed)
        {
            if (_minimapSuppressed == suppressed) return;
            _minimapSuppressed = suppressed; RefreshMinimapVisibility();
        }
        void RefreshMinimapVisibility()
        {
            if (_miniRoot == null) return;
            bool visible = !_minimapSuppressed && !IsOpen && _bound != null && _bound.LastResult == null &&
                (_bound.State == SessionState.InMatch || _bound.State == SessionState.Reconnecting);
            bool shown = _miniRoot.gameObject.activeSelf;
            if (!visible && shown) EndMinimapGesture();   // on the transition only; ends a peek's camera once
            if (visible != shown)
            {
                _miniRoot.gameObject.SetActive(visible);
                if (visible)
                {
                    MarkRepaint();
                    if (_bound != null && _bound.Map != null) { PresentMini(); FollowDrawn(); }   // current on the call that shows it
                }
            }
            bool open = IsOpen;
            if (open != _largeShown)
            {
                _largeShown = open;
                if (open) MarkRepaint(); else _largeGesture.Abort();
            }
        }
        /// <summary>A surface just became visible: the next Tick paints everything, so it is current on its first frame.</summary>
        void MarkRepaint() { MarkNews(); _lastContactsSnapshot = -1; }
        /// <summary>Something the map shows changed: the next Tick paints every visible surface.</summary>
        void MarkNews() { _factsDirty = true; _nextPaint = 0; _largeFresh = _miniFresh = false; }
        bool _largeShown;
        /// <summary>The visible surface's own marker follows the drawn character every frame (the other marks keep the paint interval).</summary>
        void FollowDrawn()
        {
            var motion = _bound?.Motion;
            if (motion == null || !motion.Initialized) return;
            if (IsOpen) _largeMarks.FollowSelf(motion.DrawnX, motion.DrawnY);
            else if (_miniRoot.gameObject.activeSelf) _miniMarks.FollowSelf(motion.DrawnX, motion.DrawnY);
        }
        public void SetOpen(bool open)
        {
            if (open) _mapKeys.OpenMap(MapContext(false, false)); else _mapKeys.CloseMap();
            _mapOpen = _mapKeys.MapHeld;
            ShowPanel(IsPlanning || _mapOpen);
            ApplyLayout();
            RefreshMinimapVisibility();
        }
        bool MapAllowed => _bound != null && _bound.State == SessionState.InMatch && _bound.Phase == MatchPhase.Active && !_bound.Training && _bound.LastResult == null;
        UiInputContext MapContext(bool typing, bool dialog) => new UiInputContext(MapAllowed, _bound != null && _bound.Training,
            _bound != null && _bound.LastResult != null, false, typing, dialog);
        public void ReadUiInput(bool typing, bool dialogOwnsKeys)
        {
            UpdateSelections();
            if (dialogOwnsKeys || typing) ReleaseMinimap();
            else ReconcileMinimapButtons();
            var context = MapContext(typing, dialogOwnsKeys);
            _mapKeys.MapToggle = ToggleMode; _mapKeys.Reconcile(context);
            UiBrowserStorage.CaptureTab(MapAllowed && !typing && !dialogOwnsKeys);
            var kb = Keyboard.current;
            if (kb != null)
            {
                var modifiers = new UiKeyModifiers(kb.ctrlKey.isPressed, kb.leftMetaKey.isPressed || kb.rightMetaKey.isPressed, kb.altKey.isPressed, kb.shiftKey.isPressed);
                if (kb.tabKey.wasPressedThisFrame) _mapKeys.KeyDown(UiKey.Tab, modifiers, context);
                if (kb.tabKey.wasReleasedThisFrame) _mapKeys.KeyUp(UiKey.Tab);
                if (kb.escapeKey.wasPressedThisFrame && !(_client != null && _client.EscapeConsumedByAim)) { ReleaseMinimap(); if (IsOpen && !IsPlanning) _mapKeys.CloseMap(); }
                if (IsPlanning && !typing && !dialogOwnsKeys && !modifiers.Any)
                {
                    if (kb.digit1Key.wasPressedThisFrame) PickSpawn(0);
                    if (kb.digit2Key.wasPressedThisFrame) PickSpawn(1);
                }
            }
            _mapOpen = _mapKeys.MapHeld;
            ShowPanel(IsPlanning || _mapOpen);
            if (_panel.gameObject.activeSelf) ApplyLayout();
            RefreshMinimapVisibility();
        }
        public void Tick()
        {
            if (_bound == null || _bound.Map == null) return;
            if (!ReferenceEquals(_large.Map, _bound.TerrainMap) || !ReferenceEquals(_mini.Map, _bound.TerrainMap)) MarkNews();
            _large.SetMap(_bound.TerrainMap); _mini.SetMap(_bound.TerrainMap);
            var publicMap = _mini.Map;
            _miniMargin?.SetMapSize(publicMap != null ? publicMap.W : 0, publicMap != null ? publicMap.H : 0);
            if ((_storageKey == null || _timelineEpoch != _bound.TimelineEpoch) && _bound.Welcome != null)
            {
                _timelineEpoch = _bound.TimelineEpoch;
                string key = new Uri(_client.Url).GetLeftPart(UriPartial.Authority) + "/" + BitConverter.ToString(_bound.Welcome.MatchId) + "/" + Uri.EscapeDataString(_client.Profile);
                if (_storageKey != key) { _storageKey = key; _route.Clear(); _route.SetStart(null); LoadRoute(); }
            }
            if (_bound.State != SessionState.InMatch || _bound.LastResult != null) ReleaseTransient();
            ShowPanel(_bound.LastResult == null && (IsPlanning || _mapOpen));
            if (_panel.gameObject.activeSelf) ApplyLayout();
            if (Bootstrap.UseSculpture && IsOpen) _largeMarks.SizeMapNames(_layout.Map.W);
            UpdateMinimapRing();
            RefreshMinimapVisibility();
            if (_factsDirty) _nextPaint = 0;
            FollowDrawn();
            TickGesture(_miniGesture);
            TickGesture(_largeGesture);
            if (Now < _nextPaint) { FitCompactNames(); return; }
            bool news = _factsDirty, replanned = false;
            _factsDirty = false;
            _nextPaint = Now + HeartbeatSeconds;
            var plan = _bound.Collections.Plan;
            if (plan != null) PresentPlan(plan); else if (IsOpen) PresentTactics();
            if (plan == null) foreach (var marker in _spawnMarks) marker.gameObject.SetActive(false);
            var me = _bound.Me;
            if (plan == null && me != null)
            {
                _route.Advance(new RoutePoint(me.X, me.Y), Tile);
                if (Now >= _nextPath) _route.SetStart(new RoutePoint(me.X, me.Y));
            }
            if (Now >= _nextPath)
            {
                _nextPath = Now + .25;
                replanned = true;
                _routePlan = _route.PlanAhead(_bound.TerrainMap, new RouteGeometry(Tile, _bound.OwnFoot, PreviewSpeed), plan == null && me != null ? new RoutePoint(me.X, me.Y) : _route.Start);
                _routePoints = _routePlan.Points;
                _routeText.text = (_route.Waypoints.Count - _route.NextIndex) + "/12 stops · " + (_routePlan.Start.HasValue ? _routePlan.EtaSeconds.ToString("0") + "s base-speed walk" : plan != null ? "ETA after spawn assignment" : "choose a spawn for ETA") +
                    (_routePlan.Unreachable.Count > 0 ? " · " + _routePlan.Unreachable.Count + " unreachable" : "") + (plan != null ? "\nClick the map to add a private route stop." : "\nClick the map to add a stop.");
            }
            SaveRoute();
            if (IsOpen && !(news && _largeFresh && !replanned)) PresentLarge();
            if (_miniRoot.gameObject.activeSelf && !(news && _miniFresh && !replanned)) PresentMini();
            FollowDrawn();
            FitCompactNames();
        }
        void TickGesture(MinimapGesture gesture)
        {
            var point = gesture.Tick(Now * 1000);
            if (point.HasValue && !SubmitMapMove(point, true)) gesture.Unsend();
        }
        internal static string PlanningQuestCopy(Roguehalla.Net.QuestView quests, MapBlob map)
        {
            if (quests == null || !quests.Available) return "Waiting for the public quest list…";
            var copy = new StringBuilder();
            foreach (var row in quests.Rows)
            {
                string name = string.IsNullOrWhiteSpace(row.Name) ? "Unnamed quest" : row.Name.Trim();
                string zone = "";
                int tx = map != null && map.W > 0 ? Mathf.FloorToInt((float)(row.GiverX / Tile)) : -1;
                int ty = map != null && map.H > 0 ? Mathf.FloorToInt((float)(row.GiverY / Tile)) : -1;
                if (map != null && map.Regions != null && map.Regions.Length == map.W * map.H && (uint)tx < (uint)map.W && (uint)ty < (uint)map.H)
                    zone = MapZones.Name(map.Regions[ty * map.W + tx]);
                copy.Append("• ").Append(name);
                if (!string.IsNullOrEmpty(zone)) copy.Append("  ·  ").Append(zone);
                copy.AppendLine();
            }
            if (quests.Rows.Count == 0) copy.AppendLine("No quests are public yet.");
            if (quests.UnknownCount > 0) copy.Append(quests.UnknownCount).Append(" more revealed at raid start");
            else if (quests.Rows.Count == 0) copy.Append("The public list will appear when received.");
            return copy.ToString().TrimEnd();
        }
        /// <summary>The zone chip of the region under the player gets the gold frame.</summary>
        void RefreshOwnZone()
        {
            int zone = 0;
            var map = _bound.Map; var me = _bound.Me;
            if (map != null && map.Regions != null && map.Regions.Length == map.W * map.H && me != null)
            {
                int tx = Mathf.FloorToInt(me.X / Tile), ty = Mathf.FloorToInt(me.Y / Tile);
                if ((uint)tx < (uint)map.W && (uint)ty < (uint)map.H) zone = map.Regions[ty * map.W + tx];
            }
            if (zone == _ownZone) return;
            _ownZone = zone;
            var theme = UiTheme.Current;
            for (int r = 1; r <= MapZones.Count; r++) HudUi.SetFrame(_chips[r], r == zone ? theme.BorderStrong : theme.Border);
        }
        void ShowRail(bool weapons) { }
        void OnDestroy() { UnsubscribeMapFacts(); _counterGuide?.Destroy(); }
        void UnsubscribeMapFacts()
        {
            if (_bound == null) return;
            _bound.SnapshotReceived -= MapSnapshotChanged;
            _bound.CollectionsChanged -= MapCollectionsChanged;
            _bound.StateChanged -= MapStateChanged;
        }
        void MapSnapshotChanged(ServerMsg.Snapshot _) { MarkNews(); }
        void MapCollectionsChanged(CollectionsView _) { MarkNews(); _lastContactsSnapshot = -1; RefreshDeliveredMarks(); }
        void MapStateChanged(SessionState _)
        {
            MarkNews();
            RefreshDeliveredMarks();
            if (_bound?.State != SessionState.InMatch) { _contactsText.text = "No current contacts."; RefreshCompactContacts(); _lastContactsSnapshot = -1; _tacContactCount = -1; }
        }
        void UpdateSelections() => _selections.Update(_bound?.Collections.Plan, _bound != null && _bound.State == SessionState.InMatch, Now * 1000);
        void PickSpawn(byte pick) { UpdateSelections(); if (_bound != null) { _selections.TryPickSpawn(pick, _bound.Input, Now * 1000); MarkNews(); } }
        void PickBoon(byte pick) { UpdateSelections(); if (_bound != null) { _selections.TryPickBoon(pick, _bound.Input, Now * 1000); MarkNews(); } }
        void Ready() { UpdateSelections(); if (_bound != null) { _selections.TryReady(_bound.Input, Now * 1000); MarkNews(); } }
        void AddRoutePoint(Vector2 point) { if (_bound?.Map == null) return; _route.ToggleUpcoming(new RoutePoint(point.x, point.y), _bound.TerrainMap, Tile); _routeStorageDirty = true; _nextPath = 0; MarkNews(); }
        void ReconcileMinimapButtons()
        {
            Reconcile(_miniGesture, _mini);
            Reconcile(_largeGesture, _large);
        }
        void Reconcile(MinimapGesture gesture, TacticalMapSurface surface)
        {
            if (!gesture.IsPeeking && !gesture.IsSteering) return;
            var mouse = Mouse.current;
            if (mouse == null) { ReleaseMinimap(); return; }
            if (gesture.IsPeeking && !mouse.leftButton.isPressed)
            {
                gesture.Cancel(MinimapButton.Left); RestoreCamera();
            }
            if (gesture.IsSteering && !mouse.rightButton.isPressed)
            {
                if (mouse.rightButton.wasReleasedThisFrame)
                {
                    // Reconcile a missing UI pointer-up using this overlay canvas's current release position.
                    if (surface.ScreenWorld(mouse.position.ReadValue(), null, out var point))
                        gesture.Drag(MinimapButton.Right, new RoutePoint(point.x, point.y));
                    SubmitMapMove(gesture.Release(MinimapButton.Right, Now * 1000), false);
                }
                else gesture.Cancel(MinimapButton.Right);
            }
        }
        static MinimapButton MiniButton(PointerEventData.InputButton button) => button == PointerEventData.InputButton.Left ? MinimapButton.Left : MinimapButton.Right;
        bool CanWalkFromMap => _bound != null && _bound.State == SessionState.InMatch && !IsPlanning && _bound.LastResult == null;
        void MinimapPress(Vector2 point, PointerEventData.InputButton button)
        {
            if (!CanWalkFromMap || button == PointerEventData.InputButton.Middle) return;
            SubmitMapMove(_miniGesture.Press(MiniButton(button), new RoutePoint(point.x, point.y), Now * 1000), false);
        }
        void MinimapDrag(Vector2 point, PointerEventData.InputButton button)
        {
            if (button != PointerEventData.InputButton.Middle) _miniGesture.Drag(MiniButton(button), new RoutePoint(point.x, point.y));
        }
        void MinimapRelease(Vector2 point, PointerEventData.InputButton button)
        {
            if (button == PointerEventData.InputButton.Middle) return;
            bool wasPeeking = _miniGesture.IsPeeking;
            _miniGesture.Drag(MiniButton(button), new RoutePoint(point.x, point.y));
            SubmitMapMove(_miniGesture.Release(MiniButton(button), Now * 1000), false);
            if (wasPeeking && !IsPeeking) RestoreCamera();
        }
        // The Tab map: left click plans a route stop (as before); right click or right drag walks there like a minimap right-click.
        void LargePress(Vector2 point, PointerEventData.InputButton button)
        {
            if (button == PointerEventData.InputButton.Left) { AddRoutePoint(point); return; }
            if (button != PointerEventData.InputButton.Right || !CanWalkFromMap) return;
            SubmitMapMove(_largeGesture.Press(MinimapButton.Right, new RoutePoint(point.x, point.y), Now * 1000), false);
        }
        void LargeDrag(Vector2 point, PointerEventData.InputButton button)
        {
            if (button == PointerEventData.InputButton.Right) _largeGesture.Drag(MinimapButton.Right, new RoutePoint(point.x, point.y));
        }
        void LargeRelease(Vector2 point, PointerEventData.InputButton button)
        {
            if (button != PointerEventData.InputButton.Right) return;
            _largeGesture.Drag(MinimapButton.Right, new RoutePoint(point.x, point.y));
            SubmitMapMove(_largeGesture.Release(MinimapButton.Right, Now * 1000), false);
        }
        /// <summary>
        /// Sends a map destination as an ordinary move order through the match client: the world right-click's path (it spends the order
        /// budget and cancels a pending Stop retry; a held repeat is dropped when over budget). The server resolves walkability and pathing.
        /// </summary>
        bool SubmitMapMove(RoutePoint? point, bool repeat)
        {
            if (!point.HasValue || _bound?.State != SessionState.InMatch) return false;
            float x = (float)point.Value.X, y = (float)point.Value.Y;
            bool sent = _client != null && ReferenceEquals(_client.Session, _bound) ? _client.OrderMapMove(x, y, repeat) : _bound.OrderMove(x, y) != 0;
            if (sent && !repeat) { var at = new Vector2(x, y); _miniMarks.Ping(at); _largeMarks.Ping(at); }
            return sent;
        }
        void UpdateMinimapRing()
        {
            if (_miniRoot == null) return;
            var theme = UiTheme.Current;
            HudUi.SetFrame(_miniRoot, _miniGesture.IsSteering ? theme.Success : _miniGesture.IsPeeking ? theme.OutlineLight : theme.Border);
            if (_miniChrome != null)
                _miniChrome.SetTone(_miniGesture.IsSteering ? (Color)theme.Success :
                    _miniGesture.IsPeeking ? (Color)theme.OutlineLight : new Color(.85f, .71f, .46f));
        }
        void ReleaseLarge() { _largeGesture.Abort(); }
        public void ReleaseMinimap() { EndMinimapGesture(); _largeGesture.Abort(); }
        /// <summary>Ends the minimap's gesture; the camera goes back to the player only when a peek was in progress.</summary>
        void EndMinimapGesture()
        {
            bool wasPeeking = _miniGesture.IsPeeking;
            _miniGesture.Abort();
            if (wasPeeking) RestoreCamera();
        }
        void RestoreCamera()
        {
            var motion = _client != null ? _client.Session?.Motion : null;
            if (motion != null && motion.Initialized && _client.Cam != null && _client.Arena != null)
                _client.Arena.Follow(_client.Cam, motion.DrawnX, motion.DrawnY);
        }
        public void ReleaseTransient() { _mapOpen = false; _largeShown = false; _mapKeys.WindowBlur(); ReleaseMinimap(); ShowPanel(false); UiBrowserStorage.CaptureTab(false); }
        void OnApplicationFocus(bool focused) { if (!focused) ReleaseTransient(); }
        void OnDisable() => ReleaseTransient();
        [Serializable] sealed class SavedRoute { public int version = 1; public double[] x, y; }
        void SaveRoute()
        {
            if (_storageKey == null || _bound.Training || !_routeStorageDirty) return;
            var points = _route.Export(); var saved = new SavedRoute { x = new double[points.Length], y = new double[points.Length] };
            for (int i = 0; i < points.Length; i++) { saved.x[i] = points[i].X; saved.y[i] = points[i].Y; }
            UiBrowserStorage.Set(_storageKey, JsonUtility.ToJson(saved)); _routeStorageDirty = false;
        }
        void LoadRoute()
        {
            if (_bound.Training) return;
            try
            {
                string text = UiBrowserStorage.Get(_storageKey); if (string.IsNullOrEmpty(text) || text.Length > 8192) return;
                var saved = JsonUtility.FromJson<SavedRoute>(text);
                if (saved == null || saved.version != 1 || saved.x == null || saved.y == null || saved.x.Length != saved.y.Length) return;
                var points = new List<RouteWaypoint>();
                for (int i = 0; i < Math.Min(saved.x.Length, RouteState.MaxWaypoints); i++) points.Add(new RouteWaypoint(saved.x[i], saved.y[i]));
                _route.Load(points, _bound.Map, Tile);
            } catch { /* Corrupt/blocked session storage starts with an empty private route. */ }
        }
    }
}
