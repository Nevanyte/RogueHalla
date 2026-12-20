using System;
using UnityEngine;
using UnityEngine.UI;

namespace Roguehalla.Client
{
    /// <summary>Passive ink paths for the hub's existing five-weapon guide.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class CounterGuideInk : MaskableGraphic
    {
        internal bool Compact;
        string[] _order;
        WeaponCounterGuide.Edge[] _edges;
        Button[] _nodes;
        string _active;
        readonly Vector2[] _centres = new Vector2[5], _half = new Vector2[5];
        static readonly Color32 Shadow = new Color32(15, 24, 39, 230);
        static readonly Color32 Dry = new Color32(219, 183, 111, 190);

        internal void Show(string[] order, WeaponCounterGuide.Edge[] edges, Button[] nodes, string active)
        {
            _order = order; _edges = edges; _nodes = nodes; _active = active;
            raycastTarget = false;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (_order == null || _edges == null || _nodes == null || _nodes.Length != 5) return;
            for (int i = 0; i < _nodes.Length; i++)
            {
                var node = _nodes[i] != null ? _nodes[i].transform as RectTransform : null;
                if (node == null) return;
                _centres[i] = rectTransform.InverseTransformPoint(node.TransformPoint(node.rect.center));
                _half[i] = node.rect.size * .5f;
            }
            // Paint inactive paths first so the selected weapon's paths remain legible.
            for (int pass = 0; pass < 2; pass++)
                foreach (var edge in _edges)
                {
                    bool picked = edge.Winner == _active || edge.Loser == _active;
                    if (picked != (pass == 1)) continue;
                    int from = Array.IndexOf(_order, edge.Winner), to = Array.IndexOf(_order, edge.Loser);
                    if (from < 0 || to < 0 || from == to) continue;
                    Color32 pigment = picked ? (edge.Winner == _active ? ShowcasePalette.Success : ShowcasePalette.Warning)
                        : (Color32)Color.Lerp(ShowcasePalette.PanelStroke, ShowcasePalette.MutedText, .48f);
                    Arrow(vh, from, to, edge.Diagonal, picked, pigment);
                }
            int selected = Array.IndexOf(_order, _active);
            if (selected >= 0) Selection(vh, _centres[selected], _half[selected]);
        }

        static void Selection(VertexHelper vh, Vector2 centre, Vector2 half)
        {
            half += new Vector2(2f, 2f);
            Vector2 lo = centre - half, hi = centre + half;
            Color32 gold = ShowcasePalette.Gold;
            // Broken corner strokes leave the native label and status mark clear.
            Ribbon(vh, new Vector2(lo.x, hi.y), new Vector2(lo.x + half.x * .78f, hi.y),
                Vector2.up, 1.2f, .35f, gold);
            Ribbon(vh, new Vector2(hi.x - half.x * .58f, hi.y), new Vector2(hi.x, hi.y),
                Vector2.up, .25f, 1.2f, gold);
            Ribbon(vh, new Vector2(lo.x, lo.y), new Vector2(lo.x, lo.y + half.y * .72f),
                Vector2.right, 1.1f, .25f, gold);
            Ribbon(vh, new Vector2(hi.x, lo.y), new Vector2(hi.x, lo.y + half.y * .56f),
                Vector2.right, 1.1f, .25f, gold);
            Ribbon(vh, new Vector2(lo.x + half.x * .37f, lo.y), new Vector2(hi.x, lo.y),
                Vector2.up, .25f, 1.15f, gold);
        }

        // Distance from a node centre to its rectangular edge in this direction.
        static float Exit(Vector2 direction, Vector2 half)
        {
            float x = Mathf.Abs(direction.x) > .0001f ? half.x / Mathf.Abs(direction.x) : float.MaxValue;
            float y = Mathf.Abs(direction.y) > .0001f ? half.y / Mathf.Abs(direction.y) : float.MaxValue;
            return Mathf.Min(x, y) + 6f;
        }

        void Arrow(VertexHelper vh, int from, int to, bool dashed, bool picked, Color32 pigment)
        {
            if (Compact) { CompactArrow(vh, from, to, dashed, picked, pigment); return; }
            Vector2 delta = _centres[to] - _centres[from];
            float distance = delta.magnitude;
            if (distance < .01f) return;
            Vector2 dir = delta / distance, side = new Vector2(-dir.y, dir.x);
            Vector2 start = _centres[from] + dir * Exit(dir, _half[from]);
            Vector2 end = _centres[to] - dir * Exit(dir, _half[to]);
            float length = Vector2.Dot(end - start, dir);
            if (length < 4f) return; // The legend still lists the relation at tiny widths.
            float head = Mathf.Min(picked ? 17.5f : 13f, length * .38f);
            float wing = Mathf.Min(picked ? 7.7f : 5.7f, head * .52f);
            float shaft = Mathf.Max(0f, length - head);
            float width = picked ? 2.95f : 1.72f;
            float step = dashed ? 21f : 14f;
            for (float d = 0f; d < shaft; d += step)
            {
                float stop = Mathf.Min(shaft, d + (dashed ? 12.5f : step));
                Vector2 a = start + dir * d, b = start + dir * stop;
                // A slight angled nib, kept inside the existing path corridor.
                float pressure = 1f - .23f * (d / length);
                float wa = width * (d == 0f ? .58f : 1.07f) * pressure, wb = width * .8f * pressure;
                Ribbon(vh, a, b, side, wa + 1f, wb + 1f, Shadow);
                Ribbon(vh, a, b, side, wa, wb, pigment);
                if (picked && stop - d > 5f)
                    Ribbon(vh, Vector2.Lerp(a, b, .12f) + side * 1.4f,
                        Vector2.Lerp(a, b, .60f) + side * 1.4f, side, .76f, .12f, Dry);
            }
            Vector2 basePoint = end - dir * head;
            Triangle(vh, end, basePoint + side * (wing + 1f) - dir, basePoint - side * (wing + 1f) - dir, Shadow);
            Triangle(vh, end, basePoint + side * wing, basePoint - side * wing, pigment);
        }

        // At map-rail size use a finer cut nib. The same edge data and node bounds
        // determine every path. No additional mark is placed on the map.
        void CompactArrow(VertexHelper vh, int from, int to, bool dashed, bool picked, Color32 pigment)
        {
            Vector2 delta = _centres[to] - _centres[from];
            float distance = delta.magnitude;
            if (distance < .01f) return;
            Vector2 dir = delta / distance, side = new Vector2(-dir.y, dir.x);
            Vector2 start = _centres[from] + dir * (Exit(dir, _half[from]) - 3f);
            Vector2 end = _centres[to] - dir * (Exit(dir, _half[to]) - 3f);
            float length = Vector2.Dot(end - start, dir);
            if (length < 4f) return;
            float head = Mathf.Min(picked ? 11f : 8f, length * .42f);
            float wing = Mathf.Min(picked ? 4.8f : 3.6f, head * .52f);
            float shaft = length - head;
            float width = picked ? 1.85f : 1.15f;
            float step = dashed ? 13f : 11f;
            for (float d = 0; d < shaft; d += step)
            {
                float stop = Mathf.Min(shaft, d + (dashed ? 8f : step));
                Vector2 a = start + dir * d, b = start + dir * stop;
                float pressure = 1f - .25f * d / length;
                float wa = width * (d == 0f ? .55f : 1f) * pressure, wb = width * .72f * pressure;
                Ribbon(vh, a, b, side, wa + .65f, wb + .65f, Shadow);
                Ribbon(vh, a, b, side, wa, wb, pigment);
                if (picked && stop - d > 4f)
                    Ribbon(vh, Vector2.Lerp(a, b, .1f) + side * .8f,
                        Vector2.Lerp(a, b, .51f) + side * .8f, side, .38f, .07f, Dry);
            }
            Vector2 basePoint = end - dir * head;
            Triangle(vh, end, basePoint + side * (wing + .65f) - dir * .65f,
                basePoint - side * (wing + .65f) - dir * .65f, Shadow);
            Triangle(vh, end, basePoint + side * wing, basePoint - side * wing, pigment);
            if (picked && head > 5f)
                Triangle(vh, end - dir * 1.5f, basePoint + side * wing * .65f,
                    basePoint + side * wing * .22f, Dry);
        }

        static void Ribbon(VertexHelper vh, Vector2 a, Vector2 b, Vector2 side, float wa, float wb, Color32 color)
        {
            int i = vh.currentVertCount;
            vh.AddVert(a + side * wa, color, Vector2.zero);
            vh.AddVert(a - side * wa, color, Vector2.zero);
            vh.AddVert(b - side * wb, color, Vector2.zero);
            vh.AddVert(b + side * wb, color, Vector2.zero);
            vh.AddTriangle(i, i + 1, i + 2); vh.AddTriangle(i, i + 2, i + 3);
        }

        static void Triangle(VertexHelper vh, Vector2 a, Vector2 b, Vector2 c, Color32 color)
        {
            int i = vh.currentVertCount;
            vh.AddVert(a, color, Vector2.zero); vh.AddVert(b, color, Vector2.zero); vh.AddVert(c, color, Vector2.zero);
            vh.AddTriangle(i, i + 1, i + 2);
        }
    }

    // Keep room for the 68 x 26 labels and all ten corridors. Scale the
    // complete square, so each hit target travels with its painted button.
    [ExecuteAlways]
    internal sealed class CounterGuideFit : UnityEngine.EventSystems.UIBehaviour
    {
        RectTransform _paper;

        internal void Bind(RectTransform paper)
        {
            _paper = paper;
            Fit();
        }

        protected override void OnEnable() { base.OnEnable(); Fit(); }

        protected override void OnRectTransformDimensionsChange()
        {
            base.OnRectTransformDimensionsChange();
            Fit();
        }

        void Fit()
        {
            if (_paper == null) return;
            var region = ((RectTransform)transform).rect;
            float side = Mathf.Max(0, Mathf.Min(region.width, region.height));
            const float design = 230f;
            _paper.sizeDelta = new Vector2(design, design);
            float scale = side / design;
            _paper.localScale = new Vector3(scale, scale, 1f);
        }
    }
}
