using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Last Stand. A corolla of folded gold leaves opens under an ascending sun.</summary>
    public sealed partial class InkCanvas
    {
        void Lotus(Vector3 origin, float turn, float size, float f, int petals, Set pigment)
        {
            for (int i = 0; i < petals; i++)
            {
                float a = turn + Tau * i / petals;
                float h = (i & 1) == 1 ? .76f : 1;
                Vector3 axis = Ray(a, size), side = Ray(a + 1.57f, .28f * size);
                var heel = origin + axis * .29f;
                var mid = origin + axis * (.56f + .18f * f) * h + Lift((.11f + .19f * (1 - f)) * size);
                var tip = origin + axis * ((.73f + f * .43f) * h) + Lift(size * h * (.91f - .63f * f));
                var crease = mid + Lift(.091f * size);
                Vector3 l = mid + side * h, r = mid - side * h;
                var edge = (i & 1) == 1 ? pigment.Body : pigment.Light;
                Panel(heel, l, tip, r, Thin(pigment.Deep, .81f), pigment.Body);
                Face(heel, l, crease, edge);
                Face(heel, crease, r, pigment.Body);
                Face(tip, l, crease, pigment.Tip);
                Face(tip, crease, r, pigment.Light);
                Face(heel, crease, mid + side * .37f, pigment.Echo);
                Face(tip, mid - side * .21f, crease, White);
                if (!_low)
                {
                    Brush(heel, l, l, tip, .055f * size, pigment.Body, Paper);
                    Brush(heel, r, r, tip, .045f * size, pigment.Deep, pigment.Tip);
                }
            }
        }

        void Halo(Vector3 c, float size, float turn, int n, Set col, float tilt)
        {
            Seal(c, size, turn, size * .24f, col.Body, col.Light, tilt);
            Seal(c, size * 1.04f, turn - .4f, size * .069f, col.Tip, Paper, tilt);
            Seal(c, size * .74f, turn + .84f, size * .078f, col.Echo, col.Tip, tilt);
            for (int i = 0; i < n; i++)
            {
                float a = turn + Tau * i / n;
                var axis = V(Mathf.Cos(a), (1 - tilt * .77f) * Mathf.Sin(a), tilt * Mathf.Sin(a));
                var across = V(-Mathf.Sin(a), (1 - tilt * .77f) * Mathf.Cos(a), tilt * Mathf.Cos(a));
                float len = i % 4 == 0 ? .66f : i % 2 == 0 ? .32f : .16f;
                var at = c + axis * (size * 1.26f);
                Nib(at, axis * (size * len), across * (.125f * size), col.Deep, col.Body);
                Nib(at, axis * (size * len * .86f), across * (.077f * size), col.Light, Paper);
            }
        }

        void Sanctuary(float p)
        {
            float up = Ease(p * 2.6f), open = Ease(Phase(.04f, .49f, p));
            float fall = Phase(.56f, .99f, p);
            float size = .78f + .91f * open;
            var bowl = Lift(.089f);
            var sun = V(0, .36f, 1.09f + 1.65f * up + fall * .83f);
            for (int j = -2; j <= 2; j++)
            {
                var bottom = V(j * .35f, .41f, .19f);
                var tip = bottom + Lift(3.08f + Dice(j + 4) * 1.03f + .54f * up);
                var d = tip - bottom;
                Brush(bottom, bottom + d * .34f, tip - d * .28f, tip, j == 0 ? 1.86f : .45f,
                    Thin(Sun.Light, .59f), Thin(Paper, .08f), fall, .42f + .58f * up, -1, .08f, 8, true);
                if (!_low)
                    Brush(bottom, bottom + d * .34f, tip - d * .28f, tip, .035f,
                        Thin(Sun.Light, .51f), Thin(Paper, .04f), fall, .42f + .58f * up, .45f, 0, 6, true);
            }
            Seal(bowl, size * 1.26f, .34f + open * .46f, .205f, Sun.Deep, Sun.Light);
            Seal(bowl, size * 1.31f, -.47f - open, .082f, Sun.Echo, Sun.Tip);
            Lotus(bowl, -.32f + up * .52f, size * (1 - .36f * fall), open, 12, Sun);
            Halo(sun, .53f + .42f * up, 1.07f + .52f * up, 16, Sun, .89f);
            Glint(sun, .17f, (.25f + .19f * Wave(p * .73f)), Sun.Tip);
            for (int j = -1; j <= 1; j += 2)
            {
                var a = V(j * .51f, -.46f);
                var b = V(j * 2.83f, -.34f, .13f);
                var c = V(j * 2.14f, .5f, 2.28f);
                var d = sun + V(.78f * j, .05f, .06f);
                Brush(a, b, c, d, .42f, Sun.Body, Sun.Echo, fall, up, .72f, -.3f, 17, true);
                Brush(a, b, c, d, .14f, Sun.Tip, Paper, fall, up, .52f, -.35f, 17, true);
            }
            Scatter(bowl, 0, Tau, 2.45f, .118f, 27, p, Sun, 2.84f);
        }
    }
}
