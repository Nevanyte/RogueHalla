using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Pressure, taper and split-tip primitives. Each stroke is a contiguous triangle strip.</summary>
    public sealed partial class InkCanvas
    {
        void Face(Vector3 a, Vector3 b, Vector3 c, Color32 paint)
        {
            if (paint.a == 0 || !Reserve(3, 3)) return;
            Triangle(_n, _n + 1, _n + 2);
            Vertex(a, paint); Vertex(b, paint); Vertex(c, paint);
        }

        void Panel(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color32 start, Color32 end)
        {
            if (!Reserve(4, 6)) return;
            Triangle(_n, _n + 1, _n + 2);
            Triangle(_n, _n + 2, _n + 3);
            Vertex(a, start); Vertex(b, start); Vertex(c, end); Vertex(d, end);
        }

        void Link()
        {
            Triangle(_n - 2, _n - 1, _n);
            Triangle(_n, _n - 1, _n + 1);
        }

        static Vector3 Side(Vector3 tangent)
        {
            var flat = V(-tangent.y, tangent.x);
            if (flat.sqrMagnitude < .0001f) return Vector3.right;
            return flat.normalized;
        }

        // A cubic with separate timing and pressure. start/end trim the stroke for writing and lifting.
        void Brush(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float width, Color32 tail, Color32 tip,
                   float start = 0, float end = 1, float dry = .65f, float bias = -.32f, int steps = 13,
                   bool standing = false)
        {
            start = Mathf.Clamp01(start);
            end = Mathf.Clamp01(end);
            if (end - start < .003f || width <= .0001f || (tail.a == 0 && tip.a == 0)) return;
            int count = _low ? Mathf.Max(4, steps / 2) : steps;
            if (!Reserve(2 * (count + 1), 6 * count)) return;
            Vector3 ab = b - a, bc = c - b, cd = d - c;
            for (int i = 0; i <= count; i++)
            {
                float s = (float)i / count, t = Mathf.Lerp(start, end, s), r = 1 - t;
                Vector3 center = a * (r * r * r) + b * (3 * t * r * r) + c * (3 * t * t * r) + d * (t * t * t);
                Vector3 tangent = ab * (r * r) + bc * (2 * r * t) + cd * (t * t);
                Vector3 side = standing ? V(-tangent.z, 0, tangent.x).normalized : Side(tangent);
                float half = .5f * width * Mathf.Sqrt(Bell(s)) * (1 + (s * 2 - 1) * bias);
                float grain = dry > 0 ? dry * (Dice(i + 23) - .5f) : 0;
                var paint = Color32.Lerp(tail, tip, s);
                if (i > 0) Link();
                Vertex(center + side * (half * (1 + grain * .42f)), paint, t, 1, dry);
                Vertex(center - side * (half * (1 - grain * .32f)), paint, t, -1, dry);
            }
        }

        void Dash(Vector3 a, Vector3 b, float width, Color32 color, float dry = .45f)
        {
            var span = b - a;
            Brush(a, a + span * .29f, a + span * .71f, b, width, color, color, dry: dry, steps: 6);
        }

        void Bow(Vector3 a, Vector3 b, Vector3 bend, float width, Color32 tail, Color32 tip,
                 float start = 0, float end = 1, float dry = .62f)
        {
            var third = (b - a) * .333333f;
            Brush(a, a + third + bend, b - third + bend, b, width, tail, tip, start, end, dry, steps: 10);
        }

        void Arc(Vector3 center, float radius, float from, float span, float width, Color32 tail, Color32 tip,
                 float height = 0, float drift = 0, float dry = .56f, float squeeze = 1, float tilt = 0)
        {
            if (width < .0001f || Mathf.Abs(span) < .001f || (tail.a == 0 && tip.a == 0)) return;
            int count = Mathf.Clamp(Mathf.CeilToInt(Mathf.Abs(span) * (_low ? 3 : 6)), 5, 48);
            if (!Reserve(2 * (count + 1), 6 * count)) return;
            for (int i = 0; i <= count; i++)
            {
                float s = (float)i / count, a = from + span * s;
                float rough = dry > 0 ? dry * (Dice(i + 81) - .5f) : 0;
                float h = .5f * width * Mathf.Sqrt(Bell(s)) * (.62f + .76f * s);
                var outwards = V(Mathf.Cos(a), Mathf.Sin(a) * squeeze, Mathf.Sin(a) * tilt);
                var p = center + outwards * (radius + drift * s) + Lift(height * s);
                var paint = Color32.Lerp(tail, tip, s);
                if (i > 0) Link();
                Vertex(p + outwards * (h * (1 + .44f * rough)), paint, s, 1, dry);
                Vertex(p - outwards * (h * (1 - .34f * rough)), paint, s, -1, dry);
            }
        }

        // Two unequal hooks leave a visible seam. The rim is intentionally never a solid targeting circle.
        void Seal(Vector3 c, float r, float a, float w, Color32 ink, Color32 light, float tilt = 0)
        {
            float y = 1 - Mathf.Abs(tilt) * .77f;
            Arc(c, r, a, 3.67f, w, ink, light, drift: .03f * r, squeeze: y, tilt: tilt);
            Arc(c, r * 1.03f, a + 3.78f, 2.34f, w * .74f, light, ink, drift: -.04f * r, squeeze: y, tilt: tilt);
        }

        void Nib(Vector3 c, Vector3 ray, Vector3 cross, Color32 dark, Color32 light)
        {
            var heel = c - ray * .64f;
            var point = c + ray;
            Face(heel, c + cross, point, light);
            Face(heel, point, c - cross, dark);
        }

        void Splint(Vector3 c, float a, float halfLength, float width, Color32 dark, Color32 light, float height = 0)
        {
            var ray = Ray(a);
            Nib(c, ray * halfLength + Lift(height), V(-ray.y, ray.x) * width, dark, light);
        }

        void Glint(Vector3 c, float a, float size, Color32 accent)
        {
            if (size <= .001f) return;
            Splint(c, a, size, size * .19f, accent, Paper);
            Splint(c, a + 1.57f, size * .63f, size * .14f, accent, White);
        }

        // The seed selects shape and travel once per chip. Life is a function of the cue clock.
        void Scatter(Vector3 center, float angle, float spread, float distance, float scale,
                     int count, float p, Set ink, float rise = .48f)
        {
            if (_low || p >= .97f) return;
            for (int i = 0; i < count; i++)
            {
                int k = i * 7 + 97;
                float q = Phase(Dice(k) * .23f, .61f + .36f * Dice(k + 1), p);
                if (q <= 0 || q >= 1) continue;
                float a = angle + (Dice(k + 2) - .5f) * spread;
                float r = distance * (.28f + .81f * Dice(k + 3)) * (.28f + .72f * Ease(q));
                float size = scale * (.47f + .91f * Dice(k + 4)) * (1 - q * q);
                float h = rise * Bell(q) * (.1f + .9f * Dice(k + 5));
                var at = center + Ray(a, r, h);
                var col = (i & 3) == 0 ? Coal : (i & 3) == 1 ? ink.Body : ink.Tip;
                Splint(at, a + (q - .33f) * .7f, size * (1.8f - 1.33f * q), size * .28f, col,
                    (i & 1) == 0 ? ink.Light : col, size * (.65f - q));
            }
        }
    }
}
