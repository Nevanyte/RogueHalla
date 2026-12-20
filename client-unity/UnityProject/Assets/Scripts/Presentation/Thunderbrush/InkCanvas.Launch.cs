using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Short strokes join visible ranged equipment to the published launch line. Only the native bolt has a head.</summary>
    public sealed partial class InkCanvas
    {
        internal void Wake(bool arrow, Vector3 at, float angle, float phase, int pigment, uint seed)
        {
            if (!(phase >= 0 && phase < 1) || !Frame(at, angle, 1, seed)) return;
            var paint = Faction(pigment);
            if (!arrow)
            {
                OrbWake(paint, phase);
                return;
            }
            // All six arrow shafts end at -.294. A small overlap keeps a fast shot legible
            // at gameplay size.
            float t = _reduced ? 0 : Wave(phase);
            var nock = V(-.245f, 0);
            var root = V(_reduced ? -.84f : -1.46f, 0);
            const float radius = .105f;
            var bend = V(.05f, 0);
            Bow(root, nock, bend, radius * 1.5f, Thin(paint.Deep, .07f), paint.Deep, dry: .58f);
            Bow(root + V(.09f, 0), nock, bend, radius * .79f, paint.Body, paint.Light, dry: .52f);
            if (!_reduced)
                Bow(root + V(.31f, 0), nock, bend, radius * .35f, paint.Light, paint.Tip, dry: .29f);
            if (_low) return;
            for (int side = -1; side <= 1; side += 2)
            {
                float width = .074f * side;
                var dry = root + V(side < 0 ? -.23f : .16f, width * (.65f + .23f * t));
                var flick = V(.17f, width * (1.19f + .34f * t));
                var curl = nock - V(.043f, -.14f * width);
                // Separate hairs catch light at different points along the same sweep.
                var belly = root + V(.48f, width * (side < 0 ? 1.36f : .72f));
                Brush(dry, belly, curl - flick, curl, radius * .49f,
                    Thin(paint.Echo, .17f), paint.Body, side < 0 ? .12f : 0, .95f, dry: .97f);
                Brush(dry, belly, curl - flick, curl, radius * .18f,
                    paint.Light, paint.Tip, side < 0 ? .23f : .13f, .79f, dry: .83f);
                var split = dry + V(-.02f, width * .54f);
                Dash(split, split + V(.168f, -.08f * width), radius * .27f, Thin(paint.Light, .82f));
            }
            var feather = root + V(.05f, .11f);
            Bow(feather, nock - V(.25f, .035f), V(.04f, .045f), .037f,
                paint.Echo, paint.Tip, dry: .93f);
        }

        // A spell wake winds around the path in the same projected forward/lateral/lift
        // frame as the native missile. It never changes the delivered centre or bearing.
        static Vector3 CoilPoint(float u, float angle)
        {
            float r = .075f + .13f * Mathf.Sin(Mathf.PI * u);
            float a = angle + 5f * u;
            return V(-.23f - .98f * u, r * Mathf.Sin(a), .74f * r * Mathf.Cos(a));
        }

        static Vector3 CoilSlope(float u, float angle)
        {
            float r = .075f + .13f * Mathf.Sin(Mathf.PI * u);
            float dr = .13f * Mathf.PI * Mathf.Cos(Mathf.PI * u);
            float a = angle + 5f * u;
            return V(-.98f, dr * Mathf.Sin(a) + 5f * r * Mathf.Cos(a),
                .74f * (dr * Mathf.Cos(a) - 5f * r * Mathf.Sin(a)));
        }

        void OrbWake(Set paint, float phase)
        {
            int pieces = _reduced ? 2 : _low ? 3 : 4;
            int segments = _low ? 4 : 6;
            int wash = _low ? 5 : 10;
            // Reserve the whole wake so a full batch cannot leave half a coil.
            if (!Reserve(2 * (wash + 1) + pieces * 4 * 2 * (segments + 1),
                6 * wash + pieces * 4 * 6 * segments)) return;
            float angle = (_reduced ? .17f : phase) * Tau;
            // The broad wash stays behind the solid orb. The two unequal filaments
            // alternate above and below it, so their projection follows the shot bearing.
            Bow(V(-1.31f, 0), V(-.24f, 0), V(.01f, .025f), .17f,
                Thin(paint.Deep, .12f), paint.Deep, dry: .76f);
            for (int strand = 0; strand < 2; strand++)
            {
                float a = angle + strand * Mathf.PI;
                for (int i = 0; i < pieces; i++)
                {
                    // Overlap the tapered ends of adjacent brush sections.
                    float u = Mathf.Max(0, (i - .13f) / pieces);
                    float v = Mathf.Min(1, (i + 1.13f) / pieces);
                    float span = (v - u) / 3f;
                    var p = CoilPoint(u, a);
                    var q = CoilPoint(v, a);
                    var c = p + CoilSlope(u, a) * span;
                    var d = q - CoilSlope(v, a) * span;
                    float pressure = (strand == 0 ? 1f : .73f) * (1 - .55f * u);
                    Brush(p, c, d, q, .105f * pressure, paint.Deep, paint.Body,
                        dry: .71f, steps: 6);
                    Brush(p, c, d, q, .044f * pressure,
                        strand == 0 ? paint.Light : paint.Echo, paint.Tip,
                        dry: .82f, steps: 6);
                }
            }
        }

        // Short pigment splits at the edge of the existing missile wake.
        // A falling figure already owns its pose and any fitted ground residue.
        internal void FallFigure(Vector3 at, float phase, int pigment, uint seed)
        {
            if (!(phase >= 0 && phase < 1)) return;
            float p = _reduced ? .36f : phase;
            if (!Frame(at, 0, 1, seed, _reduced ? .65f : Fade(p, .42f))) return;
            Set paint = Faction(pigment);
            float fall = Ease(p);
            float sign = (seed & 1) == 0 ? 1 : -1;
            for (int i = 0; i < 2; i++)
            {
                float side = (i == 0 ? -1 : 1) * sign;
                var top = V(side * (.64f + i * .06f), -.06f, 1.31f - i * .25f);
                var end = V(side * (.86f + .32f * fall), .11f, .22f + i * .13f);
                var bend = V(side * .18f, 0, -.19f);
                Brush(top, top + V(side * .17f, 0, -.22f), end + bend, end,
                    .19f, Coal, paint.Body, dry: .87f, steps: 9, standing: true);
                Brush(top, top + V(side * .17f, 0, -.22f), end + bend, end,
                    .065f, paint.Body, paint.Tip, .16f, .87f, dry: .76f, steps: 8, standing: true);
                if (!_low)
                    Drop(end + V(side * .11f, .02f, -.04f), V(side * .08f, 0, -.05f),
                        V(0, .045f), paint.Light);
            }
        }

        // The shoulder, weapon and bowstring turn in 3D. The delivered shot travels on
        // the projected floor raised by the observed chest height. Bridge the small
        // separation with ink during recoil. A shot and a target are never spawned here.
        void Discharge(in PaintedPose pose, Set paint, float weight, float age)
        {
            if (_spatial || age >= .57f) return;
            float t = Mathf.Clamp01(age / .57f);
            float pressure = (1 - t * t) * weight;
            var hand = pose.Tip;
            float up = hand.z * _dz.y / ArenaView.GroundSquash - pose.Chest;
            float forward = hand.x + up * _dx.y / ArenaView.GroundSquash;
            float lateral = hand.y + up * _dx.x;
            // Follow the hand's screen projection at first. End tangent follows the
            // committed bearing, including when the shot is foreshortened.
            // The siege bow has a long wooden rail in front of its grip.
            float stock = pose.Trace.Body == "RatOgre" ? .7f : pose.Weapon == InkMove.Bow ? .22f : 0;
            float reach = Mathf.Clamp(forward + .38f + stock, .25f, 1.62f);
            var rail = V(reach, 0, pose.Chest * ArenaView.GroundSquash / _dz.y);
            var entry = hand + V(.24f + stock, -.10f * lateral);
            var exit = rail - V(.22f, 0);
            float start = .78f * t * t;
            Brush(hand, entry, exit, rail, .23f * pressure, paint.Deep, paint.Body, start, dry: .48f);
            Brush(hand, entry, exit, rail, .128f * pressure, paint.Body, paint.Light, start, dry: .53f);
            Brush(hand, entry, exit, rail, .053f * pressure, paint.Light, paint.Tip, start, dry: .29f);
            if (_low) return;
            float side = pose.Index == 1 ? -1 : 1;
            var flare = V(.06f, side * .15f);
            Brush(hand, entry + flare, exit + .44f * flare, rail,
                .048f * pressure, paint.Echo, paint.Tip, start, .91f, dry: .93f);
        }
    }
}
