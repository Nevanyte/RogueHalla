using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Bounded visual sweep on the six existing Archon wing branches.</summary>
    internal static class SculptedPinions
    {
        static readonly string[] Names =
        {
            "Wing hinge 1 0", "Wing hinge 1 1", "Wing hinge 1 2",
            "Wing hinge -1 0", "Wing hinge -1 1", "Wing hinge -1 2"
        };

        // Starts at zero at the confirmed mark. No anticipation is synthesized.
        internal static float AngleAt(float time, float release, bool confirmed, bool reduced)
        {
            float age = time - release;
            if (!confirmed || reduced || !(age > 0 && age < .24f)) return 0;
            float rise = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0, .07f, age));
            float fall = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.07f, .24f, age));
            return -42f * rise * fall;
        }

        // Shared by travel, preparation and the confirmed follow-through.
        // The caller samples the bank first, so these rotations never accumulate.
        internal static void Apply(FieldRig field, Transform[] joints, Transform face, float angle)
        {
            if (angle == 0 || field?.info?.id != "Archon" || joints == null ||
                joints.Length != 13 || !face || field.info.nodes?.Length != 13 ||
                field.info.parents?.Length != 13) return;
            for (int i = 7; i <= 12; i++)
                if (!joints[i] || !joints[i].parent || joints[i].parent != joints[5] ||
                    joints[i].childCount != 0 ||
                    field.info.nodes[i] != Names[i - 7] || field.info.parents[i] != 5) return;
            for (int i = 7; i <= 12; i++)
            {
                var wing = joints[i];
                var axis = wing.parent.InverseTransformDirection(face.up);
                float layer = 1 - .16f * ((i - 7) % 3);
                wing.localRotation = Quaternion.AngleAxis((i <= 9 ? angle : -angle) * layer, axis)
                    * wing.localRotation;
            }
        }
    }
}
