using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Six release gestures and two observed projectile profiles. These drawings never register contact.</summary>
    public sealed partial class InkCanvas
    {
        void Release(InkMove move, float p, Set col)
        {
            var o = Lift(.92f);
            float write = .18f + .82f * Ease(p * 1.87f), thin = Ease(Phase(.22f, 1, p));
            float lift = .35f * (1 - p);
            switch (move)
            {
                case InkMove.Sword:
                {
                    // A high cut with a second, finer hair breaking off just past the shoulder.
                    float a = 1.63f - 2.89f * thin;
                    float sweep = -2.89f * (write - thin);
                    Arc(o, 1.13f, a, sweep, .49f, Thin(Coal, .55f), col.Deep, -.63f, .31f, .92f);
                    Arc(o, 1.19f, a, sweep, .31f, col.Body, col.Light, -.61f, .31f);
                    Arc(o, 1.24f, a, sweep, .127f, col.Tip, White, -.57f, .31f, .32f);
                    Arc(o, 1.43f, a + .18f, sweep * .92f, .049f, col.Light, Paper, -.61f, .25f);
                    if (!_low)
                    {
                        Arc(o, .94f, a + .17f, sweep * .75f, .12f, Thin(col.Body, .05f), col.Echo, -.54f, .28f);
                        Arc(o, 1.64f, a, sweep * .58f, .066f, Thin(col.Body, .17f), col.Body, -.61f, .21f);
                    }
                    break;
                }
                case InkMove.Axe:
                {
                    float a = -1.86f + 3.57f * thin;
                    float sweep = 3.57f * (write - thin);
                    var hinge = Lift(.25f + lift);
                    Arc(hinge, .91f, a, sweep, .83f, col.Body, Coal, .51f, .76f, .86f);
                    Arc(hinge, 1.12f, a, sweep, .51f, col.Deep, col.Body, .48f, .63f, .78f);
                    Arc(hinge, 1.23f, a, sweep, .29f, col.Light, col.Tip, .5f, .62f, .62f);
                    Arc(hinge, 1.27f, a, sweep, .08f, White, col.Tip, .47f, .64f, .23f);
                    for (int i = 0; i < 4; i++)
                    {
                        float f = i * .19f * sweep;
                        var tail = hinge + Ray(a + f, .95f + .21f * i, i * .08f);
                        var point = hinge + Ray(a + f + sweep * .19f, 1.49f + .15f * i, i * .13f);
                        Dash(tail, point, .11f, i % 2 == 1 ? col.Body : col.Tip);
                    }
                    break;
                }
                case InkMove.Fists:
                {
                    float lead = Ease(p * 3);
                    var fist = V(.48f + .73f * lead, -.18f + .17f * p, .89f);
                    for (int j = -1; j <= 1; j++)
                    {
                        var start = V(-.14f, -.58f + .29f * j, .64f + .11f * j);
                        var tip = fist + V(.19f - Mathf.Abs(j) * .23f, j * .15f);
                        Bow(start, tip, V(.22f, -.23f), .18f, col.Deep, col.Light, thin);
                        Bow(start, tip, V(.21f, -.23f), .054f, col.Light, Paper, thin);
                    }
                    Arc(fist, .21f + .24f * p, -1.87f, 3.96f, .11f * (1 - thin), Coal, col.Tip, tilt: .38f);
                    break;
                }
                case InkMove.Shield:
                {
                    // The shield presents a convex shoulder with two counter-moving tipped rails.
                    for (int i = 0; i < 3; i++)
                    {
                        float x = .12f + write * .69f - .21f * i;
                        float span = 1.33f - i * .19f;
                        Vector3 a = V(x, -span, .44f), b = V(x, span, 1.12f);
                        var bend = V(.94f - .11f * i, -.044f, .11f);
                        Bow(a, b, bend, .44f - .1f * i, col.Deep, col.Body, thin * .8f, .4f + .6f * write);
                        Bow(a, b, bend, .21f - .055f * i, col.Light, i == 1 ? col.Echo : Paper, thin * .8f, .4f + .6f * write);
                    }
                    break;
                }
                case InkMove.Bow:
                {
                    var center = V(.66f, 0, 1.09f);
                    for (int i = -1; i <= 1; i += 2)
                    {
                        var end = center + V(-.29f, i * (.5f + .46f * write), .39f * i);
                        Bow(center, end, V(.24f + lift, -.04f * i), .156f, col.Deep, col.Light, thin);
                        Bow(center, end, V(.26f + lift, -.04f * i), .068f, col.Tip, Paper, thin);
                        Dash(center - V(.67f, 0), end, .039f, Thin(col.Tip, 1 - thin));
                    }
                    Dash(center - V(.78f, 0), center + V(.56f * write, 0), .109f, Thin(Paper, 1 - thin));
                    break;
                }
                case InkMove.Wand:
                {
                    var c = V(.59f + write * .38f, 0, 1.12f);
                    for (int i = 0; i < 3; i++)
                    {
                        float a = i * Tau / 3 + 2.67f * write;
                        Arc(c, .76f, a, 2.91f, .21f, Thin(col.Body, .05f), col.Light, -.03f, -.59f);
                        Arc(c, .77f, a, 2.61f, .062f, col.Echo, Paper, .07f, -.61f);
                    }
                    Nib(c, V(.31f, 0), V(0, .18f), col.Body, col.Tip);
                    break;
                }
            }
        }

        // The pointed end is exactly the delivered position. The wake only extends backwards.
        void Flight(bool arrow, float p, Set c)
        {
            float t = _reduced ? 0 : Wave(p);
            var o = Vector3.zero;
            if (arrow)
            {
                var tail = V(-.78f, 0);
                Dash(tail - V(.69f, 0), o, .148f, Thin(c.Deep, .84f));
                Dash(tail - V(.55f, 0), o, .074f, c.Tip);
                Face(o, V(-.32f, .17f), V(-.32f, -.17f), Coal);
                Face(o, V(-.31f, .12f), V(-.19f, 0), White);
                Face(o, V(-.31f, -.12f), V(-.19f, 0), c.Light);
                for (int j = -1; j <= 1; j += 2)
                    Face(tail + V(.28f, 0), tail, tail + V(-.11f, .13f * j), j > 0 ? c.Body : Paper);
            }
            else
            {
                var eye = V(-.24f, 0);
                for (int j = -1; j <= 1; j += 2)
                {
                    var a = V(-1.42f, .11f * t);
                    var b = V(-.71f, -.27f * j);
                    var d = V(-.42f, .49f * j);
                    Brush(a, b, d, o, .31f, Thin(c.Deep, .16f), c.Body);
                    Brush(a, b, d, o, .12f, c.Echo, c.Tip);
                }
                Nib(eye, V(.24f, 0), V(0, .178f), c.Light, White);
            }
        }
    }
}
