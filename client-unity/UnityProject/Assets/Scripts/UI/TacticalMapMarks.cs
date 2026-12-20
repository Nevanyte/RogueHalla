using System.Collections.Generic;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using Roguehalla.Net.Ui;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Roguehalla.Client
{
    /// <summary>
    /// Draws copied, currently delivered contacts, the personal route, quest/trader/chest markers, the zone icons and the walk ping.
    /// Membership is replaced on every presentation. Every marker is a quad of the anti-aliased <see cref="MapGlyphs"/> atlas, drawn
    /// over a dark outline in the faction/accent colour from the theme, so shapes stay legible on any zone tint.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed partial class TacticalMapMarks : MaskableGraphic
    {
        readonly List<InterpActor> _actors = new List<InterpActor>();
        readonly List<Vector2> _route = new List<Vector2>();
        readonly List<Vector2> _chests = new List<Vector2>();
        readonly List<DeliveredPoint> _delivered = new List<DeliveredPoint>();
        enum PointKind { Merchant, Giver, Objective, TrackedObjective, PublicObjective, QuestReward, RebirthEgg, HatchingEgg, Crown, Smuggler, Fort, Meditation, Bounty }
        struct DeliveredPoint { public Vector2 At; public PointKind Kind; }
        readonly List<Vector2> _questCarriers = new List<Vector2>();
        public QuestHandle? TrackedQuest { get; set; }
        internal QuestDirection Direction { get; private set; }
        /// <summary>True on the Tab map: bigger markers and a name beside each zone icon. The minimap draws small icons only.</summary>
        public bool Large { get; set; }
        public int MerchantCount { get; private set; }
        public int RebirthEggCount { get; private set; }
        public int QuestGiverCount { get; private set; }
        public int QuestObjectiveCount { get; private set; }
        public int PublicQuestMarkCount { get; private set; }
        readonly List<CampGlyphRow> _camps = new List<CampGlyphRow>();
        int _realIcons;
        readonly List<TMP_Text> _campClocks = new List<TMP_Text>();
        readonly List<CampWardRow> _wards = new List<CampWardRow>();
        readonly List<ChestBadgeRow> _chestRows = new List<ChestBadgeRow>();
        readonly List<TMP_Text> _chestTexts = new List<TMP_Text>();
        /// <summary>Chest seconds badges the model produced for the last presentation (the minimap has no sight test here, so all delivered chests).</summary>
        public int ChestBadgeCount => _chestRows.Count;
        /// <summary>Respawn clock labels shown after the one-badge rule dropped those of camps whose chest is drawn.</summary>
        public int CampClocksShown { get; private set; }
        /// <summary>The chest seconds text of the badge at <paramref name="i"/> in the last presentation.</summary>
        public string ChestBadgeText(int i) => _chestRows[i].Text;
        readonly List<ContactMark> _contactMarks = new List<ContactMark>();
        readonly List<Roguehalla.Net.Ui.MarkedMark> _marked = new List<Roguehalla.Net.Ui.MarkedMark>();
        readonly List<RectTransform> _contactChips = new List<RectTransform>();
        readonly List<TMP_Text> _contactTexts = new List<TMP_Text>();
        // planning.css:175-183 .pl-actor-label on an enemy: near-black box, 1px border, text #ffc3c7, border #ff5360 (HUNT and ENEMY alike).
        static readonly Color32 ChipFill = new Color32(5, 14, 22, 245), ChipBorder = new Color32(0xff, 0x53, 0x60, 255), ChipText = new Color32(0xff, 0xc3, 0xc7, 255);
        /// <summary>Rival words ("HUNT" / "ENEMY") the model produced for the last Tab-map presentation (none on the minimap).</summary>
        public int ContactLabelCount => _contactMarks.Count;
        public string ContactLabelText(int i) => _contactMarks[i].Text;
        readonly List<TMP_Text> _badgeTexts = new List<TMP_Text>();
        readonly List<Image> _badgeIcons = new List<Image>();
        /// <summary>Reward badges (stat badge and elite chest) and ward marks the model produced for the last presentation.</summary>
        public int RewardBadgeCount => _realIcons;
        public int WardMarkCount => _wards.Count;
        /// <summary>Badges, chests and ward marks actually drawn in the last mesh pass (not covered by a contact).</summary>
        public int BadgesDrawn { get; private set; }
        public int WardsDrawn { get; private set; }
        MapBlob _map;
        Vector2? _self;
        uint _selfId;
        MapPing _ping;
        bool[] _zoneFound = new bool[MapZones.Count + 1];
        double[] _zoneX = new double[MapZones.Count + 1], _zoneY = new double[MapZones.Count + 1];
        public int ContactCount => _actors.Count;
        /// <summary>The own-position ring as drawn, in this graphic's local space (what a label must stay clear of); null without a position.
        /// STUB (P-UNITY-HUD-VISUAL-FIX-3): same geometry as the mesh pass (26 x scale across).</summary>
        public Rect? SelfMarkerRect
        {
            get
            {
                if (!_self.HasValue || _map == null) return null;
                float size = 26f * (Large ? 1.2f : 1f); var p = At(_self.Value);
                return new Rect(p.x - size * .5f, p.y - size * .5f, size, size);
            }
        }
        /// <summary>Camp markers the model produced for the last presentation (map knowledge, drawn regardless of sight).</summary>
        public int CampMarkerCount => _camps.Count;
        /// <summary>Camp markers actually drawn: those not covered by a contact within <see cref="CampDropPx"/>.</summary>
        public int CampMarkersDrawn { get; private set; }
        // Test-visible counts for P-UNITY-DECLUTTER-1 (reset on each pass that sets them). Mesh pass: CampShapesDrawn, EngagedRingsDrawn,
        // EliteMarkersDrawn. Presentation pass (Present): CampBuffGlyphsDrawn, CampDimGlyphsDrawn.
        /// <summary>Zone-shape glyphs drawn for camps in the last mesh pass. Owner rule: always 0.</summary>
        public int CampShapesDrawn { get; private set; }
        /// <summary>"Someone has fought here" rings drawn in the last mesh pass. Owner rule: Tab map only.</summary>
        public int EngagedRingsDrawn { get; private set; }
        /// <summary>Elite camp markers drawn in the last mesh pass: exactly one per drawn elite camp.</summary>
        public int EliteMarkersDrawn { get; private set; }
        /// <summary>Buff glyphs (stat icon, or the neutral dot of a row with no reward) shown for camps after the last Present, none under a contact.</summary>
        public int CampBuffGlyphsDrawn { get; private set; }
        /// <summary>Of <see cref="CampBuffGlyphsDrawn"/>, those dimmed because the camp is cleared.</summary>
        public int CampDimGlyphsDrawn { get; private set; }
        /// <summary>Legacy minimapMarkers.ts:87-88: a camp mark is dropped where a contact sits this close.</summary>
        public const float CampDropPx = 8f;
        /// <summary>The zones that have an icon (0 when the map has no region plane).</summary>
        public int ZoneIconCount { get { int n = 0; for (int r = 1; r <= MapZones.Count; r++) if (_zoneFound[r]) n++; return n; } }
        public bool PingActive => _ping.Active && _ping.Progress(NowMs) >= 0d;
        public Vector2 PingAt => new Vector2((float)_ping.WorldX, (float)_ping.WorldY);
        static double NowMs => Time.realtimeSinceStartupAsDouble * 1000d;
        public override Texture mainTexture => MapGlyphs.Texture;

        public void SetMap(MapBlob map)
        {
            _map = map;
            _brushAreas = null;
            _stampFrame = default;
            _ping.Active = false;
            if (map == null) { _actors.Clear(); _contactMarks.Clear(); _marked.Clear(); RefreshContactLabels(); _route.Clear(); _chests.Clear(); _self = null; ClearDelivered(); _camps.Clear(); _wards.Clear(); _chestRows.Clear(); _realIcons = 0; for (int r = 0; r <= MapZones.Count; r++) _zoneFound[r] = false; ClearCampTexts(); ClearCover(); CampKey.Forget(); }
            else if (map.Regions != null) MapZones.LabelTiles(map.Regions, map.W, map.H, out _zoneFound, out _zoneX, out _zoneY);
            else for (int r = 0; r <= MapZones.Count; r++) _zoneFound[r] = false;
            ResetZoneSpots();
            RefreshZoneLabels(ZonePass.Forced);
            SetVerticesDirty();
        }

        /// <summary>Shows the walk-here ping marker at a world point for <see cref="MapPing.LifetimeMs"/>.</summary>
        public void Ping(Vector2 world)
        {
            _ping.Start(world.x, world.y, NowMs);
            SetVerticesDirty();
        }

        /// <summary>How many times the layer's scale changed (P-UI-TABMAP-MARKS-1).</summary>
        public int LayerChanges { get; private set; }
        /// <summary>The layer's scale changed: the zone labels follow it and the mesh redraws.</summary>
        public void LayerChanged()
        {
            EnsureCover();
            LayerChanges++;
            FitStamps();
            PlaceCampTexts(true);
            if (Large && Bootstrap.UseSculpture)
            {
                RefreshCampClocks();
                RefreshBadgeIcons();
            }
            RefreshBadgeTexts();
            RefreshZoneLabels(ZonePass.Forced);
            SetVerticesDirty();
        }

        void Update()
        {
            if (_ping.Active)
            {
                if (_ping.Progress(NowMs) < 0d) _ping.Active = false;
                SetVerticesDirty();
            }
        }

        protected override void OnRectTransformDimensionsChange() { base.OnRectTransformDimensionsChange(); RefreshZoneLabels(ZonePass.Rect); }

        /// <summary>Moves the own marker to the drawn character (no repaint of the other marks); a no-op without a delivered position.</summary>
        public void FollowSelf(float x, float y)
        {
            if (!_self.HasValue) return;
            var p = new Vector2(x, y);
            if (_self.Value == p) return;
            _self = p; SetVerticesDirty();
        }

        public void Present(Session session, IReadOnlyList<RoutePoint> route)
        {
            _actors.Clear(); _route.Clear(); _chests.Clear(); _chestRows.Clear(); _camps.Clear(); _realIcons = 0; _wards.Clear(); _contactMarks.Clear(); _marked.Clear(); _self = null; ClearDelivered();
            if (session != null && session.State == SessionState.InMatch)
            {
                if (_map != null)
                {
                    bool active = !session.Training;
                    CampMarks.Glyphs(_map.Camps, session.Collections.Camps, session.ServerTimeMs, active, Large ? CampSurface.TabMap : CampSurface.Minimap, _camps);
                    if (Large) CampKey.Apply(_camps, CampFactsInKey);
                    for (int i = 0; i < _camps.Count; i++) if (_camps[i].IconKey != null) _realIcons++;
                    CampBadges.Wards(_map.Camps, session.Collections.Camps, session.ServerTimeMs, active, _wards);
                }
                session.Snapshots.Sample(session.Snapshots.NewestMs, _actors);
                _selfId = session.PlayerId;
                if (session.Me != null) _self = new Vector2(session.Me.X, session.Me.Y);
                if (Large && session.Me != null)
                    Roguehalla.Net.Ui.WorldMarks.TabMapContacts(_actors, _selfId, session.Me.Faction, session.Me.Status, session.Me.HuntTarget, true, _contactMarks);
                Roguehalla.Net.Ui.WorldMarks.MarkedHolders(session.Collections.Marked, _selfId, _marked);
                foreach (var chest in session.Collections.RewardChests) _chests.Add(new Vector2(chest.X, chest.Y));
                ChestBadges.Rows(_map?.Camps, session.Collections.RewardChests, session.ServerTimeMs, Large ? CampSurface.TabMap : CampSurface.Minimap, null, _chestRows);
                if (route != null) foreach (var point in route) _route.Add(new Vector2((float)point.X, (float)point.Y));
                foreach (var prop in session.Collections.Props)
                {
                    if (prop.Kind != PropAppearance.RebirthEgg) continue;
                    _delivered.Add(new DeliveredPoint
                    {
                        At = new Vector2(prop.X, prop.Y),
                        Kind = prop.Hatching ? PointKind.HatchingEgg : PointKind.RebirthEgg,
                    });
                    RebirthEggCount++;
                }
                foreach (var field in session.Collections.Fields)
                {
                    PointKind kind;
                    switch (field.Kind)
                    {
                        case AreaKind.QuestCrown: kind = PointKind.Crown; break;
                        case AreaKind.QuestSmuggler: kind = PointKind.Smuggler; break;
                        case AreaKind.QuestFort: kind = PointKind.Fort; break;
                        case AreaKind.QuestMeditation: kind = PointKind.Meditation; break;
                        case AreaKind.QuestBounty: kind = PointKind.Bounty; break;
                        default: continue;
                    }
                    _delivered.Add(new DeliveredPoint { At = new Vector2(field.X, field.Y), Kind = kind });
                    PublicQuestMarkCount++;
                }
                var trade = session.Collections.Trade;
                if (trade != null && trade.Available) foreach (var row in trade.Merchants)
                {
                    _delivered.Add(new DeliveredPoint { At = new Vector2((float)row.X, (float)row.Y), Kind = PointKind.Merchant });
                    MerchantCount++;
                }
                var quests = session.Collections.Quests;
                if (quests != null && quests.Available)
                {
                    if (session.Phase == MatchPhase.Active)
                        Direction = QuestDirection.Read(quests, QuestDirection.Focus(quests, TrackedQuest));
                    foreach (var row in quests.Rows)
                    {
                        if (QuestPresentation.ShowsOffer(row))
                        {
                            _delivered.Add(new DeliveredPoint { At = new Vector2((float)row.GiverX, (float)row.GiverY), Kind = PointKind.Giver });
                            QuestGiverCount++;
                        }
                        if (QuestPresentation.IsBoardRow(row) && row.CarrierActor.HasValue &&
                            TryQuestActorPoint(row.CarrierActor.Value, out Vector2 at) && !_questCarriers.Contains(at))
                        {
                            _questCarriers.Add(at);
                            PublicQuestMarkCount++;
                        }
                    }
                    foreach (var objective in quests.Objectives)
                    {
                        var row = QuestPresentation.FindRow(quests, objective.Quest);
                        if (row == null) continue;
                        bool tracked = TrackedQuest.HasValue && row.Handle.Equals(TrackedQuest.Value);
                        bool board = QuestPresentation.IsBoardRow(row);
                        bool publicMark = board && row.Carrier.HasValue && (!row.OwnerAccepted || row.OwnerCompleted);
                        // Every accepted quest's delivered objective is navigable; the tracked one is emphasized, but the others remain visible.
                        if (!publicMark && (!QuestPresentation.ShowsOffer(row) || !tracked && !row.OwnerAccepted)) continue;
                        _delivered.Add(new DeliveredPoint
                        {
                            At = new Vector2((float)objective.X, (float)objective.Y),
                            Kind = publicMark ? PointKind.PublicObjective : board && tracked ? PointKind.TrackedObjective : PointKind.Objective,
                        });
                        if (publicMark) PublicQuestMarkCount++;
                        else QuestObjectiveCount++;
                    }
                    foreach (var drop in quests.Drops)
                        _delivered.Add(new DeliveredPoint { At = new Vector2((float)drop.X, (float)drop.Y), Kind = PointKind.QuestReward });
                }
            }
            ComputeCover();
            FitStamps();
            PlaceCampTexts(false);
            RefreshCampClocks();
            RefreshBadgeTexts();
            RefreshContactLabels();
            RefreshChestTexts();
            RefreshBadgeIcons();
            PlaceZoneNamesIfMarksChanged();
            SetVerticesDirty();
        }

        bool TryQuestActorPoint(uint id, out Vector2 at)
        {
            if (id == _selfId && _self.HasValue) { at = _self.Value; return true; }
            foreach (var actor in _actors)
                if (actor.Id == id && actor.Kind == ActorKind.Player)
                { at = new Vector2(actor.X, actor.Y); return true; }
            at = default;
            return false;
        }

        void ClearDelivered()
        {
            Direction = default;
            _delivered.Clear(); _questCarriers.Clear(); RebirthEggCount = 0;
            MerchantCount = QuestGiverCount = QuestObjectiveCount = PublicQuestMarkCount = 0;
        }

        Vector2 At(Vector2 world)
        {
            return AtIn(rectTransform.rect, _map.W, _map.H, world);
        }

        protected override void OnDestroy()
        {
            // The host may live under the marks' parent: it goes with the marks.
            if (_zoneLabelHost != null)
            {
                if (Application.isPlaying) Destroy(_zoneLabelHost.gameObject); else DestroyImmediate(_zoneLabelHost.gameObject);
            }
            _zoneLabelHost = null; _zoneLabels.Clear();
            base.OnDestroy();
        }

        /// <summary>Respawn countdowns of cleared camps: pooled labels, reused across presentations.</summary>
        void RefreshCampClocks()
        {
            _placedClocks.Clear();
            int used = 0;
            if (_map != null)
                for (int i = 0; i < _camps.Count; i++)
                {
                    var camp = _camps[i];
                    if (camp.Clock == null) continue;
                    if (ChestBadges.Replaces(_chestRows, camp.Index)) continue; // one badge per camp: the chest's seconds win while it stands
                    if (CampCovered(i)) continue;
                    var p = At(new Vector2((float)camp.WorldX, (float)camp.WorldY));
                    if (used >= _campClocks.Count)
                    {
                        var label = HudUi.Label(transform, "CampClock" + used, "", 9f, new Color32(0xb4, 0xc9, 0xdc, 255), TextAlignmentOptions.Center, false, Bootstrap.UseSculpture ? UiFontRole.Body : UiFontRole.Display);
                        var rect = label.rectTransform; rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f); rect.pivot = new Vector2(.5f, .5f); rect.sizeDelta = new Vector2(48f, 14f);
                        if (Bootstrap.UseSculpture) label.fontSharedMaterial = OverheadIndicators.OutlinedMaterial(label.font);
                        label.raycastTarget = false;
                        _campClocks.Add(label);
                    }
                    var text = _campClocks[used++];
                    if (!text.gameObject.activeSelf) text.gameObject.SetActive(true);
                    if (text.text != camp.Clock) text.text = camp.Clock;
                    text.rectTransform.anchoredPosition = p + new Vector2(0f, Large ? -16f : -12f);
                    // Standing on the camp puts the own ring over the clock: move the clock under the ring instead.
                    var ring = SelfMarkerRect;
                    if (ring.HasValue)
                    {
                        var size = text.rectTransform.sizeDelta; var at = text.rectTransform.anchoredPosition;
                        var box = new Rect(at - size * .5f, size);
                        if (box.Overlaps(ring.Value)) text.rectTransform.anchoredPosition = new Vector2(at.x, ring.Value.yMin - 2f - size.y * .5f);
                    }
                    if (CloseKey) FitClock(text, p, i);
                }
            for (int i = used; i < _campClocks.Count; i++) if (_campClocks[i].gameObject.activeSelf) _campClocks[i].gameObject.SetActive(false);
            CampClocksShown = used;
        }

        /// <summary>The word above each rival dot on the Tab map (legacy planning.ts:1117, label at top:-5px): pooled, rewritten only on change.</summary>
        void RefreshContactLabels()
        {
            int used = 0;
            if (_map != null)
                for (int i = 0; i < _contactMarks.Count; i++)
                {
                    var mark = _contactMarks[i];
                    int at = -1;
                    for (int j = 0; j < _actors.Count; j++) if (_actors[j].Id == mark.Id) { at = j; break; }
                    if (at < 0) continue;
                    var actor = _actors[at];
                    if (used >= _contactTexts.Count)
                    {
                        var go = new GameObject("ContactLabel" + used, typeof(RectTransform), typeof(Image));
                        go.transform.SetParent(transform, false);
                        var chip = (RectTransform)go.transform; chip.anchorMin = chip.anchorMax = new Vector2(.5f, .5f); chip.pivot = new Vector2(.5f, .5f);
                        var border = go.GetComponent<Image>(); border.color = ChipBorder; border.raycastTarget = false;
                        var fill = new GameObject("Fill", typeof(RectTransform), typeof(Image)); fill.transform.SetParent(chip, false);
                        var fr = (RectTransform)fill.transform; fr.anchorMin = Vector2.zero; fr.anchorMax = Vector2.one; fr.offsetMin = new Vector2(1f, 1f); fr.offsetMax = new Vector2(-1f, -1f);
                        var fi = fill.GetComponent<Image>(); fi.color = ChipFill; fi.raycastTarget = false;
                        var label = HudUi.Label(chip, "Text", "", 9f, ChipText, TextAlignmentOptions.Center, false, UiFontRole.Display);
                        var rect = label.rectTransform; rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero;
                        label.fontStyle = FontStyles.Bold; label.characterSpacing = 6f; // weight 900, letter-spacing .06em
                        label.raycastTarget = false;
                        _contactChips.Add(chip); _contactTexts.Add(label);
                    }
                    var text = _contactTexts[used]; var box = _contactChips[used++];
                    if (!box.gameObject.activeSelf) box.gameObject.SetActive(true);
                    if (text.text != mark.Text) { text.text = mark.Text; box.sizeDelta = new Vector2(mark.Text.Length * 7f + 10f, 16f); }
                    // Bottom edge 5px above the dot's top: about 19px from the dot centre to the chip centre.
                    box.anchoredPosition = At(new Vector2(actor.X, actor.Y)) + new Vector2(0f, 19f);
                }
            for (int i = used; i < _contactChips.Count; i++) if (_contactChips[i].gameObject.activeSelf) _contactChips[i].gameObject.SetActive(false);
        }

        Vector2 ChestTextAt(Vector2 p) { return p + new Vector2(0f, Large ? -15f : -12f); }

        /// <summary>Remaining seconds under each chest blip: pooled labels, rewritten only when the (cached) string changes.</summary>
        void RefreshChestTexts()
        {
            int used = 0;
            if (_map != null)
                for (int i = 0; i < _chestRows.Count; i++)
                {
                    var row = _chestRows[i];
                    if (used >= _chestTexts.Count)
                    {
                        var label = HudUi.Label(transform, "ChestSeconds" + used, "", 9f, new Color32(0xff, 0xe0, 0x8a, 255), TextAlignmentOptions.Center, false, UiFontRole.Display);
                        var rect = label.rectTransform; rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f); rect.pivot = new Vector2(.5f, .5f); rect.sizeDelta = new Vector2(30f, 14f);
                        label.raycastTarget = false;
                        _chestTexts.Add(label);
                    }
                    var text = _chestTexts[used++];
                    if (!text.gameObject.activeSelf) text.gameObject.SetActive(true);
                    if (text.text != row.Text) text.text = row.Text;
                    text.rectTransform.anchoredPosition = ChestTextAt(At(new Vector2((float)row.WorldX, (float)row.WorldY)));
                }
            for (int i = used; i < _chestTexts.Count; i++) if (_chestTexts[i].gameObject.activeSelf) _chestTexts[i].gameObject.SetActive(false);
        }

        // Layout beside the camp marker: ward mark on the left, reward badge (and elite chest) on the right, the respawn clock below.
        Vector2 RewardSlot(Vector2 p, int row) { float s = Large ? 1.2f : 1f; return p + new Vector2(11f * s, 2f + row * 12f * s); }
        Vector2 WardSlot(Vector2 p) { float s = Large ? 1.2f : 1f; return p + new Vector2(-11f * s, 2f); }
        static readonly Color32 ChestTone = new Color32(0xe8, 0xd9, 0xa8, 255);

        TMP_Text BadgeText(int i)
        {
            while (_badgeTexts.Count <= i)
            {
                var label = HudUi.Label(transform, "CampBadgeText" + _badgeTexts.Count, "", 9f, new Color32(0xe5, 0xed, 0xf7, 255), TextAlignmentOptions.Left, false, Bootstrap.UseSculpture ? UiFontRole.Body : UiFontRole.Display);
                var rect = label.rectTransform; rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f); rect.sizeDelta = new Vector2(40f, 14f);
                if (Bootstrap.UseSculpture) label.fontSharedMaterial = OverheadIndicators.OutlinedMaterial(label.font);
                label.raycastTarget = false;
                _badgeTexts.Add(label);
            }
            return _badgeTexts[i];
        }

        void ShowBadgeText(ref int used, Vector2 at, string text, Color32 color, int align)
        {
            var t = BadgeText(used++);
            if (!t.gameObject.activeSelf) t.gameObject.SetActive(true);
            if (t.text != text) t.text = text;
            if (Bootstrap.UseSculpture)
            {
                float height = CloseKey ? 11f : 14f;
                if (t.rectTransform.sizeDelta.y != height)
                {
                    t.rectTransform.sizeDelta = new Vector2(40f, height);
                    t.GetComponent<MythicTextScale>().Refit();
                }
            }
            t.color = color;
            t.alignment = align < 0 ? TextAlignmentOptions.Left : align > 0 ? TextAlignmentOptions.Right : TextAlignmentOptions.Center;
            t.rectTransform.pivot = new Vector2(align < 0 ? 0f : align > 0 ? 1f : .5f, .5f);
            t.rectTransform.anchoredPosition = at;
        }

        /// <summary>Tab map amount / "Aug" texts and the ward countdowns: pooled, rewritten only when the model's (cached) string changes.</summary>
        void RefreshBadgeTexts()
        {
            int used = 0;
            if (_map != null && Large)   // the minimap draws no camp text and keeps the ward mark only, no number
            {
                for (int i = 0; i < _camps.Count; i++)
                {
                    if (CampCovered(i)) continue;
                    ShowCampTexts(ref used, i, _camps[i]);
                }
                for (int i = 0; i < _wards.Count; i++)
                {
                    if (WardCovered(i)) continue;
                    var w = _wards[i];
                    var p = At(new Vector2((float)w.WorldX, (float)w.WorldY));
                    ShowBadgeText(ref used, WardSlot(p) + new Vector2(-8f, 0f), w.Countdown, Rgb(w.TextRgb), 1);
                }
            }
            for (int i = used; i < _badgeTexts.Count; i++) if (_badgeTexts[i].gameObject.activeSelf) _badgeTexts[i].gameObject.SetActive(false);
        }

        /// <summary>The one buff glyph of each camp (the GAINED strip's art, tinted with the row's colour, dimmed when cleared): pooled Image children. A row without a reward is a neutral dot drawn in the mesh pass.</summary>
        void RefreshBadgeIcons()
        {
            int used = 0, glyphs = 0, dim = 0;
            if (_map != null)
                for (int i = 0; i < _camps.Count; i++)
                {
                    if (CampCovered(i)) continue;
                    var b = _camps[i];
                    var p = At(new Vector2((float)b.WorldX, (float)b.WorldY));
                    glyphs++; if (b.Dim) dim++;
                    if (b.IconKey == null) continue;
                    if (used >= _badgeIcons.Count)
                    {
                        var go = new GameObject("CampBadgeIcon" + used, typeof(RectTransform)); go.transform.SetParent(transform, false);
                        var image = go.AddComponent<Image>(); image.raycastTarget = false; image.preserveAspect = true;
                        image.rectTransform.anchorMin = image.rectTransform.anchorMax = new Vector2(.5f, .5f);
                        _badgeIcons.Add(image);
                    }
                    var icon = _badgeIcons[used++];
                    float size = StampWidth(i);
                    if (!icon.gameObject.activeSelf) icon.gameObject.SetActive(true);
                    var stamp = Bootstrap.UseSculpture ? InkHudArt.Stat(CampAmountKey.KindOf(b.IconKey)) : null;
                    icon.sprite = stamp != null ? stamp : CampRespawnLabels.Art(b.IconKey);
                    var c = stamp != null ? new Color32(255, 255, 255, 255) : Rgb(b.IconRgb);
                    if (b.Dim) c.a = 110;
                    // Camp images are children, drawn over this graphic. Keep
                    // the focus readable when the camp itself is the target.
                    if (UnderQuestPin(p, size)) c.a = 32;
                    icon.color = c;
                    icon.rectTransform.sizeDelta = new Vector2(size, size);
                    icon.rectTransform.anchoredPosition = p;
                }
            for (int i = used; i < _badgeIcons.Count; i++) if (_badgeIcons[i].gameObject.activeSelf) _badgeIcons[i].gameObject.SetActive(false);
            CampBuffGlyphsDrawn = glyphs; CampDimGlyphsDrawn = dim;
        }

        // Scale only painted marks, never their anchors, the owner's route, clocks or text layer.
        float FieldStampScale => Large && Bootstrap.UseSculpture ? Mathf.Clamp(rectTransform.rect.width / 385f, .52f, 1f) : 1f;
        bool InkMini => !Large && Bootstrap.UseSculpture;
        float MiniRoom => Mathf.InverseLerp(164f, 260f, rectTransform.rect.width);
        float IconSize => Large ? 15f * FieldStampScale : InkMini ? 12f + 1.5f * MiniRoom : 12f;

        static Color32 Rgb(uint rgb) { return new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255); }

        /// <summary>Ward marks as rings in the beacon colour.</summary>
        void DrawBadges(VertexHelper vh, Color32 ink, float s)
        {
            WardsDrawn = 0;
            for (int i = 0; i < _wards.Count; i++)
            {
                if (WardCovered(i)) continue;
                var w = _wards[i];
                var p = At(new Vector2((float)w.WorldX, (float)w.WorldY));
                WardsDrawn++;
                Marker(vh, WardSlot(p), 8f * s, MapGlyph.Ring, Rgb(w.BeaconRgb), ink);
            }
        }

        /// <summary>Per camp: a dark plate under the buff icon (or the neutral dot), the Tab-map fought-here ring, one gold elite diamond. No zone shape.</summary>
        void DrawCamps(VertexHelper vh, UiTheme theme, Color32 ink, float s)
        {
            CampMarkersDrawn = CampShapesDrawn = EngagedRingsDrawn = EliteMarkersDrawn = BadgesDrawn = 0;
            for (int i = 0; i < _camps.Count; i++)
            {
                if (CampCovered(i)) continue;
                var camp = _camps[i];
                var p = At(new Vector2((float)camp.WorldX, (float)camp.WorldY));
                CampMarkersDrawn++;
                float a = camp.Dim ? .45f : 1f;
                if (camp.IconKey != null) { BadgesDrawn++; Glyph(vh, p, (InkMini ? StampWidth(i) + 4f : 17f * s), MapGlyph.Disc, Alpha(ink, .9f * a)); }
                else Marker(vh, p, 6f * s, MapGlyph.Disc, Alpha(Rgb(camp.IconRgb), a), Alpha(ink, a));
                if (camp.Engaged) { EngagedRingsDrawn++; Glyph(vh, p, 22f * s, MapGlyph.Ring, Alpha(theme.TextSecondary, .55f)); }
                if (camp.Elite)
                {
                    EliteMarkersDrawn++;
                    Marker(vh, p + new Vector2(0f, IconSize * .5f + 5f * s), 6f * s, MapGlyph.Diamond, new Color32(0xff, 0xd5, 0x4f, 255), ink);
                }
            }
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); if (_map == null) return;
            EnsureCover();
            var theme = UiTheme.Current;
            float s = Large ? 1.2f : 1f;
            Color32 ink = theme.OutlineDark;
            // Zone icons first, so every other marker draws over them.
            for (int region = 1; region <= MapZones.Count; region++)
            {
                if (!_zoneFound[region]) continue;
                var p = ZoneAt(region);
                var glyph = MapGlyphs.ForShape(MapZones.Shape(region));
                Color zone = theme.ZoneColor(region);
                float size = Large ? 22f * Mathf.Lerp(.38f, 1f, FieldStampScale) : 11f;
                if (Large)
                {
                    // A soft dark plate behind icon and name keeps them readable on the zone tint.
                    Vector2 plateAt, plateSize; ZonePlate(region, out plateAt, out plateSize);
                    GlyphXY(vh, plateAt, plateSize.x, plateSize.y, MapGlyph.Disc, Alpha(ink, .6f));
                }
                Glyph(vh, p, size + 4f, glyph, Alpha(ink, Large ? 1f : .8f));
                Glyph(vh, p, size, glyph, Alpha(zone, Large ? 1f : .9f));
                if (region == MapZones.Holy) Glyph(vh, p, size * .28f, MapGlyph.Disc, Alpha(zone, 1f));
            }
            TraceAmounts(vh, ink);
            DrawCamps(vh, theme, ink, s * FieldStampScale);
            DrawBadges(vh, ink, s);
            if (Direction.SearchingBrush) DrawBrushAreas(vh, s, ink);
            // A quiet ink under-stroke keeps the personal route legible on pale terrain.
            if (HubMapInk.Texture != null)
                for (int i = 1; i < _route.Count; i++) LineAA(vh, At(_route[i - 1]), At(_route[i]), (InkMini ? 4.3f : 3.5f), Alpha(ink, .75f));
            for (int i = 1; i < _route.Count; i++) LineAA(vh, At(_route[i - 1]), At(_route[i]), (InkMini ? 2.4f : 2f), Alpha(theme.Accent, InkMini ? 1f : .8f));
            foreach (var point in _route) Marker(vh, At(point), 7f, MapGlyph.Disc, theme.Accent, ink);
            // The box is drawn only with a map, as its label is (RefreshChestTexts). Chest seconds are not dropped under a
            // contact dot, unlike camp clocks: legacy draws chest blips above the dots (minimapMarkers.ts:60-65).
            if (_map != null) foreach (var row in _chestRows)
                GlyphXY(vh, ChestTextAt(At(new Vector2((float)row.WorldX, (float)row.WorldY))), (row.Text.Length * 6f + 8f) * s, 12f * s, MapGlyph.Square, Alpha(ink, .85f)); // badge box
            foreach (var point in _chests) Marker(vh, At(point), 11f * s, MapGlyph.Plus, theme.Accent, ink);
            float pointSize = s * Mathf.Lerp(.24f, 1f, FieldStampScale);
            foreach (var point in _delivered)
            {
                var p = At(point.At);
                if (!rectTransform.rect.Contains(p)) continue;
                if (Direction.HasPoint && point.At.x == (float)Direction.X && point.At.y == (float)Direction.Y &&
                    point.Kind is PointKind.Objective or PointKind.TrackedObjective or PointKind.Giver) continue;
                switch (point.Kind)
                {
                    case PointKind.Objective: Marker(vh, p, 13f * pointSize, MapGlyph.Cross, theme.TextPrimary, ink); break;
                    case PointKind.TrackedObjective: Marker(vh, p, 16f * pointSize, MapGlyph.Cross, theme.Accent, ink); break;
                    case PointKind.PublicObjective: Marker(vh, p, 14f * pointSize, MapGlyph.Ring, theme.Accent, ink); break;
                    case PointKind.QuestReward: Marker(vh, p, 9f * pointSize, MapStamp.Parcel, theme.Accent, ink); break;
                    case PointKind.RebirthEgg: Marker(vh, p, 10f * pointSize, MapGlyph.DiamondRing, theme.TextPrimary, ink); break;
                    case PointKind.HatchingEgg: Marker(vh, p, 14f * pointSize, MapGlyph.DiamondRing, theme.Accent, ink); break;
                    case PointKind.Crown: Marker(vh, p, 16f * pointSize, MapGlyph.Diamond, theme.Accent, ink); break;
                    case PointKind.Smuggler: Marker(vh, p, 14f * pointSize, MapStamp.Smuggler, theme.Accent, ink); break;
                    case PointKind.Fort: Marker(vh, p, 16f * pointSize, MapStamp.Fort, theme.Info, ink); break;
                    case PointKind.Meditation: Marker(vh, p, 15f * pointSize, MapStamp.Shrine, theme.TextPrimary, ink); break;
                    case PointKind.Bounty: Marker(vh, p, 16f * pointSize, MapGlyph.Cross, theme.Accent, ink); break;
                    case PointKind.Giver:
                        Marker(vh, p, 13f * pointSize, MapGlyph.Diamond, theme.TextPrimary, ink);
                        Glyph(vh, p, 5f * pointSize, MapGlyph.Disc, ink);
                        break;
                    case PointKind.Merchant:
                        Marker(vh, p, 13f * pointSize, MapGlyph.Ring, theme.TextPrimary, ink);
                        Glyph(vh, p, 5f * pointSize, MapGlyph.Disc, theme.TextPrimary);
                        break;
                }
            }
            // Creatures under players, so a player marker is never hidden by a crowd of mobs.
            float contactWidth = InkMini ? 7f + MiniRoom : 6.5f;
            for (int pass = 0; pass < 2; pass++)
                foreach (var actor in _actors)
                {
                    if (actor.Id == _selfId) continue;
                    bool player = actor.Kind == ActorKind.Player;
                    if (player != (pass == 1)) continue;
                    FactionMark(vh, At(new Vector2(actor.X, actor.Y)), (player ? 12f : contactWidth) * s, actor.Faction, theme, ink);
                }
            // P-AUG-UI-3: every Marked Man holder is public (rows, not actors): a danger diamond ringed in warning, above the dots.
            foreach (var mark in _marked)
            {
                var p = At(new Vector2(mark.X, mark.Y));
                Glyph(vh, p, 24f * s, MapGlyph.Ring, Alpha(theme.Warning, .9f));
                Marker(vh, p, 15f * s, MapGlyph.Diamond, theme.Danger, ink);
            }
            if (_self.HasValue)
            {
                var p = At(_self.Value);
                Glyph(vh, p, 26f * s, MapGlyph.Ring, Alpha(theme.TextPrimary, InkMini ? 1f : .75f));
                Glyph(vh, p, 17f * s, MapGlyph.Disc, ink);
                Glyph(vh, p, 12f * s, MapGlyph.Disc, theme.Info);
                if (InkMini) Glyph(vh, p, 4f, MapGlyph.Disc, theme.TextPrimary);
            }
            foreach (var at in _questCarriers)
                Marker(vh, At(at), 21f * s, MapGlyph.Ring, theme.Accent, ink);
            DrawQuestPin(vh, s, ink);
            double progress = _ping.Active ? _ping.Progress(NowMs) : -1d;
            if (progress >= 0d)
            {
                var p = At(new Vector2((float)_ping.WorldX, (float)_ping.WorldY));
                float scale = (float)_ping.Scale(progress), alpha = (float)_ping.Alpha(progress);
                Glyph(vh, p, 38f * scale, MapGlyph.Ring, Alpha(ink, alpha * .8f));
                Glyph(vh, p, 34f * scale, MapGlyph.Ring, Alpha(theme.Success, alpha));
                Glyph(vh, p, 8f, MapGlyph.Disc, Alpha(ink, alpha));
                Glyph(vh, p, 5f, MapGlyph.Disc, Alpha(theme.Success, alpha));
            }
        }

        static Color32 Alpha(Color32 c, float a) { return new Color32(c.r, c.g, c.b, (byte)Mathf.RoundToInt(Mathf.Clamp01(a) * c.a)); }
        static Color32 Alpha(Color c, float a) { Color32 k = c; return Alpha(k, a); }

        void FactionMark(VertexHelper vh, Vector2 point, float size, FactionId? faction, UiTheme theme, Color32 ink)
        {
            if (!faction.HasValue) { Marker(vh, point, size * .8f, MapGlyph.Disc, theme.TextSecondary, ink); return; }
            Color32 color = theme.FactionColor((int)faction.Value);
            MapGlyph glyph = faction == FactionId.Fire ? MapGlyph.Triangle : faction == FactionId.Sentenced ? MapGlyph.Diamond :
                faction == FactionId.Plague ? MapGlyph.Trefoil : faction == FactionId.Frost ? MapGlyph.Asterisk : MapGlyph.Ring;
            if (InkMini)
            {
                Glyph(vh, point, size + 4f, glyph, ink);
                // Raise the value at the dry edge so the smaller silhouettes
                // remain distinct over both black basalt and pale sand.
                Color32 warm = new Color32(255, 242, 196, color.a);
                Color32 edge = Color32.Lerp(color, warm, .44f);
                Color32 mid = Color32.Lerp(color, warm, .13f);
                ContactQuad(vh, point, size, size, MapGlyphs.Uv(glyph), color, edge, mid);
            }
            else Marker(vh, point, size, glyph, color, ink);
            if (faction == FactionId.Holy) Glyph(vh, point, size * .3f, MapGlyph.Disc, color);
        }

        /// <summary>A glyph with a dark outline two units wide behind it.</summary>
        static void Marker(VertexHelper vh, Vector2 p, float size, MapGlyph glyph, Color32 color, Color32 ink)
        {
            Glyph(vh, p, size + 4f, glyph, ink);
            Glyph(vh, p, size, glyph, color);
        }

        static void Marker(VertexHelper vh, Vector2 p, float size, MapStamp stamp, Color32 color, Color32 ink)
        {
            var uv = HubMapInk.Uv(stamp);
            PaintQuad(vh, p, size + 4f, size + 4f, uv, ink);
            PaintQuad(vh, p, size, size, uv, color);
        }

        static void Glyph(VertexHelper vh, Vector2 p, float size, MapGlyph glyph, Color32 color) { GlyphXY(vh, p, size, size, glyph, color); }

        static void GlyphXY(VertexHelper vh, Vector2 p, float width, float height, MapGlyph glyph, Color32 color)
            => PaintQuad(vh, p, width, height, MapGlyphs.Uv(glyph), color);

        static void PaintQuad(VertexHelper vh, Vector2 p, float width, float height, Rect uv, Color32 color)
        {
            if (color.a == 0 || width <= 0f) return;
            ContactQuad(vh, p, width, height, uv, color, color, color);
        }

        static void ContactQuad(VertexHelper vh, Vector2 p, float width, float height, Rect uv, Color32 color, Color32 edge, Color32 mid)
        {
            // The atlas cell is 64 texels with a 26 texel glyph radius, so scale the quad to put the glyph at the asked size.
            float k = 64f / 52f; float hw = width * k * .5f, hh = height * k * .5f;
            int i = vh.currentVertCount;
            vh.AddVert(new Vector3(p.x - hw, p.y - hh), color, new Vector2(uv.xMin, uv.yMin));
            vh.AddVert(new Vector3(p.x - hw, p.y + hh), edge, new Vector2(uv.xMin, uv.yMax));
            vh.AddVert(new Vector3(p.x + hw, p.y + hh), mid, new Vector2(uv.xMax, uv.yMax));
            vh.AddVert(new Vector3(p.x + hw, p.y - hh), color, new Vector2(uv.xMax, uv.yMin));
            vh.AddTriangle(i, i + 1, i + 2); vh.AddTriangle(i + 2, i + 3, i);
        }

        /// <summary>An anti-aliased line: a quad twice the line width across, textured with the soft-edged line profile.</summary>
        static void LineAA(VertexHelper vh, Vector2 from, Vector2 to, float width, Color32 color)
        {
            var delta = to - from; if (delta.sqrMagnitude < .001f) return;
            var n = new Vector2(-delta.y, delta.x).normalized * width; int i = vh.currentVertCount;
            var uv = MapGlyphs.Uv(MapGlyph.Line); float u = (uv.xMin + uv.xMax) * .5f;
            vh.AddVert(from + n, color, new Vector2(u, uv.yMin)); vh.AddVert(to + n, color, new Vector2(u, uv.yMin));
            vh.AddVert(to - n, color, new Vector2(u, uv.yMax)); vh.AddVert(from - n, color, new Vector2(u, uv.yMax));
            vh.AddTriangle(i, i + 1, i + 2); vh.AddTriangle(i + 2, i + 3, i);
        }
    }
}
