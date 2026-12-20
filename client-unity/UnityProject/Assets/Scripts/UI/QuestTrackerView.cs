using System.Collections.Generic;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using Roguehalla.Net.Ui;
using TMPro;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>The quest tracker: the accepted quests that are still running, docked under the plate chain. It draws
    /// delivered facts (name, objective, the clock from the delivered deadline and server time, progress) and takes no input.</summary>
    public sealed class QuestTrackerView
    {
        sealed class RowUi
        {
            public RectTransform Box, Pin;
            public TMP_Text Name, Clock, Objective, Progress;
        }

        readonly RectTransform _root;
        readonly HudFade _fade;
        readonly TMP_Text _more;
        readonly RowUi[] _rowUi = new RowUi[HudRegions.TrackerMaxRows];
        readonly QuestTrackerRow[] _drawn = new QuestTrackerRow[HudRegions.TrackerMaxRows];
        readonly List<QuestTrackerRow> _rows = new List<QuestTrackerRow>(HudRegions.TrackerMaxRows + 1);
        Session _session;
        int _count;                 // rows wanted and showing
        int _drawnCount;            // rows the card last drew
        int _running = -1, _shownHeader = -1;
        float _placedTop = float.NaN;
        int _placedRows = -1;

        public QuestTrackerView(Transform parent)
        {
            var theme = UiTheme.Current;
            _root = HudUi.Box(parent, "QuestTracker", HudAnchor.TopLeft, HudRegions.Margin, 0f, HudRegions.TrackerWidth, 0f);
            HudUi.Surface(_root, UiTheme.With(theme.Surface, HudUi.PlateAlpha), theme.CornerRadius, UiTheme.With(theme.Border, .6f), false);
            QuestInk.Frame(_root, .85f);
            var header = HudUi.At(_root, "Header", 0f, 0f, HudRegions.TrackerWidth, HudRegions.TrackerHeader);
            HudUi.Label(HudUi.At(header, "Title", 8f, 2f, 120f, 15f), "Label", "QUESTS", 12f, QuestInk.Enabled ? QuestInk.Reward : (Color)theme.Accent, TextAlignmentOptions.MidlineLeft, true);
            _more = HudUi.Label(HudUi.At(header, "More", 158f, 2f, 138f, 15f), "Label", "", 12f, theme.TextSecondary, TextAlignmentOptions.MidlineRight);
            for (int i = 0; i < _rowUi.Length; i++)
            {
                var row = new RowUi { Box = HudUi.At(_root, "Row" + i, 0f, HudRegions.TrackerHeader + i * HudRegions.TrackerRow, HudRegions.TrackerWidth, HudRegions.TrackerRow) };
                row.Pin = QuestInk.Compass(row.Box, 7f, 4f);
                row.Name = HudUi.Label(HudUi.At(row.Box, "Name", 26f, 3f, 204f, 17f), "Label", "", 15f, theme.TextPrimary, TextAlignmentOptions.MidlineLeft, true);
                row.Clock = HudUi.Label(HudUi.At(row.Box, "Clock", 234f, 3f, 62f, 17f), "Label", "", 14f, theme.TextSecondary, TextAlignmentOptions.MidlineRight);
                row.Objective = HudUi.Label(HudUi.At(row.Box, "Objective", 8f, 20f, 215f, 15f), "Label", "", 13f, QuestInk.Enabled ? QuestInk.Objective : (Color)theme.TextSecondary, TextAlignmentOptions.MidlineLeft);
                row.Progress = HudUi.Label(HudUi.At(row.Box, "Progress", 226f, 20f, 70f, 15f), "Label", "", 12f, theme.TextSecondary, TextAlignmentOptions.MidlineRight);
                row.Name.GetComponent<MythicTextScale>().MinSize = 11f;
                row.Objective.GetComponent<MythicTextScale>().MinSize = 11f;
                row.Box.gameObject.SetActive(false);
                _rowUi[i] = row;
            }
            _root.gameObject.SetActive(false);
            _fade = new HudFade(_root, false);
            _fade.Snap(false);
        }

        public RectTransform Root { get { return _root; } }
        public QuestHandle? TrackedQuest { get; set; }
        /// <summary>Rows wanted and showing; 0 while hidden or leaving.</summary>
        public int Rows { get { return _count; } }

        public void Refresh(Session session, bool hudVisible, float dockTop, float dockFloor, float dt)
        {
            if (!ReferenceEquals(session, _session))
            {
                _session = session;
                Forget();
            }
            bool gate = session != null && hudVisible && session.Phase == MatchPhase.Active;
            if (!gate)
            {
                _count = 0;
                _fade.Snap(false);
                return;
            }
            var view = session.Collections.Quests;
            int running = QuestTracker.Build(view, session.ServerTimeMs, _rows, TrackedQuest);
            var focus = QuestDirection.Focus(view, TrackedQuest);
            int shown = System.Math.Min(_rows.Count, QuestTracker.RowsThatFit(dockTop, dockFloor));
            _count = shown;
            if (shown > 0)
            {
                if (running != _running || shown != _shownHeader)
                {
                    _running = running; _shownHeader = shown;
                    SetText(_more, QuestTracker.Header(running, shown));
                }
                for (int i = 0; i < _rowUi.Length; i++)
                {
                    bool on = i < shown;
                    if (_rowUi[i].Box.gameObject.activeSelf != on) _rowUi[i].Box.gameObject.SetActive(on);
                    if (!on) continue;
                    bool focused = _rows[i].Quest == focus;
                    if (_rowUi[i].Pin.gameObject.activeSelf != focused) _rowUi[i].Pin.gameObject.SetActive(focused);
                    if (i >= _drawnCount || !_drawn[i].SameFace(_rows[i])) Draw(_rowUi[i], _rows[i], view);
                    _drawn[i] = _rows[i];
                }
                _drawnCount = shown;
                if (shown != _placedRows || !Mathf.Approximately(dockTop, _placedTop))
                {
                    _placedRows = shown; _placedTop = dockTop;
                    HudUi.Place(_root, HudAnchor.TopLeft, HudRegions.Margin, dockTop, HudRegions.TrackerWidth, HudRegions.TrackerHeader + shown * HudRegions.TrackerRow);
                }
                _fade.Set(true);
            }
            else _fade.Set(false);
            _fade.Tick(dt);
        }

        // A new session (or none): drop every drawn fact and the card with it.
        void Forget()
        {
            _count = 0; _drawnCount = 0; _running = -1; _shownHeader = -1; _placedRows = -1; _placedTop = float.NaN;
            for (int i = 0; i < _drawn.Length; i++) _drawn[i] = default(QuestTrackerRow);
            _rows.Clear();
            SetText(_more, "");
            foreach (var row in _rowUi)
            {
                SetText(row.Name, ""); SetText(row.Clock, ""); SetText(row.Objective, ""); SetText(row.Progress, "");
                row.Box.gameObject.SetActive(false);
            }
            _fade.Snap(false);
        }

        static void SetText(TMP_Text label, string text)
        {
            if (label.text == text) return;
            label.text = text;
            var fit = label.GetComponent<MythicTextScale>();
            if (fit != null) fit.Refit();
        }

        static void Draw(RowUi row, QuestTrackerRow r, QuestView view)
        {
            var theme = UiTheme.Current;
            var q = r.Quest;
            SetText(row.Name, QuestTracker.Short(q.Name, QuestTracker.NameChars));
            row.Name.color = q.OwnerReady ? theme.Success : theme.TextPrimary;
            SetText(row.Clock, QuestTracker.Clock(r.SecondsLeft));
            row.Clock.color = r.SecondsLeft < 0 ? theme.TextSecondary
                : r.SecondsLeft <= QuestTracker.CriticalSeconds ? theme.Danger
                : r.SecondsLeft <= QuestTracker.UrgentSeconds ? theme.Warning : theme.TextSecondary;
            var guide = QuestDirection.Read(view, q);
            SetText(row.Objective, QuestTracker.Short(guide.Step, QuestTracker.ObjectiveChars));
            SetText(row.Progress, guide.Choosing ? "Choose" : QuestDirection.Progress(q));
            row.Progress.color = q.OwnerReady ? (Color)theme.Success : QuestInk.Enabled ? QuestInk.Progress : (Color)theme.TextSecondary;
            row.Progress.fontStyle = q.OwnerReady ? FontStyles.Bold : FontStyles.Normal;
        }
    }
}
