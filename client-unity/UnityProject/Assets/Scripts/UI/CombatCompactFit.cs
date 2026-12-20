using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Reversible, presentation-only reflow for the narrow combat strip. The outer bar and all
    /// buttons remain the same objects. Capture only the rects we change, never live animation transforms.</summary>
    internal sealed class CombatCompactFit
    {
        struct RectState
        {
            public RectTransform Rect;
            public Vector2 Min, Max, Pivot, Size;
            public Vector3 Position;
            public void Restore()
            {
                if (Rect == null) return;
                Rect.anchorMin = Min; Rect.anchorMax = Max; Rect.pivot = Pivot;
                Rect.sizeDelta = Size; Rect.anchoredPosition3D = Position;
            }
        }
        struct TextState
        {
            public TMP_Text Text;
            public MythicTextScale Fit;
            public float Base, Floor, Size, Min, Max, Leading;
            public bool Box, Auto;
            public TextWrappingModes Wrap;
            public TextAlignmentOptions Alignment;
            public void Restore()
            {
                if (Text == null) return;
                Text.textWrappingMode = Wrap; Text.alignment = Alignment; Text.lineSpacing = Leading;
                if (Fit != null)
                {
                    Fit.BaseSize = Base; Fit.MinSize = Floor; Fit.FitBox = Box; Fit.Refit();
                }
                if (Fit == null || Auto)
                {
                    Text.enableAutoSizing = Auto;
                    Text.fontSize = Size; Text.fontSizeMin = Min; Text.fontSizeMax = Max;
                }
            }
        }

        readonly List<RectState> _rects = new List<RectState>();
        readonly List<TextState> _texts = new List<TextState>();

        void Remember(RectTransform r)
        {
            if (r == null) return;
            for (int i = 0; i < _rects.Count; i++) if (_rects[i].Rect == r) return;
            _rects.Add(new RectState { Rect = r, Min = r.anchorMin, Max = r.anchorMax, Pivot = r.pivot,
                Size = r.sizeDelta, Position = r.anchoredPosition3D });
        }

        void Remember(TMP_Text t)
        {
            if (t == null) return;
            for (int i = 0; i < _texts.Count; i++) if (_texts[i].Text == t) return;
            var fit = t.GetComponent<MythicTextScale>();
            _texts.Add(new TextState { Text = t, Fit = fit, Base = fit != null ? fit.BaseSize : 0,
                Floor = fit != null ? fit.MinSize : 0, Box = fit != null && fit.FitBox,
                Size = t.fontSize, Min = t.fontSizeMin, Max = t.fontSizeMax, Auto = t.enableAutoSizing, Wrap = t.textWrappingMode, Alignment = t.alignment, Leading = t.lineSpacing });
        }

        internal void Place(RectTransform r, HudAnchor anchor, float x, float y, float w, float h)
        {
            if (r == null) return;
            Remember(r); HudUi.Place(r, anchor, x, y, w, h);
        }

        internal void Style(TMP_Text t, float size, float floor, bool wrap)
        {
            if (t == null) return;
            Remember(t);
            t.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            var fit = t.GetComponent<MythicTextScale>();
            if (wrap) t.lineSpacing = -12f;
            if (fit != null) { fit.BaseSize = size; fit.MinSize = floor; fit.FitBox = true; fit.Refit(); }
        }

        /// <summary>Position a HudUi.Label in its existing box. Its text remains plain and unchanged.</summary>
        internal void Label(TMP_Text t, float x, float y, float w, float h, float size, float floor, bool wrap = false)
        {
            if (t == null || !(t.transform.parent is RectTransform box)) return;
            var r = t.rectTransform;
            Remember(r); Place(box, HudAnchor.TopLeft, x, y, w, h);
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.pivot = new Vector2(.5f, .5f);
            r.offsetMin = r.offsetMax = Vector2.zero;
            Style(t, size, floor, wrap);
            t.alignment = TextAlignmentOptions.Midline;
        }

        // Preserve controls which were already hidden. A narrow fit is entered
        // once per transition, so number changes never allocate or toggle these.
        readonly List<TMP_Text> _detailsInHint = new List<TMP_Text>(2);

        internal void DetailInHint(TMP_Text text)
        {
            if (text == null || !text.enabled) return;
            _detailsInHint.Add(text);
            text.enabled = false;
        }

        internal void Restore()
        {
            foreach (var text in _detailsInHint)
                if (text != null) text.enabled = true;
            _detailsInHint.Clear();
            for (int i = 0; i < _rects.Count; i++) _rects[i].Restore();
            for (int i = 0; i < _texts.Count; i++) _texts[i].Restore();
            _rects.Clear(); _texts.Clear();
        }
    }
}
