using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>One wet print in the track budget, with optional moving edges on Low.</summary>
    internal sealed partial class SurfaceStrokeBatch
    {
        internal bool StillPrint(Vector2 p, Vector2 direction, float size, SurfaceKind ground, float at, bool right, Vector2 travel)
        {
            bool bog = ground == SurfaceKind.Bog;
            if (!bog && ground != SurfaceKind.ShallowWater) return false;
            if (ledger.Capacity == 0 || direction.sqrMagnitude < .001f) return false;
            float speed2 = travel.sqrMagnitude;
            bool skim = AtmosphereQuality.SurfaceSkim && speed2 >= .04f && !float.IsInfinity(speed2) && !float.IsNaN(speed2);
            float radius = size * (skim ? .78f : .52f);
            if (!Safe(p, radius + .08f, ground)) return false;
            Vector2 axis = direction.normalized * size;
            Vector2 cross = new Vector2(-axis.y, axis.x) * (right ? 1 : -1);
            Color32 ink = bog ? new Color32(13, 32, 20, 192) : new Color32(6, 36, 73, 167);
            Color32 rim = bog ? new Color32(170, 194, 96, 163) : new Color32(163, 232, 241, 211);
            if (skim)
            {
                ink = bog ? new Color32(2, 15, 9, 181) : new Color32(2, 20, 45, 196);
                rim = bog ? new Color32(169, 207, 84, 193) : new Color32(163, 232, 241, 216);
            }
            // The sole stays planted. Moving lips use the existing water transfer.
            Begin(p, ink, at, bog ? 1.64f : 1.24f, bog ? 1.21f : .94f, 1, 1);
            Sole(axis, cross, ink, 1);
            if (!skim)
            {
                Lip(axis, cross, .168f, 1, size * 1.1f, rim, false);
                Lip(axis, cross, -.193f, -1, size * .83f, rim, false);
            }
            else
            {
                // The sole stays in the toe frame. Only the two small water
                // lips follow travel, including lateral and backward steps.
                float speed = Mathf.Sqrt(speed2);
                float drive = Mathf.InverseLerp(.20f, 3.2f, speed);
                Vector2 heading = travel / speed;
                Vector2 flow = heading * size;
                Vector2 side = new Vector2(-flow.y, flow.x) * (right ? 1 : -1);
                SkimLip(flow, side, .168f, 1, size * 1.1f, rim,
                    heading * (size * (.15f + .07f * drive) * (bog ? .65f : 1)),
                    size * (bog ? .010f : .018f), bog ? .77f : .57f);
                SkimLip(flow, side, -.193f, -1, size * .83f, rim,
                    -heading * (size * (.11f + .05f * drive) * (bog ? .65f : 1)),
                    size * (bog ? .006f : .011f), bog ? .70f : .49f);
            }
            return Commit(radius);
        }

        // One existing lip advances as a unit. A bank can pin the entire
        // lip rather than allowing individual vertices to cross the edge.
        void SkimLip(Vector2 axis, Vector2 cross, float at, float side, float width,
            Color32 ink, Vector2 shift, float lift, float seconds)
        {
            int first = nv, previous = -1;
            float lean = Salt(centre, side > 0) - .5f;
            bool lead = side > 0;
            color = lead ? ink : new Color32(ink.r, ink.g, ink.b, (byte)(.74f * ink.a));
            float arc = lead ? .32f + lean * .035f : .235f + lean * .083f;
            float angle = lead ? .33f + lean * .44f : -.46f + lean * .30f;
            // A bowed edge peels away from the shoe. Keep four rows and
            // three vertices across. The narrow ends taper into the wash.
            for (int i = 0; i < 4; i++)
            {
                float u = i * (2f / 3f) - 1f;
                float sweep = u * u;
                float feather = (1f - sweep) * (1f - .94f * u * side);
                var q = axis * (at + side * (.18f - sweep * .153f) - angle * arc * u) +
                    cross * (arc * u + .143f * lean - (lead ? .035f : .082f));
                var n = (axis * side + cross * (u + angle * side)).normalized;
                Row(q, n, width * (.005f + feather * .057f),
                    .023f * width, .10f + (1f - sweep) * .82f,
                    .94f + .11f * u + lean * .08f, ref previous);
            }
            bool fits = true;
            for (int k = first; k < nv; k++)
            {
                var q = scratch[k].Shape;
                if (!support.Contains(new Vector2(q.x, q.y) + shift)) fits = false;
            }
            if (!fits) return;
            for (int k = first; k < nv; k++)
                scratch[k].Motion = new Vector4(shift.x, shift.y, lift, -5f - seconds);
        }
    }
}
