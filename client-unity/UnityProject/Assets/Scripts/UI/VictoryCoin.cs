using UnityEngine;
using UnityEngine.UI;

namespace Roguehalla.Client
{
    /// <summary>Worn gold around a square opening. The cut and two tails are separate
    /// strokes so the small coin can be read on either side of the paper grain.</summary>
    [DisallowMultipleComponent, RequireComponent(typeof(CanvasRenderer))]
    public sealed class VictoryCoin : MaskableGraphic
    {
        static readonly Color32 Bronze = new Color32(177, 100, 44, 255);
        static readonly Color32 Honey = new Color32(242, 184, 73, 255);
        static readonly Color32 Light = new Color32(255, 227, 154, 255);
        static readonly Color32 Silk = new Color32(218, 75, 51, 255);

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var box = rectTransform.rect;
            if (box.width <= 0 || box.height <= 0) return;
            Vector3 At(float x, float y) => new Vector3(box.xMin + box.width * (x / 32f),
                box.yMax - box.height * (y / 32f), 0);
            void Lay(Color32 hue, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                int first = mesh.currentVertCount;
                mesh.AddVert(a, hue, Vector2.zero);
                mesh.AddVert(b, hue, Vector2.zero);
                mesh.AddVert(c, hue, Vector2.zero);
                mesh.AddVert(d, hue, Vector2.zero);
                mesh.AddTriangle(first, first + 1, first + 2);
                mesh.AddTriangle(first, first + 2, first + 3);
            }
            Vector3 Round(float t, float r) =>
                At(15.2f + Mathf.Cos(t) * r, 14.7f + Mathf.Sin(t) * r * .94f);
            void Arc(float from, float length, float radius, float width, Color32 hue)
            {
                for (int j = 0; j < 18; j++)
                {
                    float k = j / 18f;
                    float t = from + k * length, u = t + length / 18f;
                    float fade = Mathf.Lerp(1f, .41f, k * k);
                    float r = radius + .33f * Mathf.Sin(t * 6f);
                    Lay(hue, Round(t, r), Round(u, r), Round(u, r - width * fade), Round(t, r - width * fade));
                }
            }

            Lay(Silk, At(10, 22), At(14, 24), At(6, 32), At(7, 28));
            Lay(Silk, At(13, 22), At(16, 23), At(16, 30), At(13, 28));
            Arc(.8f, 6.18f, 12.3f, 4.7f, Bronze);
            Arc(2.12f, 4.9f, 12.85f, 4.6f, Honey);
            Arc(3.42f, 2.24f, 13.13f, 2.2f, Light);
            Arc(.05f, 2.88f, 9f, 2.65f, Honey);
            Arc(3.3f, 1.23f, 15.1f, 1.22f, Honey);
            Lay(Light, At(8, 10), At(19, 8), At(20, 11), At(10, 13));
            Lay(Bronze, At(9, 12), At(12, 11), At(14, 19), At(11, 21));
            Lay(Honey, At(11, 18), At(20, 16), At(21, 19), At(12, 21));
            Lay(Light, At(17, 10), At(20, 9), At(22, 19), At(19, 18));
            Lay(Light, At(25, 6), At(28, 2), At(30, 6), At(27, 10));
        }
    }
}
