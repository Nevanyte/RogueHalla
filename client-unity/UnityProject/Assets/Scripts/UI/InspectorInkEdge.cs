using UnityEngine;
using UnityEngine.UI;

namespace Roguehalla.Client
{
    /// <summary>Broken, passive pigment at the margins and between native text rows.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class InspectorInkEdge : MaskableGraphic
    {
        static readonly Color32 Gold = new Color32(194, 155, 76, 225);
        static readonly Color32 Ivory = new Color32(241, 216, 158, 208);
        static readonly Color32 Red = new Color32(194, 64, 43, 242);
        static readonly Color32 Wash = new Color32(176, 145, 77, 105);
        readonly float[] _rows = new float[4];
        int _count;
        Color32 _tone;
        internal void SetTone(Color32 tone) { _tone = tone; }
        internal void BeginRows() { _count = 0; }
        internal void Row(float y) { if (_count < _rows.Length) _rows[_count++] = y; }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = rectTransform.rect;
            if (r.width < 60 || r.height < 35) return;
            Cut(vh, r, Gold, 3, 12, 5, 5, 38, 3);
            Cut(vh, r, Ivory, 8, 4, 32, 3, 19, 6);
            Cut(vh, r, Red, r.width - 24, 5, r.width - 17, 2, r.width - 12, 7);
            Cut(vh, r, Gold, r.width - 15, 5, r.width - 6, 3, r.width - 9, 7);
            Cut(vh, r, _tone, 3, 17, 7, 11, 5, 35);
            Cut(vh, r, Gold, 3, 34, 5, 29, 4, r.height - 14);
            Cut(vh, r, Ivory, r.width - 15, r.height - 5, r.width - 5, r.height - 9, r.width - 6, r.height - 5);
            for (int i = 0; i + 1 < _count; i++)
            {
                float y = _rows[i];
                if (y >= r.height - 8) continue;
                float end = Mathf.Min(r.width - 12, 62 + i * 19);
                Cut(vh, r, Wash, 35, y, end, y - .35f, end - 7, y + .4f);
            }
        }

        static void Cut(VertexHelper vh, Rect r, Color32 c, float ax, float ay, float bx, float by, float cx, float cy)
        {
            int n = vh.currentVertCount;
            vh.AddVert(new Vector3(r.xMin + ax, r.yMax - ay, 0), c, Vector2.zero);
            vh.AddVert(new Vector3(r.xMin + bx, r.yMax - by, 0), c, Vector2.zero);
            vh.AddVert(new Vector3(r.xMin + cx, r.yMax - cy, 0), c, Vector2.zero);
            vh.AddTriangle(n, n + 1, n + 2);
        }
    }
}
