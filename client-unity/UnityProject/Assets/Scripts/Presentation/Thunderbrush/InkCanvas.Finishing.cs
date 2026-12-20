using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Strong contact on a visible 3D figure. Leave the centre to its inverted silhouette.</summary>
    public sealed partial class InkCanvas
    {
        void FinishingImpact(float phase, int palette)
        {
            float cut = .044f / MoveBook.Seconds(InkMove.Critical);
            if (phase < cut)
            {
                SilhouetteKey();
                return;
            }

            float t = Phase(cut, 1, phase);
            float run = Ease(t);
            float pressure = 1 - t * .93f;
            var col = Faction(palette);
            var c = Vector3.zero;
            float reach = .73f + .58f * run;
            float tilt = .13f + .15f * Dice(112);

            // Two separated arcs lead the eye out from the struck body. Each
            // palette opens into a different shape on the next drawing.
            float span = palette == 4 ? 2.61f : palette == 1 ? 1.17f : 1.63f;
            for (int k = 0; k < 2; k++)
            {
                float angle = tilt + k * Mathf.PI + t * .63f;
                float r = reach + .08f * k;
                float w = pressure * (k == 0 ? .38f : .25f);
                Arc(c, r, angle, span, w, col.Deep, col.Body, drift: .24f, dry: .86f);
                Arc(c, r + .051f, angle + .09f, span * .9f, w * .59f,
                    k == 0 ? col.Light : col.Echo, col.Tip, drift: .22f, dry: .67f);
                if (!_low)
                    Arc(c, r - .052f, angle + .46f, span * .53f, .055f * pressure,
                        col.Tip, Paper, drift: .16f, dry: .92f);
            }

            switch (palette)
            {
                case 0: FlamePlumes(col, tilt, reach, pressure); break;
                case 1: GarnetCuts(col, reach, pressure); break;
                case 2: VenomSpray(col, tilt, reach, pressure); break;
                case 3: IceSplinters(col, tilt, reach, pressure); break;
                case 4: SunFlare(col, tilt, reach, pressure); break;
                default: Splash(c, tilt, 3.15f, 1.89f, t, col, false, 6); break;
            }
            if (_low) return;
            Scatter(c, tilt, 5.8f, 2.01f, .11f, 13, t, col, .51f);
        }

        // A held dry arc and a split slash leaving the body, both on the
        // direction of the receipt. The figure itself supplies the white flash.
        void SilhouetteKey()
        {
            float bend = .11f + .17f * Dice(221);
            for (int k = 0; k < 2; k++)
            {
                float a = bend + k * Mathf.PI;
                float r = k == 0 ? .71f : .79f;
                float w = k == 0 ? .31f : .19f;
                Arc(Vector3.zero, r, a, 1.59f, w, Coal, Coal, drift: .18f, dry: .94f);
                Arc(Vector3.zero, r, a + .17f, 1.31f, w * .54f, Paper, White, drift: .16f, dry: .85f);
                var h = Ray(a, .55f);
                var u = Ray(a + .07f, k == 0 ? 2.13f : 1.48f);
                var side = Ray(a + 1.57f);
                Bow(h, u, -side * .14f, w, Coal, Coal, dry: .88f);
                Bow(h, u, -side * .13f, w * .47f, White, Paper, dry: .74f);
                if (_low) continue;
                Dash(h + side * .19f, u + side * .015f, .052f, Coal, .93f);
                for (int n = 0; n < 3; n++)
                {
                    float s = a + .51f + n * .72f;
                    float d = .87f + .59f * Dice(33 + 5 * k + n);
                    Splint(Ray(s, d), s - .23f, .21f, .073f, Coal, Paper);
                }
            }
        }

        void FlamePlumes(Set col, float tilt, float r, float w)
        {
            // Lay the broad roots along the hot arcs and comb the flame back
            // against the impact. Two unequal banks lift to a crooked point.
            for (int bank = 0; bank < 2; bank++)
            {
                float a = tilt + bank * Mathf.PI;
                float sweep = bank == 0 ? 1 : -.85f;
                var root = Ray(a + .27f, r + .03f);
                var mid = Ray(a + .96f, r + .13f);
                var end = Ray(a + 1.58f, r + .27f);
                var gust = V(.82f, sweep * .39f, .56f) * w;
                var fork = Ray(a + .14f, .47f * w);
                var tip = mid + gust * (bank == 0 ? 1.91f : 1.39f);
                var elbow = end + gust * .37f;
                var curl = mid + gust * 1.49f - fork;
                Brush(root, elbow, curl, tip, .63f * w, col.Deep, col.Body, dry: .89f, steps: 14);
                Brush(root, elbow, curl + fork * .26f, tip, .45f * w, col.Body, col.Light, dry: .69f);
                Brush(root, elbow, curl + fork * .44f, tip, .19f * w, col.Tip, Paper, .08f, .85f, .71f);
                var whip = root + gust + fork * 1.48f;
                Brush(mid, root + gust * .33f, whip - gust * .68f, whip,
                    .31f * w, col.Body, col.Light, dry: .78f, steps: 10);
                if (_low) continue;
                Brush(mid, root + gust * .48f, whip - gust * .59f, whip,
                    .087f * w, col.Light, col.Tip, dry: .89f, steps: 9);
                Brush(end - fork, elbow - fork, tip - gust * .62f, tip - fork * .37f,
                    .18f * w, col.Body, col.Light, dry: .84f, steps: 8);
                Splint(whip + gust * .22f, .54f, .13f * w, .076f * w, col.Body, col.Tip);
                Dash(tip + gust * .06f, tip + gust * .37f, .056f * w, col.Tip);
            }
        }

        void GarnetCuts(Set col, float r, float w)
        {
            for (int k = 0; k < (_low ? 2 : 4); k++)
            {
                float a = (k < 2 ? .17f : -.57f) + (k % 2) * Mathf.PI;
                var axis = Ray(a);
                var side = Ray(a + 1.57f);
                var h = axis * (r - .24f);
                var p = h + axis * ((k == 0 ? 2.03f : 1.13f) * w);
                Nib((h + p) * .5f, (p - h) * .5f, side * (.17f * w), col.Deep, col.Body);
                Dash(h, p, .13f * w, k < 2 ? col.Tip : col.Echo);
                var split = side * (.22f * w);
                Bow(h + split, p, -split * .23f, .082f * w, col.Echo, col.Tip, dry: .91f);
                if (!_low)
                    Splint(h + side * .4f + axis * .32f, a + .73f, .17f * w, .14f * w, col.Deep, col.Echo);
            }
        }

        void VenomSpray(Set col, float tilt, float r, float w)
        {
            // Pool the paint on the hooks and let the droplets detach along
            // the tangent. Keep the inner space open around the silhouette.
            for (int i = 0; i < 2; i++)
            {
                float a = tilt + i * Mathf.PI;
                float d = r + i * .09f;
                float weight = (i == 0 ? 1f : .71f) * w;
                var root = Ray(a + .81f, d + .12f);
                var knot = Ray(a + 1.37f, d + .24f);
                var tip = knot + Ray(a + .53f, 1.31f * weight);
                var curl = root + Ray(a + .12f, 1.23f * weight);
                Brush(knot, root, curl, tip, .52f * weight, col.Body, col.Light, dry: .81f, bias: .23f);
                Brush(knot, root, curl, tip, .24f * weight, col.Light, col.Tip, dry: .93f);
                for (int j = 0; j < (_low ? 3 : 8); j++)
                {
                    int k = i * 27 + j * 3;
                    float spread = a - .61f + 2.34f * Dice(97 + k);
                    var n = Ray(spread);
                    var side = Ray(spread + 1.57f);
                    float wet = (j == 0 ? .19f : .042f + .085f * Dice(98 + k)) * weight;
                    var p = j == 0 ? tip : n * (d + .39f + (.22f + .95f * Dice(99 + k)) * (1.3f - .58f * w));
                    Drop(p, n * (1.84f * wet), side * (1.31f * wet), col.Deep);
                    Drop(p, n * (1.48f * wet), side * wet, j == 2 ? col.Echo : col.Light);
                    if (!_low && j < 4)
                    {
                        Drop(p + side * (.26f * wet), n * (.84f * wet), side * (.49f * wet), col.Tip);
                        Dash(p - n * (wet * 4), p, wet * .54f, col.Light);
                    }
                }
            }
        }

        void IceSplinters(Set col, float tilt, float r, float w)
        {
            for (int i = 0; i < (_low ? 5 : 11); i++)
            {
                float a = tilt + 2.39f * i + .12f * Dice(4 + i);
                float h = (i == 0 ? 1.73f : .73f + Dice(64 + i) * .62f) * w;
                var p = Ray(a, r - .17f);
                var spine = Ray(a - .13f, h, .21f * h);
                var side = Ray(a + 1.57f, h * .169f);
                var q = p + spine;
                var left = p + spine * .24f + side;
                var right = p + spine * .4f - side * .6f;
                Face(p, left, q, col.Deep);
                Face(p, q, right, col.Body);
                Face(left, p + spine * .41f, q, col.Light);
                Face(right, p + spine * .32f, q, col.Echo);
                Dash(p, q, h * .055f, col.Tip);
                if (!_low) Dash(q + spine * .07f, q + spine * .21f, .068f * w, Paper);
            }
        }

        void SunFlare(Set col, float tilt, float r, float w)
        {
            for (int i = 0; i < (_low ? 6 : 12); i++)
            {
                float a = tilt + i * (_low ? Tau / 6 : Tau / 12);
                float length = (i % 3 == 0 ? .83f : .39f) * w;
                var axis = Ray(a);
                var start = axis * (r + .11f);
                var tip = start + axis * length;
                var side = Ray(a + 1.57f, .104f * w);
                Nib(start + axis * (length * .49f), axis * (length * .49f), side,
                    i % 2 == 0 ? col.Body : col.Echo, col.Light);
                Dash(start, tip, .059f * w, col.Tip);
                if (!_low && i % 3 == 0)
                    Glint(tip + axis * .17f, a, .21f * w, col.Echo);
            }
        }
    }
}
