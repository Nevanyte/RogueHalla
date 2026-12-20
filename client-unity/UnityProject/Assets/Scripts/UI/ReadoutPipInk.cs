using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Roguehalla.Client
{
    // Repaints only the existing mark characters. TMP retains the complete native
    // string, metrics and clipping. The passive graphic never participates in input.
    [ExecuteAlways]
    /// <summary>Draws coloured brush marks for the active status readout without capturing input.</summary>
    internal sealed class ReadoutPipInk : MonoBehaviour
    {
        readonly Dictionary<int, bool> marks = new Dictionary<int, bool>();
        readonly List<ReadoutPipGraphic.Pip> visible = new List<ReadoutPipGraphic.Pip>();
        TMP_Text text;
        ReadoutPipGraphic graphic;
        Image wash;
        Vector2 measured;
        bool dirty;

        internal static ReadoutPipInk Attach(TMP_Text text)
        {
            if (!Bootstrap.UseSculpture || text == null) return null;
            var ink = text.gameObject.AddComponent<ReadoutPipInk>();
            ink.text = text;
            // A sibling beneath TMP keeps the wash behind the glyphs. It shares
            // the HUD root's lifetime and stays off until the first measured line.
            if (text.transform.parent != null)
            {
                var paper = new GameObject("Counter wash", typeof(RectTransform), typeof(CanvasRenderer));
                paper.transform.SetParent(text.transform.parent, false);
                paper.transform.SetSiblingIndex(text.transform.GetSiblingIndex());
                ink.wash = paper.AddComponent<Image>();
                ink.wash.enabled = ink.wash.raycastTarget = false;
                ink.wash.color = new Color32(17, 28, 41, 239);
                InkHudArt.Frame(ink.wash, InkHudArt.Part.Plate);
                ink.wash.pixelsPerUnitMultiplier = 3;
                var corner = new Vector2(0, 1);
                var backing = ink.wash.rectTransform;
                backing.pivot = corner;
                backing.anchorMin = backing.anchorMax = new Vector2(text.rectTransform.anchorMin.x, text.rectTransform.anchorMax.y);
                backing.anchoredPosition = new Vector2(-6, 0);
            }
            var go = new GameObject("Readout mark ink", typeof(RectTransform), typeof(CanvasRenderer));
            go.transform.SetParent(text.transform, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = text.rectTransform.pivot;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            ink.graphic = go.AddComponent<ReadoutPipGraphic>();
            ink.graphic.raycastTarget = false;
            ink.Subscribe();
            return ink;
        }

        void Subscribe()
        {
            if (text == null) return;
            text.OnPreRenderText -= Paint;
            text.OnPreRenderText += Paint;
        }

        void OnEnable() { Subscribe(); }
        void OnDisable()
        {
            if (text != null)
            {
                text.OnPreRenderText -= Paint;
                text.SetVerticesDirty();
            }
            visible.Clear();
            if (graphic != null) graphic.SetPips(visible);
            if (wash != null) wash.enabled = false;
        }
        void OnDestroy()
        {
            if (text != null) text.OnPreRenderText -= Paint;
            // The marks are children. The passive sibling vanishes with this HUD
            // and is retired separately if the strip itself is rebuilt at runtime.
            if (wash != null && Application.isPlaying) Destroy(wash.gameObject);
        }

        internal void Begin() { marks.Clear(); }
        internal void Mark(int characterIndex, bool lit) { marks[characterIndex] = lit; }
        internal void Commit()
        {
            visible.Clear();
            measured = Vector2.zero;
            dirty = true;
            if (text != null) text.SetVerticesDirty();
        }

        void Paint(TMP_TextInfo info)
        {
            visible.Clear();
            var bounds = text.rectTransform.rect;
            float right = bounds.xMin, bottom = bounds.yMax;
            int nextIndex = -1;
            float pen = 0, advance = 0;
            for (int i = 0; i < info.characterCount; ++i)
            {
                var ch = info.characterInfo[i];
                if (!ch.isVisible) continue;
                right = Mathf.Max(right, ch.xAdvance);
                bottom = Mathf.Min(bottom, ch.descender);
                if (!marks.TryGetValue(ch.index, out bool lit)) continue;
                // Character indices refer to the original UTF-16 text. Mark
                // positions are recorded while constructing that same string.
                float height = Mathf.Max(0f, ch.ascender - ch.baseLine);
                if (nextIndex != ch.index)
                {
                    int count = 1;
                    while (marks.ContainsKey(ch.index + count)) count++;
                    pen = ch.origin;
                    advance = Mathf.Min(height * .80f, (bounds.xMax - pen - 1) / count);
                }
                nextIndex = ch.index + 1;
                if (advance < 2 || height <= 0) continue;
                float x = pen + advance * .5f;
                pen += advance;
                right = Mathf.Max(right, pen);
                float y = ch.baseLine + height * .43f;
                visible.Add(new ReadoutPipGraphic.Pip(new Vector2(x, y),
                    new Vector2(advance * .48f, height * .36f), lit));
                var mesh = info.meshInfo[ch.materialReferenceIndex];
                for (int v = ch.vertexIndex; v < ch.vertexIndex + 4; ++v)
                {
                    var c = mesh.colors32[v];
                    c.a = 0;
                    mesh.colors32[v] = c;
                }
            }
            measured = right > bounds.xMin
                ? new Vector2(right - bounds.xMin + 14, bounds.yMax - bottom + 5)
                : Vector2.zero;
            dirty = true;
        }

        void LateUpdate()
        {
            // Defer graphic dirtiness until outside TMP's canvas rebuild.
            if (!dirty || graphic == null) return;
            dirty = false;
            graphic.SetPips(visible);
            if (wash != null)
            {
                wash.enabled = measured.x > 0 && !string.IsNullOrEmpty(text.text);
                if (wash.enabled) wash.rectTransform.sizeDelta = measured;
            }
        }
    }

    internal sealed class ReadoutPipGraphic : MaskableGraphic
    {
        internal readonly struct Pip
        {
            internal readonly Vector2 Centre, Half;
            internal readonly bool Lit;
            internal Pip(Vector2 centre, Vector2 half, bool lit)
            { Centre = centre; Half = half; Lit = lit; }
        }

        readonly List<Pip> pips = new List<Pip>();
        static readonly Color32 Ink = new Color32(22, 31, 46, 235);
        static readonly Color32 Gold = new Color32(238, 195, 112, 255);
        static readonly Color32 Jade = new Color32(135, 182, 174, 225);

        internal void SetPips(List<Pip> value)
        {
            pips.Clear();
            pips.AddRange(value);
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            foreach (var pip in pips)
            {
                Diamond(vh, pip.Centre, pip.Half, Ink);
                if (pip.Lit)
                    Diamond(vh, pip.Centre, pip.Half * .72f, Gold);
                else
                    Ring(vh, pip.Centre, pip.Half * .78f, pip.Half * .45f, Jade);
            }
        }

        static Vector2 Point(Vector2 c, Vector2 h, int i)
        {
            switch (i & 3)
            {
                case 0: return c + new Vector2(-h.x, -.12f * h.y);
                case 1: return c + new Vector2(.12f * h.x, h.y);
                case 2: return c + new Vector2(h.x, .08f * h.y);
                default: return c + new Vector2(-.12f * h.x, -h.y);
            }
        }

        static void Quad(VertexHelper vh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color32 ink)
        {
            int n = vh.currentVertCount;
            vh.AddVert(a, ink, Vector2.zero); vh.AddVert(b, ink, Vector2.zero);
            vh.AddVert(c, ink, Vector2.zero); vh.AddVert(d, ink, Vector2.zero);
            vh.AddTriangle(n, n + 1, n + 2); vh.AddTriangle(n, n + 2, n + 3);
        }

        static void Diamond(VertexHelper vh, Vector2 c, Vector2 h, Color32 ink)
        { Quad(vh, Point(c, h, 0), Point(c, h, 1), Point(c, h, 2), Point(c, h, 3), ink); }

        static void Ring(VertexHelper vh, Vector2 c, Vector2 outer, Vector2 inner, Color32 ink)
        {
            for (int i = 0; i < 4; ++i)
                Quad(vh, Point(c, outer, i), Point(c, outer, i + 1),
                    Point(c, inner, i + 1), Point(c, inner, i), ink);
        }
    }
}
