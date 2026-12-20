using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Short, tapered strokes taken along the authored grip path in the actor's own frame.</summary>
    public sealed partial class InkCanvas
    {
        const int Bristles = 18;
        readonly Vector3[] _sweep = new Vector3[Bristles + 1];
        readonly Vector3[] _across = new Vector3[Bristles + 1];

        Vector3 Across(Vector3 t)
        {
            // A vertical chop needs a visible pressure axis even when viewed edge on.
            if (!_spatial)
            {
                float lift = t.z * _dz.y / ArenaView.GroundSquash;
                t.x += lift * _dx.y / ArenaView.GroundSquash;
                t.y += lift * _dx.x;
            }
            return Side(t);
        }

        void SweepPath(in PaintedPose pose, Set col, float width, float age, float history = 5.2f)
        {
            int count = _low ? 7 : Bristles;
            float press = 1 - .65f * Ease(Phase(.39f, 1, age));
            float end = Mathf.Clamp(pose.Frame, pose.Trace.Mark, pose.Trace.Mark + 4.7f);
            float start = Mathf.Max(0, pose.Trace.Mark - history + age * age * (history + 1.7f));
            start = Mathf.Min(start, end - .5f);
            // Average over a few neighbouring poses. A one-frame exposure can legitimately
            // cover most of the swing. Connecting those few samples directly makes sharp elbows.
            // Keep the leading edge at the weapon and bow the belly of the paint to the outside.
            Vector3 root = .64f * pose.At(start) + .36f * pose.At(Mathf.Lerp(start, end, .18f));
            Vector3 tip = pose.At(end);
            Vector3 span = tip - root;
            float extent = Mathf.Min(1.5f, span.magnitude);
            var mid = (pose.At(Mathf.Lerp(start, end, .34f)) + pose.At(Mathf.Lerp(start, end, .63f))) * .5f;
            var bend = Vector3.ClampMagnitude(mid - (root + tip) * .5f, .21f * extent);
            float curve = pose.Weapon == InkMove.Wand ? .07f : .28f;
            if (pose.Trace.Body == "Varr" || pose.Trace.Body == "Inquisitor") curve *= .36f;
            bend += V(curve * extent, 0, .077f * extent);
            var b = root + span * .27f + bend * .89f;
            var c = tip - span * .28f + bend * 1.34f;
            for (int j = 0; j <= count; j++)
            {
                float t = j / (float)count, u = 1 - t;
                _sweep[j] = root * (u * u * u) + b * (3 * u * u * t) + c * (3 * u * t * t) + tip * (t * t * t);
            }
            for (int j = 0; j <= count; j++)
            {
                var offset = Across(_sweep[Mathf.Min(count, j + 1)] - _sweep[Mathf.Max(0, j - 1)]);
                if (j > 0 && Vector3.Dot(_across[j - 1], offset) < 0) offset = -offset;
                _across[j] = offset;
            }

            float w = width * press * Mathf.Clamp(.69f + .29f * extent, .71f, 1.14f);
            if (!_low) Drag(count, w, 2.73f, .09f, Thin(col.Body, .17f), Thin(col.Light, .64f), -1f);
            Drag(count, w, 1.15f, 0, Thin(Coal, .78f), col.Deep, .92f);
            Drag(count, w, .84f, -.025f, col.Body, col.Light, .63f);
            Drag(count, w, .36f, -.17f, col.Light, col.Tip, .55f);
            Drag(count, w, .12f, -.22f, col.Tip, White, .23f);
            if (_low) return;
            Drag(count, w, .127f, .58f, col.Body, col.Echo, .91f, 1, count - 2);
            Drag(count, w, .17f, -.39f, Thin(col.Echo, .46f), col.Tip, .97f, 7, count);
            Drag(count, w, .052f, -.68f, col.Echo, col.Tip, .64f, 4, count);
        }

        void Drag(int count, float size, float breadth, float lift, Color32 a, Color32 b, float dry,
            int start = 0, int end = -1)
        {
            if (end < 0) end = count;
            if (!Reserve(2 * (end - start + 1), 6 * (end - start))) return;
            for (int i = start; i <= end; i++)
            {
                float t = (i - start) / (float)(end - start);
                float swell = Mathf.Sqrt(Bell(t)) * (.52f + .64f * t);
                float tooth = (Dice(i + start * 31) - .5f) * dry;
                float breadthHere = size * breadth * swell * .5f;
                if (dry < 0) tooth = 0;
                var centre = _sweep[i] + _across[i] * (lift * size * (.39f + .69f * swell + .33f * (1 - t)));
                var colour = Color32.Lerp(a, b, Ease(t * .82f));
                if (i > start) Link();
                Vertex(centre + _across[i] * (breadthHere * (1 + tooth * .5f)), colour, t, 1, dry);
                Vertex(centre - _across[i] * (breadthHere * (1 - tooth * .29f)), colour, t, -1, dry);
            }
        }

        // Thrust, thrust accents and a small release at a ranged weapon. No extra projectile.
        void Quill(Vector3 tail, Vector3 point, Vector3 bend, float w, Set col, float p)
        {
            float start = Ease(Phase(.28f, 1, p)) * .84f;
            float end = .74f + .26f * Ease(2.2f * p);
            Bow(tail, point, bend, w * 1.35f, Thin(Coal, .65f), col.Deep, start, end, .89f);
            Bow(tail, point, bend, w, col.Body, col.Light, start, end);
            Bow(tail, point, bend, w * .42f, col.Light, col.Tip, start, end, .43f);
            if (!_low) Bow(tail, point, bend, w * .11f, col.Tip, White, start, end, .23f);
        }

        void CutAir(Vector3 grip, float w, Set col, float p, float length, float curve = 0)
        {
            var start = grip - V(.31f, 0);
            var end = grip + V(length * (.76f + .24f * Ease(p * 2)), 0);
            if (!_low) Bow(start, end, V(0, curve), w * .7f, Thin(col.Body, .24f), Thin(col.Tip, .41f), p * .46f, dry: -1);
            Quill(start, end, V(0, curve), w * .31f, col, p);
            if (!_low)
            {
                Bow(grip + V(-.2f, -.17f), end + V(-length * .3f, -.07f), V(0, curve - .086f),
                    w * .062f, col.Echo, col.Tip, p, dry: .79f);
                Scatter(grip, 0, 1.36f, length * .77f, .053f * w, 4, p, col, .08f);
            }
        }

        void LiftRing(Vector3 point, float rx, float ry, float slope, float w, float start, float length, Set col)
        {
            // A split luminous rim on the shield or bow plane, with a clean gap at one end.
            int n = _low ? 8 : 16;
            if (!Reserve(4 * (n + 1), 12 * n)) return;
            for (int layer = 0; layer < 2; layer++)
            for (int i = 0; i <= n; i++)
            {
                float k = i / (float)n;
                float t = start + length * k;
                float s = Mathf.Sin(t), c = Mathf.Cos(t);
                var dir = V(s * slope, c * rx, s * ry);
                var mid = point + dir;
                var side = Across(V(c * slope, -s * rx, c * ry));
                float r = (layer == 0 ? .53f : .21f) * w * Mathf.Sqrt(Bell(k));
                var paint = layer == 0 ? Color32.Lerp(col.Deep, col.Body, k) : Color32.Lerp(col.Light, col.Tip, k);
                if (i > 0) Link();
                Vertex(mid + side * r, paint, k, 1, .77f);
                Vertex(mid - side * r, paint, k, -1, .65f);
            }
        }

        void SplitIce(Vector3 at, Set col, float w)
        {
            var a = at + V(-.13f, .16f, .65f);
            var b = at + V(.04f, -.09f, .12f);
            var c = at + V(.12f, .12f, .04f);
            var d = at + V(.19f, -.18f, -.51f);
            for (int j = 0; j < 2; j++)
            {
                float width = w * (j == 0 ? .13f : .064f);
                var paint = j == 0 ? col.Body : Paper;
                Dash(a, b, width, paint);
                Dash(b, c, width, paint);
                Dash(c, d, width, paint);
                if (!_low) Dash(b, at + V(.13f, -.31f, -.17f), width * .67f, paint);
            }
        }
    }
}
