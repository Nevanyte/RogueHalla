using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Local preparation on the empty hand. Only the wand sends a release.</summary>
    public sealed partial class InkCanvas
    {
        void WandGather(in PaintedPose pose, Set col, float weight, float p)
        {
            // Put the calligraphic accent in the middle of the gesture.
            // Let the tip take focus before the confirmed launch.
            if (p < .075f || p >= .93f) return;
            float t = Phase(.075f, .93f, p);
            float q = Mathf.Sin(Mathf.PI * t);
            float size = Mathf.Min(1.13f, weight) * (.66f + .34f * q);
            float hand = pose.Index == 1 ? -1 : 1;
            Vector3 c = pose.OtherPalm.Value;
            Color32 ink = Thin(col.Body, q);
            Color32 light = Thin(col.Tip, q);
            Color32 edge = Thin(col.Light, .84f * q);

            switch (pose.Trace.Body)
            {
                case "Eldra":
                    // A single lick cups the palm and folds in on itself.
                    Nib(c, V(.081f, .036f, .19f) * size, V(.089f, -.115f) * size, ink, light);
                    Bow(c + V(-.12f, 0, -.04f) * size, c + V(.14f, 0, .30f) * size,
                        V(-.09f, hand * .13f, .075f), .083f * size, ink, edge);
                    break;
                case "Varr":
                    // The descending seal pauses just above the fingers.
                    float lift = (.13f - .10f * t) * size;
                    Nib(c + Lift(lift), V(.13f, -.025f, .035f) * size,
                        V(0, .08f, .14f) * size, ink, light);
                    Dash(c + V(-.15f, 0, -.04f), c + V(.15f, 0, -.04f), .045f * size, edge);
                    break;
                case "Moss":
                    // Paired brush tips open from the knuckles like moth wings.
                    float spread = (.09f + .14f * q) * size;
                    for (int sign = -1; sign <= 1; sign += 2)
                        Nib(c, V(.09f, sign * spread, .11f * q), V(.09f, 0, -.073f) * size, ink, edge);
                    break;
                case "Torven":
                    // A small blue fracture echoes the longer one on the staff.
                    var corner = c + V(.03f, -.04f, .08f) * size;
                    Dash(c - V(.17f, .12f, .055f) * size, corner, .069f * size, edge);
                    Dash(corner, c + V(.19f, .05f, .19f) * size, .054f * size, light);
                    break;
                case "Solvi":
                    // Break the gold ring at the heel of the hand.
                    Arc(c, size * .158f, -.35f + t * 2.25f, 5.23f, .059f * size,
                        Thin(Jade.Light, q), light, tilt: .63f);
                    break;
            }
        }
    }
}
