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

        void Sedge(Vector2 axis, Vector2 cross, float wash, float size)
        {
            // The bent tip travels farther than the rooted edge. Two distinct
            // tapering faces keep the surviving blade legible in a tiny footprint.
            if (AtmosphereQuality.ReducedMotion) return;
            for (int i = 0; i < 7; i++)
            {
                float t = Mathf.Repeat(wash + i * .382f, 1), sign = i % 2 == 0 ? -1 : 1;
                float seed = Mathf.Repeat(8.44f * wash + .707f * i * i, 1);
                var root = axis * (.21f - i * .091f + .089f * seed) + cross * ((.06f + .12f * t) * sign);
                var sweep = cross * (sign * (.068f + .098f * seed)) + axis * (.16f + .116f * t);
                var tip = root + sweep;
                var spring = -sweep * (.26f + .31f * seed) + cross * (sign * .017f) - axis * (.029f * t);
                float reach = size * (.064f + .165f * seed), time = .54f + 1.06f * t;
                color = seed > .79f ? new Color32(87, 117, 37, 155) : new Color32(28, 77, 38, 158);
                int a = Point(root, .003f, .68f, .35f);
                int b = Point(root + sweep * .37f + axis * .032f, .014f, .94f, .76f);
                int c = Point(root + sweep * .42f - axis * .03f, .008f, .95f, .52f);
                int d = Point(tip, .025f, .79f, 1.08f);
                Motion(a, Vector2.zero, 0, -time);
                Motion(b, spring * .32f, .46f * reach, -time);
                Motion(c, spring * .36f, .40f * reach, -time);
                Motion(d, spring, reach, -time);
                Tri(a, b, c); Tri(c, b, d);
            }
        }

        static float Salt(Vector2 p, bool right) =>
            Mathf.Repeat(p.x * .321f - p.y * .183f + (right ? .38f : .05f), 1);

        bool Press(Vector2 p, Vector2 direction, float size, PrintStyle style,
            SurfaceKind surface, float at, float duration, float fade, bool right)
        {
            float radius = .82f * size;
            if (!Safe(p, radius + .08f, surface)) return false;
            bool mud = style == PrintStyle.Mud, grass = style == PrintStyle.Grass;
            float wash = Salt(p, right);
            float hand = right ? 1 : -1;
            direction = (direction + new Vector2(-direction.y, direction.x) * (hand * (.04f + .11f * wash))).normalized;
            var axis = direction * size;
            var cross = new Vector2(-axis.y, axis.x) * hand;
            var ink = grass ? new Color32(2, 5, 2, 221) : mud ? new Color32(16, 10, 10, 235)
                : new Color32(45, 23, 11, 231);
            Begin(p, ink, at, duration, fade, 1, 1);
            Sole(axis, cross, ink);
            if (grass) Sedge(axis, cross, wash, size);
            else
            {
                var gleam = mud ? new Color32(121, 135, 79, 193) : new Color32(255, 215, 120, 195);
                Lip(axis, cross, .188f, 1, size, gleam, mud);
                Lip(axis, cross, -.207f, -1, size * (.48f + wash * .17f),
                    mud ? new Color32(105, 74, 29, 179) : new Color32(103, 60, 31, 151), mud);
                Scatter(axis, cross, wash, size, size * (mud ? .073f : .105f), gleam,
                    mud ? new Color32(68, 43, 39, 207) : new Color32(176, 82, 30, 232));
            }
            return Commit(radius);
        }

        bool Pool(Vector2 p, Vector2 direction, bool right, SurfaceKind surface, float extent, float at, WaterSpec spec)
        {
            bool bog = surface == SurfaceKind.Bog;
            float size = extent / (bog ? 1.4f : .9f);
            float radius = size * .82f;
            if (!Safe(p, radius + .08f, surface)) return false;
            var axis = direction * size;
            var cross = new Vector2(-axis.y, axis.x) * (right ? 1 : -1);
            var dark = bog ? new Color32(15, 21, 12, 206) : new Color32(3, 17, 41, 211);
            var foam = bog ? new Color32(198, 207, 90, 184) : new Color32(191, 251, 238, 245);
            Begin(p, dark, at, spec.Life, spec.Life * .61f, .81f, 1.06f);
            Sole(axis, cross, dark, 1);
            Lip(axis, cross, .17f, 1, size * 1.34f, foam, false);
            Lip(axis, cross, -.23f, -1, size * .85f, foam, false);
            Scatter(axis, cross, Salt(p, right), size, size * (bog ? .101f : .181f), foam,
                bog ? new Color32(92, 133, 40, 200) : new Color32(119, 208, 212, 216));
            return Commit(radius);
        }
    }
}
