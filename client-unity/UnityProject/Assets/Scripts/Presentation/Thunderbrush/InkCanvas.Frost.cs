using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Broken blue glacier facets, knifed silver edges and negative space between the floes.</summary>
    public sealed partial class InkCanvas
    {
        // A prism leans out of the ground. Its silhouette has a chipped shoulder, a split lip and a dark foot.
        void Ice(Vector3 foot, Vector3 end, float width, float roll, float v)
        {
            if (width <= .002f) return;
            var d = end - foot;
            var edge = Ray(roll, width);
            var front = Ray(roll - 1.52f, .66f * width);
            var lip = foot + d * (.69f + .14f * v);
            var high = lip + edge * .76f;
            var low = lip - edge * .91f - d * .16f;
            var crease = lip + front + edge * (v * .33f - .16f) - d * .12f;
            var waist = foot + front;
            var l = foot - edge * .65f;
            var r = foot + edge * .98f;
            Face(foot - d * .05f, high + edge * .23f, end + d * .12f, Frost.Deep);
            Face(foot + edge * .31f, low - edge * .25f, end + d * .12f, Coal);
            Panel(r, l, low, high, Frost.Body, Frost.Echo);
            Panel(l, waist, crease, low, Frost.Deep, Frost.Body);
            Panel(waist, r, high, crease, Frost.Body, Frost.Light);
            Face(end, low, high, Frost.Tip);
            Face(end, crease, low, Frost.Light);
            Face(end, high, crease, Paper);
            Face(waist, crease, crease - edge * .18f, Frost.Tip);
            Face(high, high - edge * .13f, r, Frost.Tip);
            if (!_low)
            {
                Face(foot, low + d * .061f, low - d * .16f, Frost.Echo);
                var breakAt = Vector3.Lerp(waist, crease, .43f + .24f * v);
                Nib(breakAt, edge * .8f + d * .12f, d * .034f, Frost.Light, White);
                Dash(l, low, width * .18f, Frost.Light);
            }
        }

        void Avalanche(float p, bool wall)
        {
            var o = Lift(.055f);
            float drive = Ease(p * 4.4f), sink = Phase(.43f, 1, p);
            float breakUp = Ease(sink);
            int n = wall ? 9 : 11;
            if (!wall)
            {
                for (int i = 0; i < 6; i++)
                {
                    float a = .26f + i * Tau / 6;
                    var arm = Ray(a);
                    var root = o + arm * .36f;
                    var peak = o + arm * (.82f + 1.56f * drive);
                    var elbow = o + arm * (1.06f + .49f * drive);
                    Dash(root, peak, .29f * (1 - sink), Coal);
                    Dash(root, peak, .18f * (1 - sink), Frost.Light);
                    Dash(elbow, peak, .08f, White);
                    for (int j = -1; j <= 1; j += 2)
                        Dash(elbow, elbow + Ray(a + j * .81f, drive * .58f), .115f, Frost.Tip);
                }
                Seal(o, .7f + drive * .99f, .86f - drive * .81f, .29f, Frost.Body, Frost.Light);
                Seal(o, .61f + drive * 1.14f, 1.4f - drive * .55f, .058f, Frost.Light, White);
            }
            for (int i = 0; i < n; i++)
            {
                float k = (float)i / (n - 1), jitter = Dice(i + 71);
                float delay = wall ? Mathf.Abs(k - .5f) * .21f : .14f * jitter;
                float hit = Ease(Phase(delay, delay + .22f, p));
                float height = hit * (1 - sink * sink);
                if (height <= .005f) continue;
                float angle = .22f + Tau * i / n + .22f * (jitter - .5f);
                var outwards = Ray(angle);
                var foot = wall ? V(0, (k - .5f) * 3.5f, .045f) : o + outwards * (.56f + .61f * drive);
                float r = .93f + .73f * Dice(i + 9) + (i % 3 == 0 ? .54f : 0);
                if (!wall && outwards.y < -.32f) r *= .53f;
                var peak = wall ? V(.28f * (jitter - .5f), (k - .51f) * .82f, r * 1.35f) :
                    outwards * (.44f + jitter * .69f) + Lift(r);
                foot += peak * (.18f * breakUp);
                var tip = foot + peak * height;
                Ice(foot, tip, (.22f + .1f * jitter) * Mathf.Sqrt(height), wall ? 1.57f : angle + 1.5f, jitter);
                if (!_low && i % 2 == 0)
                {
                    var chip = foot + outwards * (.24f + .34f * hit);
                    Ice(chip, chip + peak * (.51f * height) + outwards * .24f, .118f * height, angle + 1.02f, 1 - jitter);
                    Glint(tip, .15f, height * .21f * (1 - breakUp), Frost.Light);
                }
            }
            if (wall)
            {
                Brush(V(0, -1.83f, .18f), V(0, -.56f, .75f), V(0, .54f, .72f), V(0, 1.89f, .25f),
                    .19f, Frost.Light, Paper, sink, drive);
            }
            Scatter(o, 0, Tau, 2.71f, .135f, 29, p, Frost, 2.11f);
        }

        void Shards(float p)
        {
            float speed = Ease(1.21f * p);
            for (int i = 0; i < 8; i++)
            {
                float a = i * Tau / 8, len = Dice(i + 1);
                var at = Ray(a, .18f + speed * (.48f + len * .59f), .7f + Bell(p) * .49f);
                Splint(at, a - p, .32f * (1 - p), .105f, Frost.Body, i % 3 == 1 ? White : Frost.Light, len * .22f);
            }
            Scatter(Lift(.8f), 0, Tau, 1.53f, .087f, 15, p, Frost);
        }
    }
}
