using Roguehalla.Net.Ui;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using MapRect = Roguehalla.Net.Ui.MapRect;

namespace Roguehalla.Client
{
    /// <summary>Pure top-left HUD-unit layout for the compact map legend.</summary>
    public static class CompactMapKeyLayout
    {
        public const int Count = 11;
        // Next step and Other objective are first, so the active guide is visible without scrolling.
        static readonly int[] Wide = { 0, 0, 1, 1, 2, 3, 3, 4, 4, 5, 6 };
        static readonly int[] Paired = { 0, 1, 2, 2, 3, 4, 4, 5, 5, 6, 7 };

        /// <summary>Returns a cell in the scrollable legend. Narrow or enlarged text uses one column.</summary>
        public static MapRect Cell(int index, float width, float scale)
        {
            if (index < 0 || index >= Count) return default;
            scale = Mathf.Clamp(scale, 1f, 1.5f);
            bool pairs = width >= 196f * scale;
            bool wide = width >= 245f * scale;
            int[] rows = wide ? Wide : Paired;
            int row = pairs ? rows[index] : index;
            float y = 0f;
            for (int r = 0; r < row; r++) y += RowHeight(r, width, scale, pairs, wide);
            float h = RowHeight(row, width, scale, pairs, wide);
            if (pairs)
            {
                bool second = index > 0 && rows[index - 1] == row;
                bool first = index + 1 < Count && rows[index + 1] == row;
                if (first || second)
                {
                    float split = width * (wide && row == 0 ? .42f : .5f);
                    return new MapRect(second ? split + 2f : 0f, y, second ? width - split - 2f : split - 2f, h);
                }
            }
            return new MapRect(0f, y, width, h);
        }

        static float RowHeight(int row, float width, float scale, bool pairs, bool wide)
        {
            // Full-width longer labels can wrap at large text settings.
            int walkRow = pairs ? (wide ? 6 : 7) : 10;
            int playerRow = pairs ? (wide ? 2 : 3) : 4;
            if (width < 170f * scale && row == playerRow) return 48f * scale;
            return (width < 210f * scale && row == walkRow ? 43f : 26f) * scale;
        }

        /// <summary>Height of the entire legend, including the final row.</summary>
        public static float Height(float width, float scale)
        {
            var last = Cell(Count - 1, width, scale);
            return last.Bottom;
        }
    }

    public sealed partial class TacticalMapController
    {
        bool _compactKeyOn;
        ScrollRect _compactKeyScroll;
        RectTransform _compactBody;
        RectMask2D _rewardClip;
        Transform _clipSpace;
        float _rewardTop;
        Transform _contactTextParent;
        readonly RectTransform[] _compactRows = new RectTransform[CompactMapKeyLayout.Count];
        readonly TMP_Text[] _compactLabels = new TMP_Text[CompactMapKeyLayout.Count];
        float _compactContactTop, _compactWidth, _compactScale;

        void BuildCompactKey()
        {
            if (_compactKeyScroll != null) return;
            var frame = HudUi.At(_contactRail, "CompactMapKeyScroll", 8f, 30f, 200f, 300f);
            _compactKeyScroll = frame.gameObject.AddComponent<ScrollRect>();
            _compactKeyScroll.horizontal = false;
            _compactKeyScroll.movementType = ScrollRect.MovementType.Clamped;
            _compactKeyScroll.scrollSensitivity = 36f;
            var viewport = HudUi.Inset(frame, "Viewport", 0f, 0f, 0f, 0f);
            var image = viewport.gameObject.AddComponent<Image>();
            image.color = Color.clear; image.raycastTarget = true;
            viewport.gameObject.AddComponent<RectMask2D>();
            _compactBody = HudUi.At(viewport, "Content", 0f, 0f, 200f, 300f);
            _compactBody.anchorMin = new Vector2(0f, 1f);
            _compactBody.anchorMax = Vector2.one;
            _compactBody.pivot = new Vector2(.5f, 1f);
            _compactBody.anchoredPosition = Vector2.zero;
            _compactKeyScroll.viewport = viewport;
            _compactKeyScroll.content = _compactBody;
            var canvas = _panel.GetComponentInParent<Canvas>(true);
            _clipSpace = canvas != null ? canvas.rootCanvas.transform : _panel;
            _compactKeyScroll.onValueChanged.AddListener(FollowCompactKey);
            _contactTextParent = _contactsText.transform.parent;
            var theme = UiTheme.Current;
            string[] words = { "Next step", "Other objective", "You", "Creatures", "Players",
                "Quest giver", "Trader", "Reward chest", "Route stop", "Public quest mark",
                "Walk target (right-click)" };
            for (int i = 0; i < words.Length; i++)
            {
                var row = _compactRows[i] = HudUi.At(_compactBody, "Legend" + i, 0f, 0f, 100f, 26f);
                _compactLabels[i] = HudUi.Label(row, "Text", words[i], 13f, theme.TextPrimary,
                    TextAlignmentOptions.MidlineLeft, false, UiFontRole.Body, true);
                if (i == 0) QuestInk.Compass(row, 3f, 5f);
                else if (i == 4)
                {
                    for (int f = 0; f < 5; f++)
                    {
                        MapGlyph g = f == 0 ? MapGlyph.Triangle : f == 1 ? MapGlyph.Diamond :
                            f == 2 ? MapGlyph.Trefoil : f == 3 ? MapGlyph.Asterisk : MapGlyph.Ring;
                        GlyphImage(row, "Faction" + f, g, theme.Faction[f], 12f, 3f + 15f * f, 5f);
                    }
                }
                else
                {
                    MapGlyph g = i == 1 ? MapGlyph.Cross : i == 2 || i == 3 || i == 8 ? MapGlyph.Disc :
                        i == 5 ? MapGlyph.Diamond : i == 7 ? MapGlyph.Plus : MapGlyph.Ring;
                    Color c = i == 2 ? theme.Info : i == 3 ? theme.TextSecondary :
                        i == 7 || i == 8 || i == 9 ? theme.Accent :
                        i == 10 ? theme.Success : theme.TextPrimary;
                    GlyphImage(row, "Icon", g, c, 12f, 3f, 5f);
                }
            }
        }

        // Restore the original hierarchy before the wide, planning or classic layout runs.
        void SetCompactKeyMode(bool on)
        {
            if (_compactKeyOn == on) return;
            _compactKeyOn = on;
            for (int k = 0; k < _ckScales.Length; k++)
            {
                if (_ckScales[k] == null) continue;
                _ckScales[k].BaseSize = on ? 13f : 11f;
                _ckScales[k].Refit();
            }
            _ckVersion = -1;
            if (on) { BuildCompactKey(); return; }
            if (_compactKeyScroll == null) return;
            _compactKeyScroll.gameObject.SetActive(false);
            if (_rewardClip != null) _rewardClip.enabled = false;
            _inViewHeading.rectTransform.SetParent(_contactRail, false);
            _contactsText.rectTransform.SetParent(_contactTextParent, false);
            var rect = _contactsText.rectTransform;
            rect.anchorMin = new Vector2(0f, 1f); rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(.5f, 1f); rect.offsetMin = rect.offsetMax = Vector2.zero;
            var fit = _contactsText.GetComponent<MythicTextScale>();
            if (fit != null) { fit.BaseSize = 7.7f * 1.5f; fit.Apply(TextScale()); }
            _contactScroll.gameObject.SetActive(true);
            if (_rewardStrip != null)
            {
                var elite = _rewardStrip.Find("Elite/EliteText")?.GetComponent<TMP_Text>();
                if (elite != null) FixSize(elite, 11f);
                var box = _rewardStrip.Find("Elite") as RectTransform;
                if (box != null) { box.offsetMin = new Vector2(0f, 5f); box.offsetMax = new Vector2(0f, 5f + RewardRow); }
            }
        }

        void PlaceCompactKey(float width, float height, float scale, float hudPixels)
        {
            _compactKeyScroll.gameObject.SetActive(true);
            _contactScroll.gameObject.SetActive(false);
            var frame = (RectTransform)_compactKeyScroll.transform;
            frame.anchorMin = Vector2.zero; frame.anchorMax = Vector2.one;
            frame.offsetMin = new Vector2(8f, 112f);
            frame.offsetMax = new Vector2(-8f, -35f - 7f * Mathf.Clamp01((scale - 1f) * 2f));
            _contactRail.Find("KeyHeading").gameObject.SetActive(true);
            float w = width - 16f;
            float size = Mathf.Max(13f * scale, 10.5f / Mathf.Max(.5f, hudPixels));
            for (int i = 0; i < CompactMapKeyLayout.Count; i++)
            {
                var cell = CompactMapKeyLayout.Cell(i, w, scale);
                var row = _compactRows[i];
                HudUi.Place(row, HudAnchor.TopLeft, cell.X, cell.Y, cell.W, cell.H);
                var label = _compactLabels[i];
                var rect = label.rectTransform;
                rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
                bool playerStack = i == 4 && w < 170f * scale;
                float inset = playerStack ? 3f : i == 4 ? 82f * scale : 18f * scale;
                rect.offsetMin = new Vector2(inset, 0f);
                rect.offsetMax = new Vector2(-1f, playerStack ? -20f * scale : 0f);
                var fit = label.GetComponent<MythicTextScale>();
                if (fit != null) fit.FitBox = false;
                FixSize(label, size);
                float iconY = (cell.H - 12f * scale) * .5f;
                if (i == 0)
                    HudUi.Place((RectTransform)row.Find("QuestPin"), HudAnchor.TopLeft, 1f, (cell.H - 16f * scale) * .5f, 16f * scale, 16f * scale);
                else if (i == 4)
                {
                    for (int f = 0; f < 5; f++)
                        HudUi.Place((RectTransform)row.Find("Faction" + f), HudAnchor.TopLeft,
                            2f + 15f * scale * f, playerStack ? 2f * scale : iconY, 14f * scale, 14f * scale);
                }
                else
                    HudUi.Place((RectTransform)row.Find("Icon"), HudAnchor.TopLeft, 2f, iconY, 14f * scale, 14f * scale);
            }
            float y = CompactMapKeyLayout.Height(w, scale) + 8f;
            if (_rewardStrip != null && _briefRewards)
            {
                _rewardTop = y;
                _rewardClip.enabled = true;
                HudUi.Place(_rewardStrip, HudAnchor.TopLeft, 0f, 0f, w, _rewardHeight - 9f);
                var elite = _rewardStrip.Find("Elite/EliteText")?.GetComponent<TMP_Text>();
                if (elite != null) FixSize(elite, size);
                var box = _rewardStrip.Find("Elite") as RectTransform;
                if (box != null) { box.offsetMin = new Vector2(0f, 5f); box.offsetMax = new Vector2(0f, 5f + 24f * scale); }
                y += _rewardHeight;
            }
            _inViewHeading.rectTransform.SetParent(_compactBody, false);
            HudUi.Place(_inViewHeading.rectTransform, HudAnchor.TopLeft, 4f, y, w - 8f, 22f);
            y += 24f;
            _contactsText.rectTransform.SetParent(_compactBody, false);
            FixSize(_contactsText, size);
            _compactContactTop = y; _compactWidth = w; _compactScale = scale;
            RefreshCompactContacts();
            FollowCompactKey(Vector2.zero);
        }

        // Keep the single strip on the panel for the planning and wide layouts. The same cells
        // follow the legend when it scrolls. A local mask also survives closing and reopening Tab.
        void FollowCompactKey(Vector2 unused)
        {
            if (!_compactKeyOn || !_briefRewards || _rewardStrip == null) return;
            var content = _compactBody.rect;
            _rewardStrip.position = _compactBody.TransformPoint(content.xMin, content.yMax - _rewardTop, 0f);

            // RectMask2D takes padding in canvas units. Measure even while the panel is inactive,
            // since the first layout can happen before the map is shown.
            var view = _compactKeyScroll.viewport;
            float top = view.InverseTransformPoint(_rewardStrip.position).y;
            float h = _rewardStrip.rect.height;
            float unit = Mathf.Abs(_clipSpace.InverseTransformVector(view.TransformVector(Vector3.up)).y);
            float below = Mathf.Clamp(view.rect.yMin - (top - h), 0f, h);
            float above = Mathf.Clamp(top - view.rect.yMax, 0f, h);
            var inset = new Vector4(0f, below * unit, 0f, above * unit);
            if (_rewardClip.padding != inset) _rewardClip.padding = inset;
        }

        // Called only when the displayed contact copy or layout changes.
        void RefreshCompactContacts()
        {
            if (!_compactKeyOn || _compactBody == null || _compactWidth < 1f) return;
            var rect = _contactsText.rectTransform;
            float width = _compactWidth - 12f;
            float h = Mathf.Max(24f, Mathf.Ceil(_contactsText.GetPreferredValues(_contactsText.text, width, 0f).y) + 6f);
            HudUi.Place(rect, HudAnchor.TopLeft, 6f, _compactContactTop, width, h);
            // The final scroll stop should start at a complete row. Pad the tail,
            // without snapping or changing the wheel/keyboard travel during a drag.
            float height = _compactContactTop + h + 8f;
            float offset = height - _compactKeyScroll.viewport.rect.height;
            if (offset > 0f)
            {
                float next = float.PositiveInfinity;
                for (int i = 0; i < _compactRows.Length; i++)
                {
                    var row = CompactMapKeyLayout.Cell(i, _compactWidth, _compactScale);
                    if (row.Y >= offset) next = Mathf.Min(next, row.Y);
                }
                if (_rewardStrip != null && _briefRewards)
                {
                    float y = CompactMapKeyLayout.Height(_compactWidth, _compactScale) + 8f;
                    if (y >= offset) next = Mathf.Min(next, y);
                    float top = y + 26f, stride = 24f * _compactScale;
                    float stop = top + Mathf.Max(0, Mathf.Ceil((offset - top) / stride)) * stride;
                    if (stop <= _compactContactTop - 26f) next = Mathf.Min(next, stop);
                }
                if (next >= offset && next - offset < 46f) height += next - offset;
            }
            _compactBody.sizeDelta = new Vector2(0f, height);
        }
    }
}
