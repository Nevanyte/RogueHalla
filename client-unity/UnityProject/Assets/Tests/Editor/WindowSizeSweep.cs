using System.Reflection;
using Roguehalla.Net.Ui;
using TMPro;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    /// <summary>P-UI-SMALL-1: the supported window sizes and the measurements shared by their layout tests.</summary>
    public static class WindowSizeSweep
    {
        public static readonly Vector2Int[] Sizes =
        {
            new Vector2Int(640, 360), new Vector2Int(640, 400), new Vector2Int(800, 450),
            new Vector2Int(960, 600), new Vector2Int(1440, 900), new Vector2Int(2560, 1440),
        };

        /// <summary>The smallest text a window may show, in screen pixels: the project's one named floor.</summary>
        public const float MinTextPx = MapMarkScale.MinLabelPx;

        /// <summary>Turns the shipped painted art on (or back), as the Web player runs it.</summary>
        public static bool Sculpture(bool on)
        {
            var property = typeof(Bootstrap).GetProperty("UseSculpture", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            bool was = (bool)property.GetValue(null);
            property.SetValue(null, on);
            return was;
        }

        /// <summary>A rectangle in the units of <paramref name="space"/>, from the rect's lower left.</summary>
        public static Rect In(RectTransform space, RectTransform item)
        {
            var corners = new Vector3[4];
            item.GetWorldCorners(corners);
            Vector2 a = space.InverseTransformPoint(corners[0]), b = space.InverseTransformPoint(corners[2]);
            return Rect.MinMaxRect(a.x - space.rect.xMin, a.y - space.rect.yMin, b.x - space.rect.xMin, b.y - space.rect.yMin);
        }

        /// <summary>The drawn glyph box of a label, or an empty rect when it draws nothing.</summary>
        public static Rect Ink(RectTransform space, TMP_Text text)
        {
            text.ForceMeshUpdate();
            var info = text.textInfo;
            Vector2 min = new Vector2(float.MaxValue, float.MaxValue), max = -min;
            for (int i = 0; i < info.characterCount; i++)
            {
                var c = info.characterInfo[i];
                if (!c.isVisible) continue;
                foreach (var corner in new[] { c.bottomLeft, c.topRight })
                {
                    Vector2 p = space.InverseTransformPoint(text.transform.TransformPoint(corner));
                    p -= space.rect.min;
                    min = Vector2.Min(min, p); max = Vector2.Max(max, p);
                }
            }
            return min.x > max.x ? Rect.zero : Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        /// <summary>The em size of a label in screen pixels, when one unit of <paramref name="space"/> is one pixel.</summary>
        public static float Pixels(RectTransform space, TMP_Text text)
        {
            text.ForceMeshUpdate();
            return text.fontSize * text.transform.lossyScale.y / space.lossyScale.y;
        }

        /// <summary>True when the two rects share more than a sliver (one pixel each way).</summary>
        public static bool Collide(Rect a, Rect b) =>
            Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin) > 1f && Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin) > 1f;
    }
}
