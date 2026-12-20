using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Growth, flight, protection and restoration. All geometry is drawn relative to one observed origin.</summary>
    public sealed partial class InkCanvas
    {
        void Hatch(Vector3 c, float s, float cut)
        {
            var egg = c + Lift(.39f);
            for (int i = -1; i <= 1; i += 2)
            {
                var bend = V(.59f * s * i, .21f);
                var a = egg - Lift(.48f);
                var tip = egg + Lift(.88f * s) + V(i * cut * .66f, .23f);
                Bow(a, tip, bend, .36f, Fire.Deep, Sun.Body, cut * .54f);
                Bow(a, tip, bend, .19f, Sun.Light, Paper, cut * .54f);
                for (int j = 0; j < 3; j++)
                {
                    var w = egg + V((.48f + .24f * j) * i, .11f * j, .53f + .34f * s);
                    Bow(a, w, V(i * .28f, -.31f), .18f, Fire.Body, Sun.Light);
                }
            }
            Glint(egg, .23f, s * .31f, Fire.Light);
        }

        void Smite(Vector3 c, float p, float t)
        {
            var a = c + V(.57f, .31f, 1.71f);
            var b = c + V(-.09f, 0, .68f);
            var d = c + V(.28f, 0, .81f);
            var dest = c - V(.2f, .08f, .47f);
            float w = .27f * Fade(p, .31f);
            for (int j = 0; j < 3; j++)
            {
                Color32 tone = j == 0 ? Sun.Deep : j == 1 ? Sun.Light : White;
                var side = V(w, .044f);
                Face(a, b - side, b + side, tone);
                Panel(b - side, b + side, d + side, d - side, tone, tone);
                Face(d - side, d + side, Vector3.Lerp(d, dest, t), tone);
                w *= .61f;
            }
            Halo(dest, .59f * t, -.2f, 8, Sun, .13f);
            if (!_reduced && p < .56f) Glint(dest, .19f, .51f * Bell(p / .56f), Sun.Tip);
        }

        void Shield(Vector3 c, float s, bool fort)
        {
            Set paint = fort ? Frost : Jade;
            var baseAt = c - V(0, .42f, .27f) * s;
            var top = c + V(0, .42f, .47f) * s;
            for (int j = -1; j <= 1; j += 2)
            {
                var shoulder = c + V(j * .62f, .26f, .27f) * s;
                var corner = c + V(j * .51f, -.17f, -.13f) * s;
                Panel(baseAt, corner, shoulder, top, paint.Deep, j < 0 ? paint.Body : paint.Light);
                Face(shoulder, top, c, paint.Tip);
                Face(corner, baseAt, c, paint.Body);
                Dash(shoulder, corner, .09f, Sun.Tip);
                Dash(corner, baseAt, .104f, Sun.Light);
                if (fort)
                {
                    var tooth = top + V(.27f * j, 0);
                    Nib(tooth, Lift(.34f), V(.136f, 0), Frost.Body, White);
                }
            }
            Nib(c, V(0, .24f, .27f) * s, V(.23f, 0), Sun.Body, Sun.Light);
            Nib(c, V(0, .15f, .14f) * s, V(.11f, 0), paint.Echo, White);
            if (!fort) Seal(c, s * .83f, s - .64f, .13f, paint.Body, paint.Tip, .36f);
        }

        void Seed(Vector3 c, float s, float pulse)
        {
            var stem = c + V(.089f * pulse, 0, .84f * s);
            Bow(c, stem, V(-.13f, .08f), .134f, Moss.Deep, Moss.Light);
            for (int j = -1; j <= 1; j += 2)
            {
                var end = c + V(.47f * j, .04f, .51f * s);
                Bow(c, end, V(.07f * j, -.14f), .23f, Moss.Body, Moss.Tip);
                Dash(c, end, .056f, Moss.Tip);
            }
            for (int i = 0; i < 5; i++)
            {
                float a = i * Tau / 5 + pulse * .19f;
                Nib(stem + Ray(a, .19f * s), Ray(a, .18f * s), Ray(a + 1.57f, .13f * s), Dusk.Body, Ink(0xaeacff));
            }
            Glint(stem, .2f, .19f, Sun.Tip);
            Seal(c, .44f, pulse * .17f, .094f, Moss.Body, Jade.Light);
        }

        void Lantern(Vector3 c, float s, float pulse)
        {
            var bulb = c + V(pulse * .06f, 0, .81f);
            var top = bulb + V(0, .17f, .38f);
            var foot = bulb - V(0, .09f, .37f);
            var width = V(.31f * s, 0);
            Panel(foot, bulb - width, top, bulb + width, Steel.Deep, Sun.Body);
            Panel(foot + Lift(.14f), bulb - width * .77f, top - Lift(.14f), bulb + width * .77f, Fire.Light, Sun.Tip);
            Nib(top, width * 1.56f, Lift(.24f), Steel.Deep, Steel.Body);
            Nib(foot, width, Lift(.16f), Coal, Sun.Body);
            Dash(foot, c, .08f, Fire.Body);
            Glint(bulb, .08f, .26f * s, Sun.Tip);
            Seal(c, .55f * s, pulse * .47f, .118f, Sun.Body, Sun.Tip);
        }

        void Cleanse(Vector3 c, float spin, float s, float cut)
        {
            for (int j = 0; j < 5; j++)
            {
                float a = j * Tau / 5 + spin;
                var foot = c + Ray(a, .31f, -.62f);
                var end = c + Ray(a + 1.04f, s * .68f, 1.14f * s);
                var push = Ray(a + 1.64f, .54f);
                Bow(foot, end, push, .26f, Jade.Body, Jade.Light, cut);
                Bow(foot, end, push, .084f, Jade.Light, White, cut);
                Glint(end, a, .136f, Jade.Tip);
            }
        }

        void Falcon(Vector3 c, float pulse, float spread)
        {
            for (int j = -1; j <= 1; j += 2)
            {
                var elbow = c + V(.14f, j * .48f, .27f + pulse * .21f);
                for (int i = 0; i < 4; i++)
                {
                    var end = c + V(-.61f + .11f * i, j * (.57f + i * .143f) * spread, .18f + pulse * (.22f + .11f * i));
                    Brush(c, elbow, elbow + V(-.27f, j * .17f), end, .27f, Steel.Deep, Steel.Body);
                    Brush(c, elbow, elbow + V(-.27f, j * .17f), end, .139f, Sun.Light, i % 2 == 0 ? Sun.Light : Paper);
                }
                Nib(c - V(.42f, 0), V(-.44f, .22f * j), V(0, .115f), Steel.Deep, Sun.Body);
            }
            Nib(c, V(.59f, 0), V(0, .19f), Coal, Sun.Light);
            Nib(c + V(.21f, 0), V(.29f, 0), V(0, .109f), Sun.Tip, White);
        }

        void Hourglass(Vector3 c, float p, float s)
        {
            var span = V(.43f * s, 0);
            for (int j = -1; j <= 1; j += 2)
            {
                var lip = c + V(0, .29f * j, .58f * j);
                Face(lip - span, lip + span, c, Dusk.Deep);
                Face(lip - span * .81f, lip + span * .81f, c, Dusk.Light);
                float level = j == 1 ? 1 - p : p;
                var sand = Vector3.Lerp(c, lip, level);
                Face(sand - span * level * .64f, sand + span * level * .64f, c, Sun.Tip);
                Dash(lip - span * 1.42f, lip + span * 1.42f, .159f, Sun.Light);
            }
            Seal(c, .89f * s, 1.49f, .108f, Dusk.Body, Dusk.Tip, .58f);
        }

        void Meditation(Vector3 c, float turn, float s)
        {
            Lotus(c, 0, s * .71f, .58f, 6, Jade);
            Seal(c + Lift(.47f), .47f, turn, .09f, Dusk.Body, Jade.Tip, .76f);
            Glint(c + Lift(.49f), .17f, .21f, Sun.Tip);
        }

        void Wind(Vector3 c, float s, float cut)
        {
            for (int j = -1; j <= 1; j++)
            {
                var mouth = c + V(.46f - Mathf.Abs(j) * .23f, .36f * j, .19f * j);
                var tail = mouth - V(1.41f * s, .5f * j);
                Bow(tail, mouth, V(.11f, -.19f), .21f, Jade.Deep, Jade.Light, cut);
                Bow(tail, mouth, V(.11f, -.19f), .08f, Jade.Light, White, cut);
                Arc(mouth + V(0, .22f), .22f, -1.57f, 5, .108f, Jade.Light, Paper, drift: -.14f);
            }
        }

        void Draught(Vector3 c, float s, float p)
        {
            var neck = c + V(.22f, .31f, .31f);
            var axis = V(0, .39f, .29f) * s;
            Nib(c, axis, V(.39f * s, 0), Moss.Deep, Moss.Body);
            Nib(c, axis * .79f, V(.29f * s, 0), Jade.Body, Moss.Tip);
            Dash(c, neck, .23f, Jade.Tip);
            Dash(neck - V(.17f, 0), neck + V(.14f, 0), .117f, Sun.Body);
            Glint(c, 0, .32f, White);
            Scatter(neck, 1.53f, 1.98f, .74f, .06f, 9, p, Jade, .34f);
        }
    }
}
