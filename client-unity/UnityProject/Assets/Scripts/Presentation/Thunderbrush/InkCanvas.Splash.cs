using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Broken washes, bristle tracks and flying ink. All marks are rooted
    /// at the presented gesture. No screen overlay or additional event clock.</summary>
    public sealed partial class InkCanvas
    {
        void Drop(Vector3 center, Vector3 nose, Vector3 flank, Color32 color)
        {
            // The near edge takes more pigment. Cut a notch out of the trailing side.
            var a = center - nose;
            var b = center - .41f * nose + .95f * flank;
            var c = center + .47f * nose + .64f * flank;
            var e = center - .13f * nose - flank;
            var d = center + .72f * nose - .39f * flank;
            Face(a, b, center, color);
            Face(b, c, center, color);
            Face(c, d, center, color);
            Face(d, e, center, color);
            Face(e, a, center, color);
        }

        void Splash(Vector3 center, float heading, float width, float reach, float time, Set paint, bool black, int sprays)
        {
            if (_low || time >= 1 || time < 0) return;
            float drift = Ease(time), weight = 1 - time;
            for (int i = 0; i < sprays; i++)
            {
                int k = 151 + i * 13;
                float a = heading + width * (Dice(k) - .5f);
                float r = reach * (.39f + .53f * Dice(k + 1));
                float high = .58f * Bell(time) * Dice(k + 2);
                var dir = Ray(a, r);
                var normal = Ray(a + 1.5708f);
                var root = center + dir * (.21f + .62f * drift);
                var cut = center + dir * (.94f + .37f * drift) + Lift(high);
                float lump = (.029f + .084f * Dice(k + 3)) * weight;
                var dark = black && i % 3 != 0 ? Coal : paint.Deep;
                var color = i % 3 == 0 ? paint.Tip : i % 2 == 0 ? paint.Body : paint.Light;
                Brush(root, root + dir * .36f + normal * .06f, cut - dir * .11f, cut, lump * 2.1f,
                    dark, i % 2 == 0 ? color : dark, dry: .94f, bias: -.69f, steps: 6);
                if (i % 2 == 0)
                {
                    var offset = normal * (lump * .76f);
                    Dash(root + offset, cut + dir * .086f + offset * .7f, lump * .49f, color, .72f);
                }
                for (int j = 0; j < 3; j++)
                {
                    float blot = lump * (.19f + Dice(k + 4 + j) * .57f);
                    var point = cut + dir * (Dice(k + 7 + j) * .31f) + normal * (.35f * (Dice(k + 9 + j) - .5f));
                    Drop(point, Ray(a, blot * (j == 0 ? 1.9f : .92f)), normal * blot, j == 1 ? color : dark);
                }
            }
        }

        void Crest(InkMove kind, float p)
        {
            if (_low || p >= .7f) return;
            var pigment = kind switch
            {
                InkMove.Blaze => Fire, InkMove.Swarm => Moss, InkMove.Trial => Dusk,
                InkMove.LastStand => Sun, _ => Frost
            };
            bool blaze = kind == InkMove.Blaze;
            bool wall = kind == InkMove.IceWall;
            float release = Ease(p * 7), exit = Phase(.11f, .7f, p);
            var root = Lift(.105f);
            var color = pigment.Body;
            // Let the first footfall sit in a puddle of reflected colour.
            float span = .91f + .96f * release;
            var dx = V(span * (wall ? .41f : blaze ? 1.27f : 1), 0);
            if (blaze) root -= dx * .49f;
            Dash(root - dx, root + dx, span * 2.08f, Thin(color, (1 - exit) * .37f), -1);
            if (p < .059f)
            {
                var axis = wall ? V(0, 2.14f) : V(2.19f, .36f);
                Nib(root, axis, Side(axis) * .36f, Coal, pigment.Deep);
                Nib(root, axis * .92f, Side(axis) * .135f, White, pigment.Tip);
            }
            if (wall) return;
            float angle = blaze ? Mathf.PI : kind == InkMove.Trial ? .43f : 1.34f;
            Splash(root, angle, blaze ? 1.22f : Tau, blaze ? 2.96f : 2.41f, p / .7f, pigment, false, blaze ? 10 : 13);
        }
    }
}
