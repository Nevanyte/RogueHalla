using Roguehalla.Net;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>One support-tested impression per existing contact. Only the visible surface reacts.</summary>
    internal sealed partial class SurfaceStrokeBatch
    {
        // A positive lifetime is a grain or droplet. A negative one is a spring.
        // Convex support contains the full swept segment, including the spring's overshoot.
        void Motion(int i, Vector2 travel, float z, float seconds)
        {
            if (AtmosphereQuality.ReducedMotion) return;
            ref var v = ref scratch[i];
            var q = new Vector2(v.Shape.x, v.Shape.y);
            float overshoot = seconds < 0 ? 1.18f : 1f;
            if (!support.Contains((q + travel * overshoot) * Mathf.Max(clock.w, endScale)))
            {
                // A stem can still lift vertically at the edge. Loose grains stay on this bank.
                travel = Vector2.zero;
            }
            v.Motion = new Vector4(travel.x, travel.y, z, seconds);
        }

        void Sole(Vector2 axis, Vector2 cross, Color32 ink, float wet = 0)
        {
            // Two washes, one at the heel and one under the ball of the foot.
            // The outside shoulder and arch trade places on the other shoe.
            color = ink;
            int prev = -1;
            void Band(float along, float lateral, float halfWidth, float alpha)
            {
                Row(axis * along + cross * lateral, cross, halfWidth, .011f,
                    alpha, .95f + wet * .18f, ref prev);
            }
            Band(-.361f, .036f, .075f, .38f);
            Band(-.287f, .032f, .121f, .98f);
            Band(-.146f, .048f, .087f, .84f);
            prev = -1;
            Band(-.095f, .065f, .055f, .46f);
            Band(.004f, .047f, .083f, .64f);
            Band(.122f, -.012f, .151f, 1f);
            Band(.221f, -.043f, .163f, 1f);
            Band(.312f, -.071f, .116f, .86f);
            Band(.365f, -.086f, .038f, .38f);
        }

        void Lip(Vector2 axis, Vector2 cross, float at, float side, float width, Color32 edge, bool heavy)
        {
            color = edge;
            int start = nv, previous = -1;
            for (int i = 0; i < 4; i++)
            {
                float bias = Salt(centre, side > 0);
                float t = i / 3f, a = (t - .5f) * (1.18f + .73f * bias) + bias - .46f;
                var normal = (axis * Mathf.Cos(a) + cross * Mathf.Sin(a)) * side;
                var q = axis * at + normal * .172f - cross * (side * .055f);
                Row(q, normal, width * (.004f + Taper(t) * .046f), .033f * width, .096f + Taper(t) * .75f,
                    .97f - .16f * t, ref previous);
            }
            // A thick wet bank slumps towards the impression, sand retains a pale lip.
            if (heavy)
                for (int k = start; k < nv; k++) Motion(k, axis * (-.059f * side), -.001f, -2.6f);
        }

        void Scatter(Vector2 axis, Vector2 cross, float turn, float size, float apex, Color32 lit, Color32 shade)
        {
            if (AtmosphereQuality.ReducedMotion) return;
            for (int i = 0; i < 6; i++)
            {
                float f = Mathf.Repeat(turn + i * .618034f, 1);
                float hand = (i & 1) == 0 ? 1 : -1;
                var line = cross * hand;
                var q = line * (.093f + .057f * f) + axis * (.25f - .091f * i);
                var drift = line * (.091f + .24f * f) - axis * (.335f - .046f * i);
                float rise = apex * (.43f + .64f * f);
                float seconds = Mathf.Sqrt(8f * rise / 9.81f);
                float r = .027f + .033f * f;
                color = i % 3 == 2 ? shade : lit;
                int a = Point(q - axis * r, .008f, .81f, .64f);
                int b = Point(q + line * r, .010f, .88f, .92f);
                int c = Point(q + axis * r * .48f, .030f * size, 1f, 1f);
                Motion(a, drift, rise, seconds);
                Motion(b, drift, rise, seconds);
                Motion(c, drift, rise, seconds);
                Tri(a, b, c);
            }
        }

        // A few broad clay flakes or dry grains, kicked opposite the displayed
        // root travel. One existing scatter allocation, bounded by Press's
        // support radius. The boot axis and travel can differ on a backstep.
        void Loose(Vector2 axis, Vector2 cross, Vector2 travel, float wash, float size,
            bool mud, Color32 lit, Color32 shade, bool fines = true)
        {
            if (AtmosphereQuality.ReducedMotion) return;
            float drive = Mathf.InverseLerp(.20f, 4.5f, travel.magnitude);
            Vector2 back = -travel.normalized * size;
            Vector2 side = new Vector2(-back.y, back.x);

            // All vertices in a fragment share one support decision.
            void Move(int first, int end, Vector2 drift, float rise, float seconds)
            {
                bool fits = true;
                for (int k = first; k < end; k++)
                {
                    var q = new Vector2(scratch[k].Shape.x, scratch[k].Shape.y);
                    if (!support.Contains((q + drift) * Mathf.Max(clock.w, endScale))) fits = false;
                }
                if (!fits) { drift = Vector2.zero; rise = 0; }
                for (int k = first; k < end; k++) Motion(k, drift, rise, seconds);
            }

            const int flakes = 2;
            for (int i = 0; i < flakes; i++)
            {
                float f = Mathf.Repeat(wash + .618034f * i, 1);
                float hand = (i & 1) == 0 ? 1 : -1;
                // Peel along the trailing edge of the footprint, including when
                // the wearer is moving sideways. The largest sweep fits .72 * size.
                Vector2 root = back * (.158f - .052f * i) + side * (hand * (.093f + .047f * f));
                Vector2 drift = back * (.175f + .15f * drive + .032f * f)
                    + side * (hand * (.065f + .073f * drive + .02f * f));
                float r = size * (mud ? .078f + .022f * f : .06f + .032f * f);
                float rise = size * (mud ? .037f + .028f * drive + .018f * f : .064f + .062f * drive + .017f * f);
                float seconds = Mathf.Sqrt(8 * rise / 9.81f);
                // The integer part selects clay adhesion (1) or a dry
                // skip (2). The fraction is the first flight in seconds.
                seconds += mud ? 1f : 2f;
                color = i == 1 ? (mud ? new Color32(142, 113, 66, 229) : new Color32(255, 232, 171, 235)) : shade;
                int a = Point(root - back * (r / size), .003f, .69f, .80f);
                int b = Point(root + side * (hand * r * .77f / size), .011f, .92f, 1f);
                int c = Point(root + back * (r * .84f / size), .008f, .83f, .92f);
                int d = Point(root - side * (hand * r * .58f / size), .004f, .54f, .81f);
                Tri(a,b,c); Tri(a,c,d);
                Move(a,d+1,drift,rise,seconds);
            }

            if (mud)
            {
                // A short cohesive filament pulls away from the sole and tears.
                Vector2 root = back * .18f + side * .019f;
                Vector2 drift = back * (.16f + .176f * drive) + side * .049f;
                float seconds = 1.21f + .058f * drive;
                color = new Color32(108, 89, 60, 218);
                int a = Point(root - side * .039f, .003f, .75f, .70f);
                int b = Point(root + side * .046f, .004f, .85f, .89f);
                int c = Point(root + back * .04f - side * .019f, .009f, .65f, .90f);
                int d = Point(root + back * .04f + side * .025f, .011f, .78f, 1f);
                Tri(a,b,c); Tri(c,b,d);
                Motion(a,Vector2.zero,0,seconds); Motion(b,Vector2.zero,0,seconds);
                Move(c,d+1,drift,size * .05f,seconds);
            }

            if (mud || !fines) return;
            for (int i = 0; i < 2; i++)
            {
                float f = Mathf.Repeat(wash * 1.73f + i * .47f, 1);
                float hand = i == 0 ? 1 : -1;
                Vector2 root = back * (.049f + .17f * f) + side * (hand * .115f);
                Vector2 drift = back * (.125f + .12f * drive) + side * (hand * (.12f + .114f * f));
                float r = .043f + .016f * f;
                float rise = size * (.055f + .03f * drive);
                float seconds = Mathf.Sqrt(8 * rise / 9.81f);
                color = i == 0 ? lit : shade;
                int a = Point(root - axis * r, .004f, .67f, .76f);
                int b = Point(root + cross * (hand * r), .009f, .89f, 1f);
                int c = Point(root + axis * (r * .53f), .013f, .75f, .92f);
                Tri(a,b,c);
                Move(a,c+1,drift,rise,2f + seconds);
            }
        }

        void Sedge(Vector2 axis, Vector2 cross, float wash, float size, Vector2 travel)
        {
            // Each bent blade is rooted in the pressed sole. Its tip rises and
            // recoils around the root; no grass is planted outside this contact.
            if (AtmosphereQuality.ReducedMotion) return;
            // Compress along the displayed motion, then recover to a small
            // natural lean. The root and sole remain in their original frame.
            float speed2 = travel.sqrMagnitude;
            float drive = speed2 >= .04f && !float.IsInfinity(speed2)
                ? Mathf.InverseLerp(.20f, 3.2f, Mathf.Sqrt(speed2)) : 0f;
            Vector2 heading = drive > 0 ? travel.normalized : Vector2.zero;
            float hand = axis.x * cross.y - axis.y * cross.x >= 0 ? 1f : -1f;
            Vector2 lateral = new Vector2(-heading.y, heading.x) * hand;
            // Keep blade width continuous on a backstep.
            Vector2 widthAxis = Vector2.Dot(lateral, cross) < 0 ? -lateral : lateral;
            Vector2 bladeCross = Vector2.Lerp(cross, widthAxis * size, drive);
            for (int i = 0; i < 7; i++)
            {
                float t = Mathf.Repeat(wash + i * .382f, 1);
                float sign = (i & 1) == 0 ? -1 : 1;
                float seed = Mathf.Repeat(8.44f * wash + .707f * i * i, 1);
                var root = axis * (.20f - i * .085f + .070f * seed)
                    + cross * (sign * (.069f + .141f * t));
                var originalLean = axis * (.162f + .185f * seed)
                    + cross * (sign * (.086f + .119f * t));
                var edge = bladeCross * sign;
                var lean = originalLean;
                var bend = -originalLean * (.60f + .22f * t)
                    + cross * (sign * size * .012f * seed);
                float rise = size * (.097f + .111f * seed);
                float seconds = .62f + .72f * t;
                if (drive > 0)
                {
                    // The pressed blade follows travel. Its lifted tip returns
                    // near the root with a small wind lean, not a second imprint.
                    Vector2 press = heading * (size * (.12f + .18f * seed))
                        + lateral * (sign * size * (.045f + .070f * t));
                    Vector2 rest = axis * (.035f + .045f * seed)
                        + cross * (sign * (.025f + .035f * t));
                    lean = Vector2.Lerp(originalLean, rest + press, drive);
                    bend = Vector2.Lerp(bend, -press + lateral * (sign * size * .012f * (seed - .5f)), drive);
                    float release = Mathf.Clamp01(.5f + Vector2.Dot(root, heading) / Mathf.Max(.01f, size * 1.2f));
                    seconds = Mathf.Lerp(seconds, .56f + .52f * t + .20f * release, drive);
                    rise *= 1f + .12f * drive;
                }
                color = seed > .78f ? new Color32(87, 127, 36, 213)
                    : new Color32(21, 69, 27, 199);
                int first = Point(root, .003f, .72f, .36f);
                Point(root + lean * .43f + edge * (size * .051f), .009f, .92f, .82f);
                Point(root + lean * .43f - edge * (size * .046f), .006f, .78f, .70f);
                Point(root + lean, .013f * size, .92f, 1.22f);
                // One decision for the whole blade avoids a torn tip at a bank.
                bool fits = true;
                for (int k = first; k < nv; k++)
                {
                    var q = new Vector2(scratch[k].Shape.x, scratch[k].Shape.y);
                    float influence = k == first ? 0 : k == first + 3 ? 1 : .40f;
                    if (!support.Contains(q * Mathf.Max(clock.w, endScale)) ||
                        !support.Contains((q + bend * (influence * 1.50f)) * Mathf.Max(clock.w, endScale)))
                        fits = false;
                }
                if (fits)
                {
                    // The negative duration below -3 encodes a grass spring.
                    // The ordinary negative durations still describe bank slump.
                    Motion(first, Vector2.zero, 0, -(3 + seconds));
                    Motion(first + 1, bend * .40f, rise * .42f, -(3 + seconds));
                    Motion(first + 2, bend * .40f, rise * .39f, -(3 + seconds));
                    Motion(first + 3, bend, rise, -(3 + seconds));
                }
                else
                {
                    // Still fade at the normal time when the bank blocks travel.
                    for (int k = first; k < nv; k++)
                        Motion(k, Vector2.zero, 0, -(3 + seconds));
                }
                Tri(first, first + 1, first + 2);
                Tri(first + 2, first + 1, first + 3);
            }
        }

        static float Salt(Vector2 p, bool right) =>
            Mathf.Repeat(p.x * .321f - p.y * .183f + (right ? .38f : .05f), 1);

        // A static contact can still bend grass or displace fine dust.
        bool Press(Vector2 p, Vector2 direction, float size, PrintStyle style,
            SurfaceKind surface, float at, float duration, float fade, bool right) =>
            PressMoving(p, direction, size, style, surface, at, duration, fade, right, Vector2.zero);

        bool PressMoving(Vector2 p, Vector2 direction, float size, PrintStyle style,
            SurfaceKind surface, float at, float duration, float fade, bool right, Vector2 travel)
        {
            float radius = .82f * size;
            if (!Safe(p, radius + .08f, surface)) return false;
            bool mud = style == PrintStyle.Mud, grass = style == PrintStyle.Grass;
            float wash = Salt(p, right);
            float hand = right ? 1 : -1;
            direction = (direction + new Vector2(-direction.y, direction.x) * (hand * (.04f + .11f * wash))).normalized;
            var axis = direction * size;
            var cross = new Vector2(-axis.y, axis.x) * hand;
            // Keep the bed darker than its rebounding blades or slumping rim.
            var ink = grass ? new Color32(1, 5, 3, 218) : mud ? new Color32(6, 3, 4, 239)
                : new Color32(45, 23, 11, 231);
            Begin(p, ink, at, duration, fade, 1, 1);
            Sole(axis, cross, ink);
            if (grass) Sedge(axis, cross, wash, size, travel);
            else
            {
                var gleam = mud ? new Color32(121, 135, 79, 193) : new Color32(255, 215, 120, 195);
                Lip(axis, cross, .188f, 1, size, gleam, mud);
                Lip(axis, cross, -.207f, -1, size * (.48f + wash * .17f),
                    mud ? new Color32(105, 74, 29, 179) : new Color32(103, 60, 31, 151), mud);
                var shade = mud ? new Color32(68, 43, 39, 207) : new Color32(176, 82, 30, 232);
                float speed2 = travel.sqrMagnitude;
                if (!float.IsNaN(speed2) && !float.IsInfinity(speed2) && speed2 >= .04f)
                    Loose(axis, cross, travel, wash, size, mud, gleam, shade);
                else
                    Scatter(axis, cross, wash, size, size * (mud ? .073f : .105f), gleam, shade);
            }
            return Commit(radius);
        }

        // The front crest peels away from the toe. A shorter return slips
        // from under the heel. Both ride on the original footfall's slot.
        void ReleaseRim(Vector2 axis, Vector2 cross, float wash, float size,
            bool toe, bool bog, Color32 foam)
        {
            color = foam;
            int previous = -1, spans = toe ? 4 : 3;
            float side = toe ? 1 : -1;
            float reach = (toe ? .305f : .183f) * (bog ? .61f : 1f);
            float delay = (toe ? .81f : .68f) * (bog ? 1.53f : 1f);
            Vector2 pivot = axis * (toe ? .112f : -.161f) - cross * (.053f * side);
            for (int i = 0; i <= spans; i++)
            {
                float t = (float)i / spans;
                float a = (t - .5f) * ((toe ? 2.3f : 1.75f) + .44f * wash) + .6f * wash - .22f;
                float body = Taper(t);
                var normal = (axis * Mathf.Cos(a) + cross * Mathf.Sin(a)) * side;
                Vector2 q = pivot + normal * ((toe ? .185f : .152f) + .021f * wash);
                int first = nv;
                float width = (toe ? .085f : .061f) * (.13f + .87f * body);
                Row(q, normal, width, .008f * size, .23f + .77f * body, .92f + .19f * t, ref previous);
                if (AtmosphereQuality.ReducedMotion) continue;
                var shift = normal * (reach * (.68f + .25f * body + .11f * wash));
                float rise = (bog ? .044f : .086f) * size * (.3f + .7f * body);
                // Use one shift across the row even at a clipped bank. A
                // crest where there is no room only lifts, then settles.
                for (int k = first; k < nv; k++)
                {
                    var v = scratch[k].Shape;
                    if (!support.Contains(new Vector2(v.x, v.y) + shift)) shift = Vector2.zero;
                }
                // Durations below -5 encode the advancing front in the
                // existing motion channel. There is no secondary emitter.
                for (int k = first; k < nv; k++)
                    scratch[k].Motion = new Vector4(shift.x, shift.y, k == first + 1 ? rise : .21f * rise, -5f - delay);
            }
        }

        bool Pool(Vector2 p, Vector2 direction, bool right, SurfaceKind surface, float extent, float at, WaterSpec spec)
        {
            bool bog = surface == SurfaceKind.Bog;
            float size = extent / (bog ? 1.4f : .9f);
            float radius = size * .82f;
            if (!Safe(p, radius + .08f, surface)) return false;
            float wash = Salt(p, right);
            var axis = direction * size;
            var cross = new Vector2(-axis.y, axis.x) * (right ? 1 : -1);
            var dark = bog ? new Color32(1, 8, 4, 226) : new Color32(1, 9, 25, 210);
            var foam = bog ? new Color32(118, 170, 39, 232) : new Color32(185, 247, 254, 251);
            float settle = Mathf.Max(spec.Life, bog ? 1.49f : 1.04f);
            Begin(p, dark, at, settle, settle * .71f, 1, 1);
            // Keep the impression on the bed as the rims travel. 27 sole
            // vertices, 27 crest vertices and 18 flying droplets fit one slot.
            Sole(axis, cross, dark, 1);
            ReleaseRim(axis, cross, wash, size, true, bog, foam);
            ReleaseRim(axis, cross, 1 - wash, size, false, bog, foam);
            Scatter(axis, cross, wash, size, size * (bog ? .111f : .207f), foam,
                bog ? new Color32(55, 104, 17, 200) : new Color32(65, 169, 203, 224));
            return Commit(radius);
        }
    }
}
