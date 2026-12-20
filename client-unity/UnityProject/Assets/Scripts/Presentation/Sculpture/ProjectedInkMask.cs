using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Scan the convex outline of each moving body part into a single soft-edged footprint.</summary>
    internal sealed class ProjectedInkMask
    {
        const int Limit = ProjectedShadowForms.MaxCorners;
        readonly Vector2[] _sorted = new Vector2[Limit];
        readonly Vector2[] _hull = new Vector2[2 * Limit + 1];
        readonly float[] _left = new float[LightShadowAtlas.Size], _right = new float[LightShadowAtlas.Size];

        static float Cross(Vector2 a, Vector2 b, Vector2 c) =>
            (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);

        int Outline(int count)
        {
            int n = 0;
            for (int i = 0; i < count; i++)
            {
                var p = _sorted[i];
                while (n >= 2 && Cross(_hull[n - 2], _hull[n - 1], p) <= 0) n--;
                _hull[n++] = p;
            }
            int upper = n + 1;
            for (int i = count - 2; i >= 0; i--)
            {
                var p = _sorted[i];
                while (n >= upper && Cross(_hull[n - 2], _hull[n - 1], p) <= 0) n--;
                _hull[n++] = p;
            }
            return n - 1;
        }

        // Short horizontal spans. The outer two pixels of every cell stay clear under bilinear sampling.
        internal void Mark(byte[] field, int start, int stride, int size, Vector2[] dots,
            int index, int count, Vector2 low, float scale) =>
            MarkTinted(field, start, stride, size, dots, index, count, low, scale, 255);

        internal void MarkTinted(byte[] field, int start, int stride, int size, Vector2[] dots,
            int index, int count, Vector2 low, float scale, byte opacity)
        {
            float y0 = size, y1 = 0;
            for (int i = 0; i < count; i++)
            {
                var p = (dots[index + i] - low) * scale;
                int n = i;
                while (n > 0 && (_sorted[n - 1].x > p.x ||
                    (_sorted[n - 1].x == p.x && _sorted[n - 1].y > p.y)))
                {
                    _sorted[n] = _sorted[n - 1];
                    n--;
                }
                _sorted[n] = p;
                if (p.y < y0) y0 = p.y;
                if (p.y > y1) y1 = p.y;
            }
            int edges = Outline(count);
            if (edges < 3) return;
            int first = Mathf.Clamp(Mathf.FloorToInt(y0), 2, size - 3);
            int last = Mathf.Clamp(Mathf.FloorToInt(y1), 2, size - 3);
            for (int y = first; y <= last; y++) { _left[y] = size; _right[y] = -1; }
            for (int i = 0; i < edges; i++)
            {
                var a = _hull[i]; var b = _hull[i + 1];
                if (a.y > b.y) { var tmp = a; a = b; b = tmp; }
                float rise = b.y - a.y;
                int lo = Mathf.Max(first, Mathf.FloorToInt(a.y));
                int hi = Mathf.Min(last, Mathf.FloorToInt(b.y));
                float slope = rise < .00001f ? 0 : (b.x - a.x) / rise;
                for (int row = lo; row <= hi; row++)
                {
                    float l = a.x + Mathf.Max(0, row - a.y) * slope;
                    float r = b.x - Mathf.Max(0, b.y - row - 1) * slope;
                    if (l > r) { float tmp = l; l = r; r = tmp; }
                    if (l < _left[row]) _left[row] = l;
                    if (r > _right[row]) _right[row] = r;
                }
            }
            for (int y = first; y <= last; y++)
            {
                int i = start + y * stride;
                float l = Mathf.Max(2, _left[y]), r = Mathf.Min(size - 2f, _right[y]);
                if (l >= r) continue;
                int left = Mathf.Clamp(Mathf.FloorToInt(l), 2, size - 3);
                int right = Mathf.Clamp(Mathf.FloorToInt(r), left, size - 3);
                float weight = opacity * Mathf.Clamp01(Mathf.Min(y + 1, y1) - Mathf.Max(y, y0));
                if (left == right) { Edge(field, i + left, weight * Mathf.Min(1, r - l)); continue; }
                Edge(field, i + left, weight * (left + 1 - l));
                for (int k = left + 1; k < right; k++)
                    if (weight > field[i + k]) field[i + k] = (byte)weight;
                Edge(field, i + right, weight * (r - right));
            }
        }

        static void Edge(byte[] field, int at, float value)
        {
            if (value > field[at]) field[at] = (byte)Mathf.Min(value, 255);
        }
    }
}
