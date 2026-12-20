using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Ground-space start and direction of a creature's short, observed seal.</summary>
    internal static class CreatureDefeatInk
    {
        static readonly int Stroke = Shader.PropertyToID("_SealStroke");

        public static void Paint(MaterialPropertyBlock paint, string id, float age, bool calm) =>
            paint.SetVector(Stroke, Profile(id, age, calm));

        // xy anchors the brush in emblem space, z exposes the stroke, w sets its winding.
        internal static Vector4 Profile(string id, float age, bool calm)
        {
            if (calm || !(age >= .52f && age < .90f)) return Vector4.zero;
            (float angle, float exponent, float winding) = id switch
            {
                "Boss_Wyrmling" => (-148f, .85f, 1f),
                "Boss_AshDrake" => (-31f, 1.22f, -1f),
                "Boss_Executioner" => (114f, 1.19f, 1f),
                "Boss_Gaoler" => (78f, .88f, -1f),
                "Boss_RatOgre" => (17f, .83f, 1f),
                "Boss_PoxBehemoth" => (161f, 1.24f, -1f),
                "Boss_GlacialWarden" => (94f, .82f, 1f),
                "Boss_AvalancheTroll" => (66f, 1.18f, -1f),
                "Boss_BloodSaint" => (-98f, .87f, -1f),
                "Boss_Archon" => (-79f, 1.15f, 1f),
                _ => (0f, 1f, 0f)
            };
            if (winding == 0) return Vector4.zero;
            float start = angle * Mathf.Deg2Rad;
            float t = Mathf.InverseLerp(.52f, .90f, age);
            return new Vector4(Mathf.Cos(start), Mathf.Sin(start), Mathf.Pow(t, exponent), winding);
        }
    }
}
