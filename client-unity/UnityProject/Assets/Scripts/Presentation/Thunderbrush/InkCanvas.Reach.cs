using Roguehalla.Net.Ui;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Carry the brush along the supplied melee direction. The stroke has no target or impact.</summary>
    public sealed partial class InkCanvas
    {
        void FinishStroke(int first, in PaintedPose pose, WeaponShape shape, Set col, float w, float phase)
        {
            // The body can face away from the camera or carry a very short tool.
            // Start on its projected ink and terminate inside the observed sector.
            // Work in ground units only after the socket and existing ink are fitted.
            float reach = shape.Reach * ArenaView.Scale;
            float s = _dx.y / ArenaView.GroundSquash, c = _dx.x;
            float radius = reach * .927f;
            float best = float.MaxValue;
            float anchor = .61f * reach;
            Vector3 join = Vector3.zero;
            // Sample the interiors of the actual brush faces. Do not attach to
            // an isolated pigment point at the rim or a flattened boundary triangle.
            for (int i = _i - 3; i >= 0 && _indices[i] >= first; i -= 3)
            {
                Vector3 u = _position[_indices[i]], v = _position[_indices[i + 1]], z = _position[_indices[i + 2]];
                Vector3 edge = v - u, tail = z - u;
                float area = Mathf.Abs(edge.x * tail.y - edge.y * tail.x);
                if (area < .00004f) continue;
                var q = u - _origin + (edge + tail) / 3;
                float y = q.y / ArenaView.GroundSquash - pose.Chest;
                float head = q.x * c + y * s, side = y * c - q.x * s;
                float distance = (anchor - head) * (anchor - head) + side * side * .54f;
                distance += .20f * (1 - Mathf.Clamp01(area * 70));
                if (distance < best)
                {
                    best = distance;
                    join = V(head, side);
                }
            }

            int from = _n;
            Vector3 offset = V(pose.Chest * s, pose.Chest * c);
            Vector3 a = join + offset;
            Vector3 b = V(radius, 0) + offset;
            float length = Vector3.Distance(a, b);
            if (!(length > .025f && length < 50)) return;
            float t = Mathf.SmoothStep(0, 1, Phase(.07f, .36f, phase));
            float pressure = Mathf.Min(1, length / .6f) * w * (1 - t);
            if (pose.Trace.Body == "Varr" && pose.Weapon == InkMove.Sword)
            {
                NeedleFinish(a, b, col, pressure, t, pose.Third, pose.Index);
                LimitToGuide(from, pose.Chest, shape, b);
                return;
            }
            float sign = pose.Index == 1 ? -1 : 1;
            float lift = pose.Weapon == InkMove.Axe ? .31f : pose.Weapon == InkMove.Sword ? .185f : .085f;
            float width = pose.Weapon == InkMove.Axe ? .33f : pose.Weapon == InkMove.Shield ? .28f : .217f;
            float curve = sign * Mathf.Min(lift, .23f * length);
            var gap = b - a;
            var unit = gap / length;
            var flank = V(-unit.y, unit.x) * sign;
            var bow = V(0, curve);
            var rear = a - unit * Mathf.Min(.23f, length * .245f);
            var mid = a + gap * .27f + bow;
            var end = a + gap * .65f + bow * .28f;
            float start = t * .92f;
            // A broken outside edge and a thin, nearly white core.
            Brush(rear, mid, end, b, width * pressure, col.Deep, col.Body, start, 1, .93f, -.7f, 9);
            Brush(rear, mid, end, b, width * pressure * .57f, col.Body, col.Tip, start, 1, .54f, -.32f, 9);
            if (!_low && length > .48f)
            {
                var fibre = flank * (.16f * pressure);
                Brush(a, mid + fibre, end, b, .064f * pressure, col.Light, Paper, start, .91f, .79f, -.27f, 7);
                if (pose.Weapon == InkMove.Shield)
                {
                    // A shield drives a curved pressure front across its leading edge.
                    var edge = a + gap * (.68f + t * .17f);
                    var span = flank * Mathf.Min(.47f, length * .52f) * pressure;
                    Bow(edge - span, edge + span, unit * .22f, .128f * pressure, col.Echo, col.Light, dry: .82f);
                }
                else if (pose.Weapon == InkMove.Fists)
                {
                    Nib(mid - fibre * .93f, gap * .29f, fibre * .37f, col.Deep, col.Tip);
                }
                else
                {
                    float cut = pose.Weapon == InkMove.Axe ? 2.23f : 1.4f;
                    Brush(rear, mid + fibre * cut, end + fibre, b, .108f * pressure,
                        col.Body, col.Echo, start, .61f, .86f, -.47f, 7);
                }
                int flecks = pose.Third ? 5 : 3;
                for (int j = 0; j < flecks; j++)
                {
                    float away = (j % 2 == 0 ? -1 : 1) * (.117f + .175f * Dice(307 + j));
                    var centre = a + gap * (.25f + .23f * t + .39f * Dice(313 + j)) + flank * away;
                    var ray = unit * (.035f + .109f * Dice(322 + j)) * pressure;
                    Nib(centre, ray, flank * (.031f * pressure), col.Body, j == 1 ? col.Echo : col.Tip);
                }
            }
            // The first bristles can sit near the boundary of a narrow sector.
            // Clip this pass separately to avoid a second displacement of the weapon.
            LimitToGuide(from, pose.Chest, shape, b);
        }

        // Varr's fencing point leaves a narrow, converging pressure line.
        // The shared limiter still owns the final projected sector.
        void NeedleFinish(Vector3 a, Vector3 b, Set col, float pressure, float t, bool third, int index)
        {
            Vector3 gap = b - a;
            float length = gap.magnitude;
            Vector3 unit = gap / length, flank = V(-unit.y, unit.x);
            float sign = index == 1 ? -1f : 1f;
            var heel = a - unit * Mathf.Min(.09f, length * .10f);
            var mid = a + gap * .34f + flank * (.012f * sign);
            var end = a + gap * .73f;
            float start = t * .92f;
            float width = (third ? .145f : .118f) * pressure;
            Brush(heel, mid, end, b, width, col.Deep, col.Body, start, 1, .89f, -.65f, 9);
            Brush(heel, mid, end, b, width * .43f, col.Body, col.Tip, start, 1, .36f, -.38f, 9);
            if (_low || length < .38f) return;
            // A dry parallel nib separates briefly at the heel and rejoins the point.
            var split = flank * (.045f * sign * pressure);
            Brush(a + split, mid + split, end + split * .27f, b, .034f * pressure,
                col.Echo, Paper, start, .86f, .84f, -.48f, 7);
            if (third)
            {
                var chip = a + gap * .22f - split * 1.7f;
                Nib(chip, unit * (.075f * pressure), flank * (.018f * pressure), col.Deep, col.Tip);
            }
        }
    }
}
