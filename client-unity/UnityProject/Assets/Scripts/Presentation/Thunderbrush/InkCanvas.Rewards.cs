using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Personal reward emblems use their own colours and contours. A receipt is not a damage event.</summary>
    public sealed partial class InkCanvas
    {
        void Hammer(Vector3 c, float t, float cut)
        {
            float a = 1.98f - 2.24f * t;
            var end = c + Ray(a, .53f, 1 - t);
            var grip = c - Ray(a, .62f);
            var side = Ray(a + 1.57f, .48f, .15f);
            var bevel = Ray(a, .24f);
            Dash(grip, end, .24f, Coal);
            Dash(grip, end, .132f, Sun.Light);
            Panel(end - side - bevel, end - side + bevel, end + side + bevel, end + side - bevel, Steel.Deep, Fire.Body);
            Panel(end - side, end - side + bevel, end + side + bevel, end + side, Sun.Body, Sun.Tip);
            Nib(end, bevel * 1.4f, side * .65f, Coal, Steel.Body);
            Nib(end, bevel * .87f, side * .39f, Sun.Body, Paper);
            Arc(c, .81f, a + 2.15f, -2.16f, .34f * (1 - cut), Thin(Coal, .09f), Fire.Light);
            for (int i = -2; i <= 2; i++)
                Splint(c + V(.87f + .42f * cut, .32f * i), .27f * i, .23f * t, .079f, Steel.Deep, Steel.Light);
        }

        void Exchange(Vector3 c, float spin, float s, bool trade)
        {
            float angle = trade ? .56f : spin;
            for (int i = 0; i < 2; i++)
            {
                var col = i == 0 ? Sun : Jade;
                if (trade)
                {
                    var tip = c + V(.36f * (i * 2 - 1), .21f, (.62f + .24f * i) * s);
                    var end = tip - V(0, .47f, .95f * s);
                    Dash(end, tip, .29f, col.Deep);
                    Dash(end, tip, .16f, col.Light);
                    Nib(tip, V(0, .17f, .27f), V(.28f, 0), col.Body, col.Tip);
                }
                else
                {
                    float a = angle + i * Mathf.PI;
                    Arc(c, .74f * s, a - 2.64f, 2.64f, .33f, col.Deep, col.Body);
                    Arc(c, .74f * s, a - 2.51f, 2.51f, .15f, col.Light, col.Tip);
                    Nib(c + Ray(a, .74f * s), Ray(a + 1.57f, .29f), Ray(a, .24f), col.Body, col.Tip);
                }
            }
            if (!trade) Glint(c, spin, .25f, Dusk.Light);
        }

        void Fangs(Vector3 c, float s, bool hunt)
        {
            var color = hunt ? Moss : Fire;
            for (int j = -1; j <= 1; j += 2)
            {
                var ear = c + V(j * .72f, .42f, .42f) * s;
                var jaw = c + V(j * .21f, -.41f, -.22f) * s;
                var cheek = c + V(j * .65f, -.13f, -.08f) * s;
                Face(ear, c, cheek, color.Deep);
                Face(jaw, c, cheek, color.Body);
                Nib(c + V(.31f * j, .086f), V(.25f * j, .087f), V(0, .112f), color.Light, color.Tip);
                Nib(jaw, V(.13f * j, -.27f, -.21f), V(.125f, 0), color.Light, Paper);
                if (hunt) Bow(cheek, ear + V(.17f * j, .13f), V(.28f * j, .01f), .117f, color.Body, color.Light);
                else Bow(cheek, ear + V(.41f * j, -.31f), V(.37f * j, -.31f), .26f, color.Body, color.Echo);
            }
        }

        void Crown(Vector3 c, float s)
        {
            for (int i = -1; i <= 1; i++)
            {
                var tip = c + V(.57f * i, .142f, i == 0 ? .71f : .4f) * s;
                Face(tip, c + V(.35f * i - .21f, -.13f), c + V(.35f * i + .21f, -.13f), Sun.Body);
                Face(tip, c + V(.35f * i - .142f, 0), c + V(.35f * i + .142f, 0), Sun.Tip);
                Glint(tip, .18f, .158f, Sun.Light);
            }
            Nib(c, V(.81f, 0), V(0, .22f), Sun.Deep, Sun.Light);
            Nib(c, V(0, .21f), V(.14f, 0), Dusk.Echo, Paper);
        }

        void Scales(Vector3 c, float s, float pulse)
        {
            var pivot = c + Lift(.64f * s);
            var bar = V(.76f * s, .05f, .36f * pulse);
            Dash(c - Lift(.44f), pivot, .16f, Sun.Body);
            Dash(pivot - bar, pivot + bar, .159f, Sun.Light);
            for (int j = -1; j <= 1; j += 2)
            {
                var peg = pivot + bar * j;
                var pan = peg - Lift(.87f * s);
                var side = V(.34f, 0);
                Dash(peg, pan + side, .052f, Sun.Tip);
                Dash(peg, pan - side, .052f, Sun.Tip);
                Face(pan + side, pan - side, pan - Lift(.27f), j < 0 ? Dusk.Echo : Jade.Light);
            }
            Glint(pivot, .11f, .29f, Paper);
        }

        void Steam(Vector3 c, float s, float pulse)
        {
            var rim = V(.64f * s, 0);
            var foot = c - V(0, .28f, .37f);
            Panel(foot - rim * .26f, foot + rim * .26f, c + rim, c - rim, Steel.Deep, Fire.Body);
            Seal(c, .57f * s, .21f, .127f, Sun.Body, Sun.Tip, -.41f);
            for (int j = -1; j <= 1; j++)
            {
                var a = c + V(.28f * j, 0, .12f);
                var tip = a + V(pulse * .19f, .16f, s * (j == 0 ? .97f : .64f));
                Brush(a, a + V(.36f, .13f), tip - V(.39f, 0), tip, .127f, Sun.Light, Paper, standing: true);
            }
        }

        void Mantle(Vector3 c, float s, float cut)
        {
            for (int j = -1; j <= 1; j += 2)
            {
                var shoulder = c + V(j * .31f, .17f, .48f) * s;
                var tip = c + V(j * .91f, -.41f, -.35f) * s;
                var collar = V(j * .26f, 0);
                Face(shoulder, tip, c - Lift(.51f * s), Fire.Deep);
                Bow(shoulder, tip, collar, .4f, Fire.Body, Steel.Body, cut);
                Bow(c, shoulder, V(j * .17f, -.11f), .34f, Sun.Body, White);
                Dash(shoulder, tip, .064f, Sun.Light);
            }
            Glint(c, .21f, .21f, Sun.Light);
        }

        void Helmet(Vector3 c, float s)
        {
            for (int j = -1; j <= 1; j += 2)
            {
                var side = c + V(.41f * j, 0);
                var top = c + V(0, .29f, .46f) * s;
                var horn = top + V(.92f * j, -.02f, .17f) * s;
                Face(top, c, side, Steel.Deep);
                Face(c, side, side - Lift(.57f), Steel.Body);
                Bow(side, horn, V(.36f * j, -.17f), .33f, Frost.Body, Paper);
                Dash(c, side + Lift(.19f), .124f, Sun.Light);
            }
            Nib(c, V(0, .42f, .26f), V(.15f, 0), Sun.Body, Sun.Tip);
        }

        void Parcel(Vector3 c)
        {
            var top = c + V(.19f, .16f, .31f);
            var side = V(.45f, 0);
            var baseAt = c - V(0, .18f, .24f);
            Panel(baseAt - side, baseAt + side, top + side, top - side, Dusk.Deep, Dusk.Body);
            Dash(baseAt, top, .127f, Sun.Light);
            Dash(c - side, c + side, .146f, Sun.Body);
            Glint(c, 0, .182f, Sun.Tip);
        }

        void Bounty(Vector3 c, float s)
        {
            Seal(c, .46f * s, -.35f, .174f, Steel.Deep, Fire.Body);
            Splint(c, .78f, .47f, .068f, Coal, Sun.Tip);
            Splint(c, -.78f, .47f, .068f, Coal, Sun.Tip);
        }
    }
}
