using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Trial. A pair of torn veils closes on a garnet blade, leaving the condemned fighter in the opening.</summary>
    public sealed partial class InkCanvas
    {
        void Chain(Vector3 a, Vector3 b, Vector3 sag, float size, int links, float rotate, Color32 edge)
        {
            for (int j = 0; j < links; j++)
            {
                float t = (j + .5f) / links;
                var c = Vector3.Lerp(a, b, t) + sag * Bell(t);
                var f = ((b - a) + sag * (4 - 8 * t)) / links;
                var n = Side(f);
                float turn = rotate + (j % 2 == 0 ? 0 : 1.57f);
                var cross = size * (Mathf.Cos(turn) * n + Lift(Mathf.Sin(turn)));
                var end = c + f * .66f;
                var start = c - f * .66f;
                if (_low || (j & 1) != 0)
                {
                    Dash(start, end, size * 1.14f, Coal);
                    Dash(start, end, size * .56f, edge);
                }
                else
                {
                    for (int sign = -1; sign <= 1; sign += 2)
                    {
                        var bend = sign * cross;
                        Bow(start, end, bend, size * 1.04f, Coal, Dusk.Deep);
                        Bow(start, end, bend, size * .49f, Dusk.Body, edge);
                    }
                }
            }
        }

        void Verdict(float p)
        {
            float t = Ease(Phase(.02f, .39f, p)), torn = Phase(.48f, .96f, p);
            var ground = Lift(.085f);
            var stand = V(.06f, .58f, 1.31f - t * 1.19f + torn * .63f);
            var crown = stand + V(0, .14f, 2.47f);
            var sky = V(0, .64f, 2.28f + .37f * t);
            float s = .36f + t * .64f;
            Seal(sky, s * .87f, .2f + t, .38f, Dusk.Deep, Dusk.Body, .85f);
            Seal(sky, s * .92f, .4f + t, .117f, Dusk.Light, Dusk.Echo, .85f);
            for (int sign = -1; sign <= 1; sign += 2)
            {
                // The two ragged curtains lift away from the actor in opposite directions.
                var root = sky + V(.17f * sign, .04f, .38f);
                for (int j = 0; j < (_low ? 3 : 6); j++)
                {
                    float k = j / (_low ? 2f : 5f);
                    float outwards = (.92f + 1.45f * k) * sign * s;
                    var tip = V(outwards * 1.15f, -1.13f + k * 1.29f, .18f + k * 1.4f + .4f * Dice(j + 15));
                    var a = root + V(sign * (.91f + .71f * k), -.12f, .2f + k * 1.03f);
                    var b = tip + V(-.81f * k * sign, .46f, .7f - .61f * k);
                    float w = (.53f - k * .17f) * (_low ? 1.38f : 1);
                    Brush(root, a, b, tip, w * 1.4f, Coal, Dusk.Deep, torn, 1, .96f, -.04f, 17, true);
                    Brush(root, a, b, tip, w * .9f, Dusk.Body, Dusk.Deep, torn, 1, .65f, .12f, 17, true);
                    Brush(root, a, b, tip, w * .23f, Dusk.Light, j % 3 == 0 ? Dusk.Echo : Dusk.Body, torn, .96f, .52f, .18f, 17, true);
                }
                var peg = V(sign * (1.07f + 1.18f * t), -.68f, .1f);
                var fist = sky + V(sign * (.58f + .44f * t), -.27f, -.53f);
                Chain(peg, fist, V(-sign * .36f, -.19f, -.54f + .38f * t), .137f, 8, p * 2.4f, Dusk.Light);
                Nib(peg, Lift(.75f), V(.17f, .09f), Coal, Dusk.Echo);
                var claw = peg + V(sign * .34f, -.34f, .17f);
                for (int j = 0; j < 3; j++)
                {
                    var nail = claw + V(sign * (.44f - .13f * j), .19f * j, .87f + j * .29f);
                    Bow(peg, nail, V(sign * (.42f + .07f * j), .21f, .11f), .185f, Dusk.Deep, Dusk.Echo, torn, 1, .77f);
                }
            }

            // Long cruciform sword, dark bevel, a narrow illuminated edge. One decisive downbeat.
            var guard = crown + Lift(.16f);
            var point = stand + Lift(.18f);
            var cross = V(.29f, .02f);
            Face(guard + cross, guard - cross, point - Lift(.12f), Coal);
            Face(guard + cross * .89f, guard, point, Dusk.Echo);
            Face(guard - cross * .71f, guard, point, Dusk.Body);
            Face(guard - cross * .22f, guard, point, Dusk.Tip);
            Nib(guard, V(.91f, 0), Lift(.16f), Dusk.Light, Dusk.Echo);
            Nib(guard, Lift(.85f), V(.13f, 0), Dusk.Deep, Dusk.Echo);
            Nib(guard, Lift(.32f), V(.26f, 0), Coal, Dusk.Deep);
            Nib(guard, Lift(.16f), V(.13f, 0), Dusk.Echo, Dusk.Tip);
            Seal(ground, .74f + 1.26f * t, -1.57f - t, .28f * Fade(p), Dusk.Deep, Dusk.Echo);
            Arc(ground, .79f + t * 1.21f, 1.87f, 3.62f, .059f, Dusk.Body, Dusk.Tip);
            Scatter(stand, .16f, Tau, 2.62f, .13f, 23, p, Dusk, 1.16f);
        }
    }
}
