using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Secondary brush marks for continuing states. The delivered field and HUD still own the boundary and duration.</summary>
    public sealed partial class InkCanvas
    {
        internal void Wing(Vector3 at, float turn, float size, float opacity, float time, int slot)
        {
            if (!Frame(at, turn, size, (uint)slot, opacity)) return;
            float flex = _reduced ? .27f : .46f + .39f * Mathf.Sin(time * 17 + slot * 2.1f);
            Moth(Vector3.zero, 0, .73f, flex, false);
        }

        internal void FieldRim(Vector3 at, float radius, float elapsed, float opacity, bool swarm)
        {
            if (!(radius > .32f && radius < 256) || !Finite(elapsed) || !Frame(at, 0, 1, swarm ? 3u : 7u, opacity)) return;
            var color = swarm ? Moss : Dusk;
            var o = Lift(.018f);
            float head = Mathf.Clamp01(elapsed) * Tau - Tau * .25f;
            float inside = Mathf.Max(.18f, radius - .15f);
            float sweep = Mathf.Min(1.33f, 2.57f / inside);
            if (!_reduced)
            {
                Arc(o, inside, head - sweep, sweep, .135f, Thin(color.Deep, .18f), color.Light);
                Arc(o, inside + .047f, head - sweep * .73f, sweep * .73f, .066f, color.Body, color.Tip);
            }
            // Short paired hooks sit entirely inside the measured radius.
            for (int i = 0; i < (_low ? 2 : 4); i++)
            {
                float angle = (i + .25f) * Tau * .25f + (_reduced ? 0 : head * .28f);
                float chord = Mathf.Min(.74f, 1.22f / inside);
                Arc(o, inside, angle, chord, .088f, Thin(color.Deep, .4f), color.Body, drift: -.095f);
                if (!swarm) Splint(o + Ray(angle + chord, inside - .12f), angle + chord, .102f, .065f, color.Deep, color.Echo);
            }
            Glint(o + Ray(head, radius), head, .205f, color.Light);
        }

        internal void Mantle(Vector3 at, float phase, uint seed, bool fitted = false)
        {
            if (!Frame(at, 0, 1, seed, .88f)) return;
            float breath = _reduced ? .5f : Mathf.Clamp01(phase);
            float height = .12f * breath;
            if (fitted)
            {
                // Broken shoulder and flank strokes leave the face, hands and
                // torso visible. The ground rim is drawn separately.
                for (int side = -1; side <= 1; side += 2)
                {
                    var foot = V(side * .62f, -.18f, .22f);
                    var elbow = V(side * .91f, -.08f, .49f);
                    var crest = V(side * .96f, .05f, 1.04f);
                    var tip = V(side * .78f, .12f, 1.39f + height);
                    Brush(foot, elbow, crest, tip, .095f, Sun.Deep, Sun.Body, dry: .32f);
                    Brush(foot, elbow, crest, tip, .035f, Sun.Light, Sun.Tip, .16f, .99f, dry: .32f);
                    Nib(V(side * .9f, -.06f, 1.53f), V(side * -.1f, .04f, .28f),
                        V(side * .035f, 0), Sun.Body, Sun.Tip);
                }
                return;
            }
            // Leave the middle of the shield and the figure's name clear.
            for (int side = -1; side <= 1; side += 2)
            {
                var foot = V(side * .36f, -.21f, .09f);
                var elbow = V(side * 1.14f, -.12f, .59f);
                var crest = V(side * 1.34f, .07f, 1.95f);
                var tip = V(side * .52f, .23f, 2.83f + height);
                Brush(foot, elbow, crest, tip, .17f, Sun.Deep, Sun.Body);
                Brush(foot, elbow, crest, tip, .081f, Sun.Light, Sun.Tip, .16f, .99f);
                var basePoint = V(side * .98f, -.06f, 1.18f);
                Nib(basePoint, V(side * .16f, .07f, .57f + height), V(side * .083f, 0), Jade.Deep, Jade.Light);
            }
        }
    }
}
