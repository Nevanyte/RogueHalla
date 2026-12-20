using System;
using System.Collections.Generic;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Fold the loose lower part of a coat against the same local ground as the feet.
    /// Only fabric bones are touched. The support samples are shared by all instances of a rig.</summary>
    internal sealed class ClothClearance
    {
        readonly int joint;
        readonly Vector3[] support;
        const float Margin = .003f;

        ClothClearance(int index, Vector3[] points)
        {
            joint = index;
            support = points;
        }

        // Keep the low silhouette while the skin is readable. Bound each small patch of
        // cloth in joint space, so testing an inclined hem costs no skin readback per frame.
        internal static ClothClearance[] Measure(string[] names, Vector3[] points, BoneWeight[] weights, Matrix4x4[] bind)
        {
            var pieces = new List<ClothClearance>(2);
            foreach (var key in new[] { "Hem", "Tunic" })
            {
                int index = Array.IndexOf(names, key);
                if (index < 0) continue;
                var parts = new Dictionary<Vector2Int, Bounds>();
                for (int i = 0; i < points.Length; i++)
                {
                    if (weights[i].boneIndex0 != index || points[i].y > .46f) continue;
                    Vector3 p = bind[index].MultiplyPoint3x4(points[i]);
                    var cell = new Vector2Int(Mathf.FloorToInt(p.x * 20), Mathf.FloorToInt(p.z * 20));
                    if (parts.TryGetValue(cell, out var bounds)) bounds.Encapsulate(p);
                    else bounds = new Bounds(p, Vector3.zero);
                    parts[cell] = bounds;
                }
                if (parts.Count == 0) continue;
                var samples = new Vector3[parts.Count * 2];
                int k = 0;
                foreach (var b in parts.Values) { samples[k++] = b.min; samples[k++] = b.max; }
                pieces.Add(new ClothClearance(index, samples));
            }
            return pieces.ToArray();
        }

        float Lowest(Matrix4x4 frame)
        {
            float lowest = float.PositiveInfinity;
            int x = frame.m10 >= 0 ? 0 : 1, y = frame.m11 >= 0 ? 0 : 1, z = frame.m12 >= 0 ? 0 : 1;
            for (int i = 0; i < support.Length; i += 2)
            {
                float h = frame.m10 * support[i + x].x + frame.m11 * support[i + y].y + frame.m12 * support[i + z].z;
                if (h < lowest) lowest = h;
            }
            return lowest + frame.m13;
        }

        internal void Unfold(Transform[] joints) => joints[joint].localScale = Vector3.one;

        internal void Fit(BrushFighter hero)
        {
            Transform bone = hero.joints[joint];
            Matrix4x4 frame = hero.transform.worldToLocalMatrix * bone.localToWorldMatrix;
            float low = Lowest(frame);
            if (low >= Margin) return;
            // Shorten along the fall of the fabric. The sewn seam stays put unless
            // an oblique fold still crosses the floor after the length adjustment.
            float length = Mathf.Clamp((frame.m13 - Margin) / Mathf.Max(.01f, frame.m13 - low), .55f, 1f);
            bone.localScale = new Vector3(1, length, 1);
            frame.m11 *= length;
            float extra = Margin - Lowest(frame);
            if (extra > 0) bone.position += hero.transform.TransformVector(Vector3.up * extra);
        }
    }
}
