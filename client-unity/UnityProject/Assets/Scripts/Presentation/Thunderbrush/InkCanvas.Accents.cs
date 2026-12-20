using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Small silhouettes carried by the weapon. A slash alone cannot trigger target ink.</summary>
    public sealed partial class InkCanvas
    {
        void Chop(Vector3 point, Set col, float w, float p, float lean)
        {
            var from = point + V(-.16f, lean, .96f);
            var to = point + V(.36f, -.21f * lean, -.09f);
            if (to.z < .01f) to.z = .01f;
            Quill(from, to, V(.24f, lean * .39f), w * .33f, col, p);
            if (_low) return;
            float fan = Ease(p * 1.83f);
            for (int i = -1; i <= 1; i += 2)
            {
                var end = to + V(.21f + fan * .23f, i * (.09f + .35f * fan), .19f);
                Bow(to, end, V(.035f, .049f * i), w * .136f, col.Body, col.Tip, p * .74f);
            }
        }

        void Claw(Vector3 point, Set col, float w, float p, float side)
        {
            for (int i = -1; i <= 1; i++)
            {
                var root = point + V(-.37f, side * (.36f - .18f * i), .21f);
                var tip = point + V(.5f + i * .13f, side * (-.19f + .074f * i), -.04f);
                var arc = V(.13f, side * .19f, -.19f);
                float size = (i == 0 ? .19f : .104f) * w;
                Bow(root, tip, arc, size, col.Deep, col.Body, p * .62f);
                Bow(root, tip, arc, size * .54f, col.Light, col.Tip, p * .66f);
            }
            if (!_low) Scatter(point, 0, 1.76f, .62f, .086f * w, 5, p, col, .18f);
        }

        void Fragments(Vector3 point, Set col, float w, float p)
        {
            int count = _low ? 3 : 6;
            for (int j = 0; j < count; j++)
            {
                float f = (j + .41f) / count;
                float a = (f - .5f) * 2.79f;
                float len = w * (.21f + .32f * Dice(j + 87));
                float push = p * (.28f + .27f * Dice(j + 48));
                var start = point + Ray(a, push, .17f * Dice(j + 248));
                var end = start + Ray(a, len, len * (.76f - f));
                var mid = Vector3.Lerp(start, end, .4f);
                var side = Ray(a + 1.57f, .18f * len * Fade(p));
                Face(start, mid + side, end, col.Body);
                Face(start, mid - side, end, col.Light);
                Face(mid, mid - side * .62f, end, col.Tip);
            }
        }

        void MothWing(Vector3 point, Set col, float w, float p)
        {
            float spread = w * (.48f + .12f * Bell(p));
            foreach (int s in BothSides)
            {
                var wing = point + V(-.14f, s * spread, .41f);
                var mate = point + V(-.35f, .34f * s, -.05f);
                var bend = V(.3f, s * .045f, .12f);
                Bow(point, wing, bend, .24f * w, col.Body, col.Tip, .51f * p);
                Bow(point, mate, bend * .4f, .14f * w, col.Deep, col.Light, .37f * p);
                if (!_low) Dash(wing, point, .062f * w, col.Echo);
            }
            Glint(point, .31f, .37f * w * Fade(p), col.Tip);
        }

        static readonly int[] BothSides = { -1, 1 };

        void Buckler(Vector3 point, Set col, float w, float p, float tilt)
        {
            float f = Ease(p * 1.43f);
            var hub = point + V(.095f + f * .21f, 0);
            LiftRing(hub, .43f, .54f, tilt, .244f * w, -.82f, 5.54f, col);
            Arc(hub, .39f + f * .14f, -.91f, 1.82f, w * .23f, col.Deep, col.Body, .03f, .04f);
            Arc(hub, .43f + f * .14f, -.8f, 1.62f, w * .095f, col.Light, col.Tip, .03f, .08f);
        }

        void Portcullis(Vector3 point, Set col, float w, float p)
        {
            var boss = point + V(.24f, 0);
            float s = .41f * w * (1 - .5f * p);
            for (int j = -1; j <= 1; j++)
            {
                var axis = boss + V(-Mathf.Abs(j) * .1f, j * s);
                Dash(axis + Lift(.58f), axis - Lift(.61f), .22f * w, col.Deep);
                Dash(axis + Lift(.58f), axis - Lift(.61f), .092f * w, col.Light);
            }
            foreach (int i in BothSides)
            {
                var edge = boss + V(-.46f, i * .72f * w);
                var bend = V(.19f, .06f * i);
                Bow(edge, boss, bend, .24f * w, col.Body, col.Tip, p * .62f);
                if (!_low) Bow(edge + Lift(.32f), boss, bend, .11f * w, col.Echo, Paper, p * .72f);
            }
        }
    }
}
