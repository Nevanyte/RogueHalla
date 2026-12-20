using Roguehalla.Net;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Adds paw, boot and claw marks to the existing surface stroke batch.</summary>
    internal sealed partial class SurfaceStrokeBatch
    {
        // The pad is fitted to the posed terminal sole. Five small connected
        // washes share the existing single stroke slot and vertex budget.
        internal bool Paw(Vector2 p, Vector2 direction, float length, float width,
            PawShape shape, PrintStyle style, SurfaceKind surface, Color32 ink,
            float at, float duration, float fade, bool right, Vector2 travel = default)
        {
            if (limit == 0 || direction.sqrMagnitude < .5f ||
                length < .045f || width < .035f || length > 2 || width > 2) return false;
            float bound = Mathf.Sqrt(length*length + width*width) * .5f;
            bool water = surface == SurfaceKind.ShallowWater || surface == SurfaceKind.Bog;
            bool move = !AtmosphereQuality.ReducedMotion && (water ? AtmosphereQuality.SurfaceRipples :
                style == PrintStyle.Sand || style == PrintStyle.Grass || style == PrintStyle.Mud);
            float speed2 = travel.sqrMagnitude;
            move &= speed2 >= .04f && !float.IsInfinity(speed2);
            float scale = Mathf.Clamp(.74f * length + .44f * width, .28f, 1.08f);
            if (move) bound = Mathf.Max(bound, .84f * scale);
            if (!Safe(p, bound + .06f, surface)) return false;
            if (style == PrintStyle.Snow) ink = new Color32(17, 35, 61, ink.a);
            Begin(p, ink, at, duration, fade, 1, 1);
            var d = direction.normalized;
            var side = new Vector2(-d.y, d.x) * (right ? 1 : -1);
            var axis = d * (length * .39f);
            var cross = side * (width * .39f);
            // Vary the edge at the planted position. The position stays fixed
            // after contact, including while the camera scrolls.
            float wash = Salt(p, right) - .5f;
            // Four tapered rows. Skew varies the broken edge of each pad.
            void Pad(float along, float lateral, float longRadius, float wideRadius, float skew)
            {
                int prev = -1;
                void Band(float t, float w, float a)
                {
                    var q = axis * (along + t * longRadius * (1 + wash * .12f)) +
                        cross * (lateral + skew * t + wash * .052f);
                    Row(q, side, cross.magnitude * wideRadius * w, .010f,
                        a, .88f + .12f * t, ref prev);
                }
                Band(-1, .20f, .29f); Band(-.47f + wash * .18f, .85f, .88f);
                Band(.27f, .95f + wash * .10f, .96f); Band(1, .27f, .35f);
            }
            void Tip(float along, float lateral, float skew)
            {
                int a = Point(axis*along + cross*(lateral-.08f), .006f, .58f, .8f);
                int b = Point(axis*(along+.10f) + cross*(lateral+.08f), .008f, .75f, 1);
                int c = Point(axis*(along+.30f) + cross*(lateral+skew), .003f, .20f, .7f);
                Tri(a,b,c);
            }
            switch (shape)
            {
                case PawShape.Paw:
                case PawShape.Claw:
                    Pad(-.42f, -.03f, .47f, .70f, -.08f);
                    int toes = shape == PawShape.Claw ? 3 : 4;
                    for (int i = 0; i < toes; i++)
                    {
                        float s = (i - (toes - 1) * .5f) / (toes * .5f);
                        float tip = .49f - .17f * Mathf.Abs(s);
                        Pad(tip, s, .32f, .23f, s * .035f);
                        if (shape == PawShape.Claw) Tip(tip+.24f, s, s*.04f);
                    }
                    break;
                case PawShape.Plate:
                    // Heel, chipped outer tread and a broad toe under a metal greave.
                    Pad(-.61f, -.02f, .34f, .74f, -.07f);
                    Pad(-.05f, .59f, .24f, .25f, .08f);
                    Pad(.12f, -.44f, .27f, .41f, -.16f);
                    Pad(.60f, .05f, .39f, .83f, -.13f);
                    break;
                case PawShape.Sandal:
                    Pad(-.64f, -.01f, .26f, .70f, -.06f);
                    Pad(.40f, -.04f, .49f, .80f, -.10f);
                    Pad(-.18f, .04f, .12f, .69f, .03f);
                    break;
                case PawShape.Pad:
                    // Heavy split pad. Keep the cleft open at the leading edge.
                    Pad(-.35f, .03f, .64f, .88f, -.12f);
                    Pad(.30f, .50f, .61f, .41f, -.08f);
                    Pad(.34f, -.48f, .66f, .44f, .10f);
                    Tip(.62f, .49f, -.15f);
                    Tip(.65f, -.40f, .12f);
                    break;
                default: return false;
            }
            if (move)
            {
                // A paw uses at most sixty vertices. Spend the remaining
                // twelve on the local response in the same recorded stroke.
                if (water)
                    PawWake(d, side, travel, scale, wash, surface == SurfaceKind.Bog);
                else if (style == PrintStyle.Grass)
                    PawGrass(d, side, travel, scale, wash);
                else
                    Loose(d * scale, side * scale, travel, wash + .5f, scale, style == PrintStyle.Mud,
                        new Color32(251, 223, 147, 199), style == PrintStyle.Mud ?
                        new Color32(67, 44, 35, 211) : new Color32(161, 80, 33, 215), false);
            }
            return Commit(bound);
        }
        // Draw two broken fronts of different lengths. The entire patch
        // remains under the same material support and projected lifetime.
        void PawWake(Vector2 d, Vector2 side, Vector2 travel, float scale, float wash, bool bog)
        {
            var back = -travel.normalized;
            float push = Mathf.InverseLerp(.20f, 4.5f, travel.magnitude);
            for (int i = 0; i < 2; i++)
            {
                float sign = i == 0 ? 1 : -1;
                color = bog ? new Color32(181, 193, 83, 172) : new Color32(192, 240, 237, 211);
                int prev = -1;
                for (int j = 0; j < 3; j++)
                {
                    float t = j - 1;
                    var q = scale * (d * (.18f * t + .08f * sign) +
                        side * sign * (.20f - .105f * t * t + .024f * wash));
                    float w = scale * (j == 1 ? .057f : .013f);
                    var drift = scale * (back * (.173f + .058f * push - .036f * t)
                        + side * sign * (.094f + .046f * t));
                    float rise = scale * (j == 1 ? .054f : .012f);
                    float seconds = bog ? -5.54f : -5.36f;
                    int a = Point(q - side * w, .006f, j == 1 ? .68f : .19f, .9f);
                    int b = Point(q + side * w, .012f, j == 1 ? .95f : .28f, 1f);
                    Motion(a, drift, rise, seconds);
                    Motion(b, drift, rise, seconds);
                    if (prev >= 0) { Tri(prev, prev+1, a); Tri(a, prev+1, b); }
                    prev = a;
                }
            }
        }

        // Three blades bend along the moving limb. Their bases stay pinned.
        void PawGrass(Vector2 d, Vector2 side, Vector2 travel, float scale, float wash)
        {
            var slip = travel.normalized;
            var across = new Vector2(-slip.y, slip.x);
            for (int i = 0; i < 3; i++)
            {
                float hand = i % 2 == 0 ? 1 : -1;
                float k = Mathf.Repeat(wash + i * .618034f, 1);
                color = i == 1 ? new Color32(67, 112, 73, 217) : new Color32(138, 163, 82, 196);
                var q = scale * (d * ((i - 1) * .161f) + side * (hand * (.117f + k * .05f)));
                var flat = slip * (scale * (.126f + .10f * k));
                var sway = -flat * .89f + scale * side * (.047f * hand);
                float seconds = -3.42f - .23f * k;
                float height = scale * (.129f + .105f * k);
                int a = Point(q - across * (.034f * scale), .003f, .58f, .73f);
                int b = Point(q + across * (.026f * scale), .006f, .79f, .86f);
                int c = Point(q + flat * .48f + across * (.032f * scale), .008f, .81f, .94f);
                int e = Point(q + flat, .009f, .18f, 1f);
                Motion(a, Vector2.zero, 0, seconds);
                Motion(b, Vector2.zero, 0, seconds);
                Motion(c, sway * .42f, height * .52f, seconds);
                Motion(e, sway, height, seconds);
                Tri(a,b,c); Tri(a,c,e);
            }
        }
    }
}
