using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Swarm. A sickle-winged moth dissolves into a loose spiral of smaller ones.</summary>
    public sealed partial class InkCanvas
    {
        void Moth(Vector3 c, float turn, float size, float fold, bool large, float shed = 0)
        {
            Vector3 axis = Ray(turn, size);
            Vector3 across = Ray(turn + 1.5708f, size);
            Vector3 up = Lift(size);
            for (int j = -1; j <= 1; j += 2)
            {
                var wing = across * (j * (1 - .53f * fold)) + up * (.83f * fold);
                var tip = c + axis * .69f + wing * 1.16f;
                var wrist = c + wing * .89f + axis * .29f;
                var nick = c + wing * .79f - axis * .084f;
                var heel = c + wing * .48f - axis * .54f;
                var tail = c + wing * .55f - axis * 1.08f;
                if (!large)
                {
                    Face(c - axis * .14f, c + wing, tip, Moss.Deep);
                    Face(c, c + wing * .84f, tip, Moss.Tip);
                    Face(c, tail, nick, Moss.Body);
                    Face(c, heel, nick, Moss.Light);
                    continue;
                }
                float clip = shed * .73f;
                var first = c + axis * .17f;
                var mid = c + wing * .84f + axis * .48f;
                Face(first, tip, nick, Thin(Coal, 1 - shed));
                Face(c, first, nick, Thin(Moss.Deep, 1 - shed));
                Face(c, nick, heel, Thin(Moss.Body, 1 - shed));
                Brush(c, c + axis * .45f, mid, tip, .42f * size, Moss.Body, Moss.Deep, clip, 1, .77f, .26f);
                Brush(c, c + axis * .42f, mid, tip, .27f * size, Moss.Tip, Moss.Light, clip, .98f, .61f, .24f);
                Brush(c, c + axis * .38f, wrist, tip, .082f * size, Paper, Moss.Tip, clip, .95f, .28f);
                for (int k = 0; k < 5; k++)
                {
                    float t = k * .25f;
                    var end = Vector3.Lerp(wrist, heel, t) + wing * (.16f + (k % 2 == 1 ? .11f : 0));
                    var bend = -axis * (.22f - .21f * t) + wing * .04f;
                    Bow(c, end, bend, .245f * size, Moss.Deep, k % 2 == 0 ? Moss.Body : Moss.Deep, clip);
                    Bow(c, end, bend, .117f * size, Moss.Light, k % 2 == 0 ? Moss.Tip : Moss.Light, clip, .94f);
                }
                var eye = c + wing * .63f + axis * .11f + Lift(.057f);
                // Two off-axis lozenges read as eye spots even at the match camera.
                float w = 1 - shed;
                Nib(eye, axis * (.27f * w), wing * (.195f * w), Moss.Deep, Coal);
                Nib(eye, axis * (.17f * w), wing * (.114f * w), Moss.Echo, Ink(0xff71d2));
                Nib(eye + axis * .028f, axis * (.101f * w), wing * (.051f * w), Coal, Paper);
                var longTip = tail - axis * (.17f + .57f * shed) + wing * .25f;
                Brush(nick, heel + wing * .08f, tail - wing * .26f, longTip, .237f * size, Moss.Deep, Moss.Body, clip);
                Brush(nick, heel + wing * .12f, tail - wing * .23f, longTip, .10f * size, Moss.Light, Moss.Tip, clip);
                Bow(first, c + axis * .68f + wing * .31f, wing * -.11f, .032f * size, Moss.Deep, Moss.Tip, clip);
            }
            Nib(c, axis * .54f, across * .094f, Moss.Deep, Coal);
            Nib(c + axis * .15f, axis * .27f, across * .052f, Moss.Light, Moss.Tip);
        }

        void Bloom(float p)
        {
            float outburst = Ease(p * 3.86f), vanish = Phase(.45f, .92f, p);
            float rise = Ease(p), wind = Wave(p * 1.23f);
            float phase = .86f + 2.25f * rise;
            var root = Lift(.1f);
            for (int k = 0; k < 3; k++)
            {
                float angle = phase + k * Tau / 3;
                float r = .36f + outburst * (1.25f + k * .122f);
                Arc(root, r, angle, 1.78f, .41f, Thin(Moss.Body, .12f), Moss.Deep, .35f, .44f, .89f);
                Arc(root, r, angle, 1.72f, .21f, Thin(Moss.Echo, .34f), Moss.Light, .43f, .42f);
                Arc(root, r, angle + .31f, 1.58f, .062f, Moss.Light, Moss.Tip, .51f, .43f);
            }
            var center = V(-.51f + rise * .31f, .22f, .87f + rise * 2.21f);
            Moth(center, .63f - .71f * rise, (.46f + 1.11f * outburst) * (1 - vanish * .61f),
                 Mathf.Clamp01(.3f - .21f * wind + vanish * .48f), true, vanish);
            for (int j = 0; j < (_low ? 4 : 12); j++)
            {
                float t = Phase(Dice(j + 4) * .41f, 1, p);
                float a = j * 2.4f + 2.2f * Ease(t);
                float r = (.75f + Dice(j + 21) * 2.14f) * Ease(t * 1.47f);
                float f = Wave(t * 2 + .22f * j);
                if (t > .02f) Moth(Ray(a, r, .25f + Bell(t) * (.24f + 1.26f * Dice(j + 31))), a + 1.01f,
                    (.078f + .14f * Dice(j + 11)) * Bell(t), .5f + .45f * f, false);
            }
            Scatter(root, .3f, Tau, 2.86f, .074f, 27, p, Moss, 1.24f);
        }
    }
}
