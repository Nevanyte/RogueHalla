using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Roguehalla.Client
{
    /// <summary>Non-interactive marks and responsive row placement for the sculpted settings card.</summary>
    internal static class SettingsInk
    {
        internal static bool Enabled => Bootstrap.UseSculpture;

        internal static void Section(RectTransform row, string name)
        {
            if (!Enabled || row == null) return;
            int index = System.Array.IndexOf(new[] { "Display", "Effects", "Audio", "Readout", "Map", "Controls", "Tutorial" }, name);
            if (index < 0) return;
            var box = HudUi.Box(row, "Settings section ink", HudAnchor.MiddleLeft, 0, 0, 15, 15);
            var mark = box.gameObject.AddComponent<SettingsMark>();
            mark.raycastTarget = false; mark.Kind = index;
            mark.color = UiTheme.Current.Accent;
            box.SetAsFirstSibling();
            var label = row.Find("SectionLabel") as RectTransform;
            if (label != null) label.offsetMin = new Vector2(20, label.offsetMin.y);
        }

        internal static SettingsMark Switch(RectTransform track)
        {
            if (!Enabled) return null;
            // A separate graphic leaves the native button and track as the only hit target.
            var rect = MythicUi.Rect(track, "Switch ink", Vector2.zero, Vector2.one);
            var mark = rect.gameObject.AddComponent<SettingsMark>();
            mark.raycastTarget = false;
            mark.State(false);
            return mark;
        }

        internal static void Focus(Selectable control, float radius)
        {
            if (!Enabled || control == null) return;
            UiFocusHalo.Attach(control, radius);
            if (control.GetComponentInParent<ScrollRect>(true) && !control.GetComponent<LedgerInkFocus>())
                control.gameObject.AddComponent<LedgerInkFocus>();
        }

        internal enum RowKind { Value, Slider, Segments }

        // Preserve the original native rects when returning to a wide layout.
        internal sealed class RowFit
        {
            struct Saved
            {
                internal RectTransform rect;
                Vector2 min, max, pivot, offsetMin, offsetMax;
                internal Saved(RectTransform r)
                {
                    rect = r; min = r.anchorMin; max = r.anchorMax; pivot = r.pivot;
                    offsetMin = r.offsetMin; offsetMax = r.offsetMax;
                }
                internal void Restore()
                {
                    if (!rect) return;
                    rect.anchorMin = min; rect.anchorMax = max; rect.pivot = pivot;
                    rect.offsetMin = offsetMin; rect.offsetMax = offsetMax;
                }
            }

            readonly RectTransform _row, _label, _control, _value;
            readonly LayoutElement _layout;
            readonly RowKind _kind;
            readonly List<Saved> _saved = new List<Saved>();

            internal RowFit(RectTransform row, RowKind kind, RectTransform control, RectTransform value = null)
            {
                _row = row; _kind = kind; _control = control; _value = value;
                _label = row.Find("SettingLabel") as RectTransform;
                _layout = row.GetComponent<LayoutElement>();
                Save(_label); Save(control); Save(value);
                if (kind == RowKind.Segments && control != null)
                    for (int i = 0; i < control.childCount; i++)
                        Save(control.GetChild(i) as RectTransform);
            }

            void Save(RectTransform r) { if (r != null) _saved.Add(new Saved(r)); }

            internal void Apply(float width, float scale)
            {
                if (!_row || !_label || !_control || !_layout) return;
                foreach (var saved in _saved) saved.Restore();
                _layout.minHeight = _layout.preferredHeight = ModernSettingsView.RowHeight;
                if (width >= 264f && scale <= 1.15f) return;
                _layout.minHeight = _layout.preferredHeight = 58f;
                _label.anchorMin = new Vector2(0, 1); _label.anchorMax = Vector2.one;
                _label.pivot = new Vector2(.5f, 1);
                _label.offsetMin = new Vector2(0, -29); _label.offsetMax = Vector2.zero;
                if (_kind == RowKind.Slider)
                {
                    HudUi.Place(_control, HudAnchor.BottomRight, 46, 4, Mathf.Min(180, Mathf.Max(30, width - 46)), 20);
                    if (_value) HudUi.Place(_value, HudAnchor.BottomRight, 0, 4, 40, 20);
                }
                else if (_kind == RowKind.Value)
                    HudUi.Place(_control, HudAnchor.BottomRight, 0, 4, Mathf.Min(180, width), 24);
                else
                {
                    float span = Mathf.Min(240, width), step = span / UiDisplayPreferences.MinimapScales.Length;
                    HudUi.Place(_control, HudAnchor.BottomRight, 0, 4, span, 24);
                    for (int i = 0; i < _control.childCount; i++)
                    {
                        var child = _control.GetChild(i) as RectTransform;
                        if (child) HudUi.Place(child, HudAnchor.TopLeft, i * step, 0, step, 24);
                    }
                }
            }
        }
    }

    /// <summary>Small ink strokes drawn within their own bounds. No raycasts or animation.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class SettingsMark : MaskableGraphic
    {
        internal int Kind;
        internal void State(bool on)
        {
            Kind = on ? 8 : 9;
            var rect = rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
            rect.sizeDelta = new Vector2(14f, 14f);
            rect.anchoredPosition = new Vector2(on ? -8f : 8f, 0);
            color = on ? UiTheme.Current.OutlineDark : UiTheme.Current.TextSecondary;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper v)
        {
            v.Clear();
            Rect r = rectTransform.rect;
            Vector2 P(float x, float y) => new Vector2(r.xMin + x * r.width, r.yMin + y * r.height);
            void Stroke(float ax, float ay, float bx, float by, float thick = .075f)
            {
                Vector2 a = P(ax, ay), b = P(bx, by), d = (b - a).normalized;
                Vector2 n = new Vector2(-d.y, d.x) * Mathf.Min(r.width, r.height) * thick;
                int i = v.currentVertCount;
                v.AddVert(a - n, color, Vector2.zero); v.AddVert(a + n, color, Vector2.zero);
                v.AddVert(b + n * .62f, color, Vector2.zero); v.AddVert(b - n * .76f, color, Vector2.zero);
                v.AddTriangle(i, i + 1, i + 2); v.AddTriangle(i, i + 2, i + 3);
            }
            switch (Kind)
            {
                case 0:
                    Stroke(.09f,.3f,.91f,.3f); Stroke(.1f,.3f,.1f,.86f); Stroke(.1f,.84f,.9f,.84f);
                    Stroke(.9f,.86f,.9f,.28f); Stroke(.25f,.12f,.75f,.12f); break;
                case 1:
                    Stroke(.13f,.63f,.89f,.51f,.105f); Stroke(.38f,.09f,.62f,.90f,.115f);
                    Stroke(.75f,.77f,.84f,.91f); Stroke(.17f,.16f,.30f,.31f); break;
                case 2:
                    Stroke(.08f,.4f,.32f,.4f); Stroke(.28f,.4f,.55f,.8f); Stroke(.54f,.8f,.54f,.2f);
                    Stroke(.54f,.2f,.28f,.4f); Stroke(.76f,.70f,.90f,.52f); Stroke(.90f,.52f,.75f,.31f); break;
                case 3:
                    Stroke(.16f,.16f,.16f,.65f,.115f); Stroke(.5f,.16f,.5f,.9f,.105f);
                    Stroke(.84f,.16f,.84f,.48f,.105f); break;
                case 4:
                    Stroke(.09f,.22f,.16f,.74f); Stroke(.15f,.74f,.4f,.89f); Stroke(.4f,.89f,.67f,.7f);
                    Stroke(.66f,.7f,.91f,.85f); Stroke(.9f,.86f,.82f,.24f); Stroke(.4f,.87f,.33f,.27f);
                    Stroke(.33f,.26f,.62f,.1f); Stroke(.62f,.1f,.68f,.67f); break;
                case 5:
                    Stroke(.06f,.54f,.55f,.54f,.09f); Stroke(.30f,.29f,.30f,.82f,.1f);
                    Stroke(.67f,.32f,.81f,.32f,.11f); Stroke(.78f,.64f,.92f,.64f,.11f); break;
                case 6:
                    Stroke(.1f,.21f,.1f,.86f); Stroke(.1f,.85f,.51f,.68f); Stroke(.51f,.68f,.90f,.85f);
                    Stroke(.9f,.85f,.9f,.22f); Stroke(.1f,.30f,.50f,.12f); Stroke(.50f,.12f,.9f,.30f);
                    Stroke(.50f,.66f,.50f,.12f); break;
                case 8: Stroke(.13f,.48f,.41f,.22f,.10f); Stroke(.41f,.22f,.88f,.82f,.10f); break;
                case 9: Stroke(.15f,.5f,.85f,.5f,.09f); break;
            }
        }
    }

    /// <summary>Cut the default handle into a small ivory brush ferrule. Keep the original hit rectangle and tint.</summary>
    [DisallowMultipleComponent]
    internal sealed class SettingsHandle : BaseMeshEffect
    {
        public override void ModifyMesh(VertexHelper v)
        {
            if (!IsActive() || v.currentVertCount == 0) return;
            UIVertex tint = UIVertex.simpleVert;
            v.PopulateUIVertex(ref tint, 0);
            Rect r = graphic.rectTransform.rect;
            v.Clear();
            void P(float x, float y, Color32 c) => v.AddVert(
                new Vector2(r.xMin + x * r.width, r.yMin + y * r.height), c, new Vector2(.5f, .5f));
            Color32 ivory = tint.color;
            P(0, .47f, ivory); P(.45f, 1, ivory); P(1, .53f, ivory); P(.57f, 0, ivory);
            v.AddTriangle(0, 1, 2); v.AddTriangle(0, 2, 3);
            var seal = new Color32(144, 50, 35, ivory.a);
            P(.28f, .50f, seal); P(.49f, .74f, seal); P(.72f, .5f, seal); P(.54f, .25f, seal);
            v.AddTriangle(4, 5, 6); v.AddTriangle(4, 6, 7);
        }
    }
}
