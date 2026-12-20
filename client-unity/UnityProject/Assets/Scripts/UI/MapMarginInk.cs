using UnityEngine;
using UnityEngine.UI;

namespace Roguehalla.Client
{
    /// <summary>Passive washes in the unused space surrounding a rectangular minimap.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class MapMarginInk : MaskableGraphic
    {
        int _width, _height;

        public static MapMarginInk Attach(RectTransform parent)
        {
            var go = new GameObject("Minimap paper margins", typeof(RectTransform));
            var r = (RectTransform)go.transform;
            r.SetParent(parent, false);
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = r.offsetMax = Vector2.zero;
            r.SetAsFirstSibling();
            var ink = go.AddComponent<MapMarginInk>();
            ink.raycastTarget = false;
            return ink;
        }

        public void SetMapSize(int width, int height)
        {
            if (_width == width && _height == height) return;
            _width = width;
            _height = height;
            SetVerticesDirty();
        }

        // Same centred FitInParent rectangle used by AspectRatioFitter.
        public static Rect Fit(Rect bounds, int width, int height)
        {
            if (width <= 0 || height <= 0 || bounds.width <= 0 || bounds.height <= 0) return bounds;
            float scale = Mathf.Min(bounds.width / width, bounds.height / height);
            var size = new Vector2(width * scale, height * scale);
            return new Rect(bounds.center - size * .5f, size);
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect bounds = rectTransform.rect;
            if (!Bootstrap.UseSculpture || _width <= 0 || _height <= 0) return;
            Rect map = Fit(bounds, _width, _height);
            Band(vh, Rect.MinMaxRect(bounds.xMin, bounds.yMin, bounds.xMax, map.yMin), false, false);
            Band(vh, Rect.MinMaxRect(bounds.xMin, map.yMax, bounds.xMax, bounds.yMax), false, true);
            Band(vh, Rect.MinMaxRect(bounds.xMin, map.yMin, map.xMin, map.yMax), true, false);
            Band(vh, Rect.MinMaxRect(map.xMax, map.yMin, bounds.xMax, map.yMax), true, true);
        }

        // Keep the folds and the dry edge on the paper side of the seam.
        static void Band(VertexHelper vh, Rect r, bool vertical, bool reverse)
        {
            float cross = vertical ? r.width : r.height;
            float along = vertical ? r.height : r.width;
            if (cross < .5f || along < .5f) return;
            Vector2 Face(float u, float v)
            {
                if (reverse) { u = 1f - u; v = 1f - v; }
                return vertical ? new Vector2(r.xMin + v * cross, r.yMin + u * along)
                    : new Vector2(r.xMin + u * along, r.yMin + v * cross);
            }
            var dusk = new Color32(22, 30, 51, 255);
            var sea = new Color32(46, 61, 83, 255);
            var near = new Color32(12, 18, 33, 255);
            Quad(vh, Face(0, 0), Face(0, 1), Face(1, 1), Face(1, 0), near, sea, dusk, dusk);
            if (cross < 7f || along < 38f) return;
            const int intervals = 24;
            for (int layer = 0; layer < 3; layer++)
            {
                var edge = layer == 0 ? new Color32(135, 154, 157, 33) :
                    layer == 1 ? new Color32(41, 68, 80, 125) : new Color32(10, 17, 35, 170);
                var baseTone = new Color32(12, 21, 39, 55);
                float first = 0;
                for (int i = 0; i <= intervals; i++)
                {
                    float u = i / (float)intervals;
                    float j = (i * 17 + i * i * 5 + layer * 9 + (reverse ? 8 : 0)) % 23 / 23f;
                    float sweep = .12f * Mathf.Cos(u * 9f - layer * .81f) + .06f * Mathf.Sin(u * 17f + layer);
                    float v = Mathf.Clamp(.64f - .19f * layer + sweep + (j - .5f) * .23f, .024f, .93f);
                    if (i != 0)
                    {
                        float a = (i - 1f) / intervals;
                        Quad(vh, Face(a, 0), Face(a, first), Face(u, v), Face(u, 0), baseTone, edge, edge, baseTone);
                    }
                    first = v;
                }
            }
            var gold = new Color32(210, 168, 98, 137);
            var fade = new Color32(178, 137, 78, 12);
            float line = Mathf.Min(.10f, 1.24f / cross);
            Quad(vh, Face(.016f, .967f), Face(.12f, .975f - line), Face(.62f, .973f), Face(.24f, .976f), gold, gold, fade, gold);
            Quad(vh, Face(.67f, .981f), Face(.84f, .97f - line), Face(.967f, .963f), Face(.78f, .981f), fade, gold, gold, fade);
        }

        static void Quad(VertexHelper vh, Vector2 a, Vector2 b, Vector2 c, Vector2 d,
            Color32 ca, Color32 cb, Color32 cc, Color32 cd)
        {
            int i = vh.currentVertCount;
            vh.AddVert(a, ca, Vector2.zero); vh.AddVert(b, cb, Vector2.zero);
            vh.AddVert(c, cc, Vector2.zero); vh.AddVert(d, cd, Vector2.zero);
            vh.AddTriangle(i, i+1, i+2); vh.AddTriangle(i+2, i+3, i);
        }
    }
}
