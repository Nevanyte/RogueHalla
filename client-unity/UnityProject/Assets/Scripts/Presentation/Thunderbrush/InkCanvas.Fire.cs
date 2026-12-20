using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Blaze. A diving firebird unfolds backward from the delivered arrival point.</summary>
    public sealed partial class InkCanvas
    {
        // The feathers are swept back along the blink. Each pinion unrolls later than its neighbour.
        void Firebird(float p)
        {
            float open = Ease(p * 3.9f), lift = Ease(Phase(.13f, .89f, p)), wash = Fade(p, .46f);
            float cut = Phase(.42f, .95f, p);
            var trunk = V(-.77f + .48f * open, 0, .79f + 1.24f * lift);
            float flare = .55f + .45f * open;
            if (!_low)
            {
                Dash(trunk - V(2.2f, 0), trunk + V(1.8f, 0), 2.85f * wash, Thin(Fire.Body, .38f), -1);
                for (int j = 0; j < 3; j++)
                {
                    float v = j - 1, yaw = .42f * v;
                    var tip = V(-3.55f - .46f * Wave(j * .31f) - lift * .8f, yaw * 2, .32f + .95f * lift);
                    var start = trunk + V(.28f, v * .17f);
                    var a = trunk + V(-.89f, .68f + yaw, -.15f);
                    var b = tip + V(.96f, -.94f + yaw, -.66f + .37f * v);
                    Brush(start, a, b, tip, .49f - .17f * Mathf.Abs(v), Fire.Body, Thin(Fire.Deep, .6f), cut, open, .89f);
                    Brush(start, a, b, tip, .16f, Paper, Fire.Light, cut, open * .92f, .45f);
                }
            }
            for (int side = -1; side <= 1; side += 2)
            {
                float up = side == 1 ? 1.14f : .94f;
                var root = trunk + V(-.46f, side * .05f, .02f);
                float reach = up * flare;
                var wrist = trunk + V(.79f, side * 1.04f * reach, .22f);
                var shoulder = trunk + V(.48f, side * .42f * reach, .24f);
                var wind = V(-.51f * lift, 0, lift * .33f);
                var hook = trunk + V(-1.8f, side * 2.07f * reach, .53f) + wind;
                Brush(root, shoulder, wrist, hook, .94f * flare, Fire.Deep, Coal, cut, 1, .84f, .08f);
                for (int j = 0; j < (_low ? 4 : 7); j++)
                {
                    float k = j / (_low ? 3f : 6f);
                    float q = Ease(Phase(k * .067f, .21f + k * .18f, p));
                    float fly = .42f + .58f * q;
                    float inkOff = j % 2 == 0 ? -.31f : .27f;
                    var heel = root + V(.19f + k * .63f, side * (.13f + k * .55f) * reach, .02f);
                    var a = heel + V(-.11f + k * .82f, side * .74f * reach, .1f);
                    var b = trunk + V(-1.54f + k * 1.48f, side * (.55f + k * 1.74f) * reach, .16f + k * .27f);
                    var d = trunk + V((-2.58f + .98f * k + inkOff) * fly,
                        side * (.32f + k * 2.58f) * reach, .12f + .51f * k + Wave(k + p) * .16f) + wind;
                    float size = (.47f + .11f * k) * flare * (_low ? 1.38f : 1);
                    float from = Mathf.Min(.96f, cut * (1.4f - k * .59f));
                    Brush(heel, a, b, d, size * 1.24f, Fire.Deep, j % 3 == 0 ? Coal : Fire.Body, from, 1, .92f, -.19f);
                    Brush(heel, a, b, d, size, Fire.Light, Fire.Body, from, .97f, .58f, -.44f);
                    Brush(heel, a, b + Lift(.02f), d, size * .51f, Fire.Tip, Fire.Light, from, .86f, .53f);
                    if (!_low && j % 2 == 0)
                    {
                        Brush(heel, a, b, d, .064f, Paper, Fire.Tip, from, .72f, .28f);
                        var split = V(.1f, side * .2f, .03f);
                        Brush(heel, a + split, b + split, d + split * 1.35f, .075f, Fire.Tip, Fire.Body, from + .26f, 1, .89f);
                    }
                }
                Brush(root, shoulder, wrist, hook, .43f, Paper, Fire.Light, cut, 1, .48f);
                Brush(root, shoulder, wrist, hook, .12f, White, Fire.Tip, cut, .89f, .15f);
            }

            // A hooked beak, a white cheek and long free crest distinguish the bird from a radial explosion.
            var head = trunk + V(1.27f, .03f, .42f + .29f * open);
            var bill = head + V(.45f, -.05f, -.12f);
            Brush(trunk - V(1.55f, 0), trunk + V(.1f, -.6f), trunk + V(.25f, .24f, .44f), bill, .88f, Fire.Body, Fire.Deep, cut, 1, bias: .24f);
            Brush(trunk - V(1.47f, 0), trunk + V(.18f, -.48f), trunk + V(.16f, .2f, .42f), bill, .63f, Fire.Light, Fire.Tip, cut);
            Brush(trunk - V(.87f, 0), trunk, head, bill, .29f, Fire.Light, White, cut);
            Face(head + V(-.17f, .18f), bill, bill + V(-.07f, -.12f), Fire.Deep);
            Face(head + V(-.18f, .17f), bill, head + V(.12f, -.03f), Paper);
            for (int i = 0; i < 3; i++)
            {
                var to = head + V(-1.36f - i * .38f, .3f + i * .16f, .64f - .24f * i);
                Brush(head, head + V(-.4f, .63f), to - V(-.2f, .38f), to, .21f, Fire.Tip, Fire.Body, cut);
            }
            Nib(head, V(.24f, .02f), V(0, .075f), Coal, Fire.Deep);
            Glint(head + Lift(.017f), .1f, .082f, Fire.Tip);
            Scatter(trunk, Mathf.PI, 3.65f, 3.71f, .15f, 33, p, Fire, .99f);
            if (!_low && p < .22f) Glint(bill, .1f, .86f * Fade(p / .22f, 0), Fire.Light);
        }

        /// <summary>Travel stays on the delivered segment. Height changes only the lifted paint.</summary>
        public void Blink(Vector3 a, Vector3 b, float phase, uint seed)
        {
            if (_reduced || !(phase >= 0 && phase < .76f)) return;
            var line = b - a;
            float v = _spatial ? line.z : line.y / .78f;
            float length = Mathf.Sqrt(line.x * line.x + v * v);
            if (length < .12f || length > 160 || !Frame(a, Mathf.Atan2(v, line.x), 1, seed, Fade(phase, .12f))) return;
            float cut = Phase(.09f, .76f, phase);
            for (int i = 0; i < (_low ? 1 : 3); i++)
            {
                float side = i == 0 ? 0 : i == 1 ? -.32f : .34f;
                Vector3 o = V(0, 0, .37f), tip = V(length, 0, .6f);
                var p1 = V(length * .28f, side + .33f, .92f);
                var p2 = V(length * .71f, side - .42f, .12f);
                Brush(o, p1, p2, tip, i == 0 ? .48f : .12f, Fire.Deep, Fire.Body, cut, 1, .9f);
                Brush(o, p1, p2, tip, i == 0 ? .22f : .06f, Fire.Light, Paper, cut, 1, .44f);
            }
        }
    }
}
