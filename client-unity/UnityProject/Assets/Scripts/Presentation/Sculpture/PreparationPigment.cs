using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>A narrow brush of colour carried by the existing skinned vertices.
    /// The fourth component holds this mask on the ten signed rigs.</summary>
    internal static class PreparationPigment
    {
        internal static readonly int Property = Shader.PropertyToID("_Preparation");

        // Matched once when a figure is loaded. Other figures keep the normal
        // vertex stream. An unrecognised part receives no accent.
        internal static Vector3 Colour(string id)
        {
            switch (id)
            {
                case "AshDrake": return new Vector3(2.6f, .62f, .048f);
                case "Wyrmling": return new Vector3(1.74f, .21f, .028f);
                case "Executioner": return new Vector3(1.23f, .06f, .35f);
                case "Gaoler": return new Vector3(.98f, .035f, .17f);
                case "RatOgre": return new Vector3(.48f, .98f, .041f);
                case "PoxBehemoth": return new Vector3(.08f, 1.35f, .055f);
                case "GlacialWarden": return new Vector3(.20f, .79f, 1.81f);
                case "AvalancheTroll": return new Vector3(.052f, .48f, 1.11f);
                case "BloodSaint": return new Vector3(1.82f, .011f, .048f);
                case "Archon": return new Vector3(.055f, .53f, .64f);
                default: return Vector3.zero;
            }
        }

        // Local-space points in these banks have a single parent. Keep the
        // effect on the prop or anatomy even while the actor turns and strafes.
        internal static float Weight(string part, Vector3 p)
        {
            switch (part)
            {
                case "Coal flare":
                case "Locking ice fracture":
                case "Red pearl": return 1;
                case "Tail blade hinge": return Ramp(-p.z, .24f, .54f);
                case "Cleaver grip": return Ramp(p.z, .52f, .88f);
                case "Gate shield grip": return Ramp(p.z, .128f, .2f);
                case "Root launcher grip": return Ramp(Mathf.Abs(p.x), .51f, .74f);
                case "Launcher cord": return .82f;
                case "Swinging censer": return Band(p.y + .36f, .14f);
                case "Slab grip":
                    // The thin front fracture turns edge-on when the warden
                    // faces the camera diagonally. Pick up its line on the cap.
                    float seam = p.x + .10f * Mathf.Sin(10 * p.y) - .055f * p.y;
                    return Mathf.Max(.94f * Band(seam, .14f), .41f * Ramp(p.y, .62f, .90f));
                case "Ice axe grip": return Ramp(p.z, .83f, 1.19f);
                case "Prayer arm":
                case "Prayer arm.001": return .16f;
                case "Wing hinge 1 0":
                case "Wing hinge -1 0":
                case "Wing hinge 1 1":
                case "Wing hinge -1 1":
                case "Wing hinge 1 2":
                case "Wing hinge -1 2": return Ramp(-p.z, .41f, .71f);
                default: return 0;
            }
        }

        static float Ramp(float x, float a, float b) => Mathf.InverseLerp(a, b, x);
        static float Band(float x, float distance) => 1 - Mathf.Clamp01(Mathf.Abs(x) / distance);

        internal static float Throat(Vector3 p)
        {
            // Catch the side scales as well as the ventral coal at high camera
            // angles. Keep the two horns and the nose free of the warm wash.
            return Band(p.x, .29f) * Band(p.z - .05f, .31f) *
                   (1 - Ramp(p.y, .18f, .33f));
        }

        internal static Vector4 Glow(Vector3 pigment, float progress)
        {
            if (!(progress > 0 && progress <= 1)) return Vector4.zero;
            float v = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.04f, .72f, progress));
            return new Vector4(pigment.x, pigment.y, pigment.z, v);
        }
    }
}
