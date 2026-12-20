using UnityEngine;
using UnityEngine.UI;

namespace Roguehalla.Client
{
    /// <summary>Quiet, passive brush edges for the map chrome. Geometry stays outside the public map.</summary>
    public sealed class MapFrameInk : MaskableGraphic
    {
        internal enum Finish { Sheet, Rail, Map, Chip, Header, Mini }
        Finish _finish;
        Color _tone = new Color(.85f, .71f, .46f, .72f);

        /// <summary>Attach a non-interactive decoration without altering the parent's layout or input rectangle.</summary>
        internal static MapFrameInk Attach(RectTransform parent, Finish finish)
        {
            if (parent == null || !Bootstrap.UseSculpture) return null;
            var go = new GameObject("Map ink chrome", typeof(RectTransform), typeof(CanvasRenderer), typeof(MapFrameInk));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            float outside = finish == Finish.Mini ? 4f : 0f;
            rect.offsetMin = new Vector2(-outside, -outside);
            rect.offsetMax = new Vector2(outside, outside);
            var ink = go.GetComponent<MapFrameInk>();
            ink._finish = finish; ink.raycastTarget = false;
            rect.SetAsLastSibling(); ink.SetVerticesDirty();
            if (finish == Finish.Sheet || finish == Finish.Rail) QuietFrame(parent);
            return ink;
        }

        /// <summary>Keep a quiet underlying frame when the native rail surface is rebuilt.</summary>
        internal static void QuietFrame(RectTransform parent)
        {
            if (parent == null || parent.Find("Map ink chrome") == null) return;
            HudUi.SetFrame(parent, new Color(.27f, .34f, .43f, .85f));
            var gloss = parent.Find("Gloss");
            if (gloss != null) gloss.gameObject.SetActive(false);
        }

        /// <summary>Reflect the existing minimap gesture colour without changing its interaction state.</summary>
        internal void SetTone(Color tone)
        {
            tone.a = .88f;
            if (_tone == tone) return;
            _tone = tone; SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = rectTransform.rect;
            if (r.width < 12f || r.height < 12f) return;
            if (_finish == Finish.Sheet || _finish == Finish.Rail)
            {
                float radius = _finish == Finish.Sheet ? 74f : 34f;
                Bloom(vh, new Vector2(r.xMin + 7, r.yMax - 7), radius, radius * .52f, 1, -1);
                Bloom(vh, new Vector2(r.xMax - 7, r.yMin + 7), radius * .86f, radius * .48f, -1, 1);
            }
            float inset = _finish == Finish.Map || _finish == Finish.Mini ? .8f : 1.4f;
            float width = _finish == Finish.Map || _finish == Finish.Mini ? 1.25f : 1.65f;
            if (_finish == Finish.Header)
            {
                Stroke(vh, new Vector2(r.xMin + 4, r.yMax - inset), Vector2.right, r.width - 8, width, 0);
                return;
            }
            if (_finish == Finish.Chip) { width = 1.1f; }
            if (_finish == Finish.Sheet || _finish == Finish.Rail)
            {
                var catchLight = _tone; catchLight.a = .70f;
                Quad(vh, new Vector2(r.xMin + 4, r.yMax - 1.9f), new Vector2(r.xMin + 27, r.yMax - 2.2f), Vector2.up, 2.1f, catchLight);
                Quad(vh, new Vector2(r.xMin + 2, r.yMax - 5), new Vector2(r.xMin + 2.2f, r.yMax - 16), Vector2.right, 1.7f, catchLight);
                Quad(vh, new Vector2(r.xMax - 4, r.yMin + 1.9f), new Vector2(r.xMax - 22, r.yMin + 2.2f), Vector2.up, 1.9f, catchLight);
            }
            Stroke(vh, new Vector2(r.xMin + 4, r.yMax - inset), Vector2.right, r.width - 8, width, 0);
            Stroke(vh, new Vector2(r.xMin + 4, r.yMin + inset), Vector2.right, r.width - 8, width, 1);
            Stroke(vh, new Vector2(r.xMin + inset, r.yMin + 4), Vector2.up, r.height - 8, width, 2);
            Stroke(vh, new Vector2(r.xMax - inset, r.yMin + 4), Vector2.up, r.height - 8, width, 3);
        }

        // Soft pigment pools stay in the far corners, behind the native labels.
        static void Bloom(VertexHelper vh, Vector2 origin, float w, float h, float dx, float dy)
        {
            int center = vh.currentVertCount;
            var pigment = new Color(.27f, .36f, .53f, .30f);
            var fade = new Color(pigment.r, pigment.g, pigment.b, 0f);
            vh.AddVert(origin, pigment, Vector2.zero);
            const int steps = 12;
            for (int i = 0; i <= steps; i++)
            {
                float a = i * Mathf.PI * .5f / steps;
                float jag = .87f + .13f * Noise(i * 9 + 2);
                vh.AddVert(origin + new Vector2(dx * w * Mathf.Cos(a) * jag, dy * h * Mathf.Sin(a) * jag), fade, Vector2.zero);
                if (i > 0) vh.AddTriangle(center, center + i, center + i + 1);
            }
        }

        // Irregular tapered segments, with short dry gaps and a second pigment catch at selected edges.
        void Stroke(VertexHelper vh, Vector2 origin, Vector2 direction, float length, float width, int side)
        {
            if (length <= 0) return;
            Vector2 normal = new Vector2(-direction.y, direction.x);
            float at = 0f;
            int segment = 0;
            while (at < length)
            {
                float n = Noise(segment * 7 + side * 31);
                float span = Mathf.Min(length - at, 14f + 21f * n);
                float gap = 1.2f + 3.1f * Noise(segment * 13 + side * 19 + 4);
                float end = Mathf.Min(length, at + span);
                float jitter = (Noise(segment * 11 + side * 5) - .5f) * .35f;
                Vector2 a = origin + direction * at + normal * jitter;
                Vector2 b = origin + direction * end + normal * -jitter;
                Color c = _tone; c.a *= .50f + .40f * n;
                Quad(vh, a, b, normal, width * (.50f + .45f * n), c);
                at = end + gap; segment++;
            }
        }

        static float Noise(int n)
        {
            unchecked
            {
                uint x = (uint)n * 0x45d9f3bu + 0x9e3779b9u;
                x ^= x >> 16; x *= 0x45d9f3bu; x ^= x >> 16;
                return (x & 65535u) / 65535f;
            }
        }

        static void Quad(VertexHelper vh, Vector2 a, Vector2 b, Vector2 normal, float width, Color color)
        {
            int i = vh.currentVertCount;
            Vector2 m = (a + b) * .5f;
            vh.AddVert(a, color, Vector2.zero);
            vh.AddVert(m + normal * width * .5f, color, Vector2.zero);
            vh.AddVert(b, color, Vector2.zero);
            vh.AddVert(m - normal * width * .5f, color, Vector2.zero);
            vh.AddTriangle(i, i + 1, i + 2); vh.AddTriangle(i, i + 2, i + 3);
        }
    }
}
