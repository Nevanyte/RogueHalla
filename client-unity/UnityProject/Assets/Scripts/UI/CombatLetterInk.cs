using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Roguehalla.Client
{
    /// <summary>Small, static brush shapes behind native combat lettering and beside notices.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class CombatLetterInk : MaskableGraphic
    {
        enum Shape { Key, Time, Info, Good, Warn, Bad }
        Shape _shape;
        static readonly Color Rim = new Color32(183, 143, 80, 255);
        static readonly Color Ink = new Color32(15, 24, 39, 255);
        static readonly Color Glint = new Color32(238, 202, 130, 255);

        // Coordinates in the local box, with the origin at bottom left.
        static readonly Vector2[] RimFace = {
            new Vector2(.02f,.25f), new Vector2(.10f,.08f), new Vector2(.77f,.06f),
            new Vector2(.98f,.24f), new Vector2(.96f,.75f), new Vector2(.85f,.94f),
            new Vector2(.15f,.96f), new Vector2(.03f,.77f)
        };
        static readonly Vector2[] InkFace = {
            new Vector2(.055f,.28f), new Vector2(.13f,.13f), new Vector2(.76f,.12f),
            new Vector2(.95f,.26f), new Vector2(.93f,.72f), new Vector2(.83f,.88f),
            new Vector2(.17f,.89f), new Vector2(.06f,.73f)
        };
        static readonly Vector2[] KeyNib = {
            new Vector2(.10f,.82f), new Vector2(.20f,.99f), new Vector2(.53f,.98f), new Vector2(.29f,.89f)
        };
        static readonly Vector2[] TimeNib = {
            new Vector2(.06f,.27f), new Vector2(.15f,.10f), new Vector2(.43f,.06f), new Vector2(.20f,.22f)
        };
        static readonly Vector2[] Slash = {
            new Vector2(.12f,.10f), new Vector2(.51f,.20f), new Vector2(.90f,.88f), new Vector2(.57f,.75f)
        };
        static readonly Vector2[] Low = {
            new Vector2(.12f,.18f), new Vector2(.40f,.12f), new Vector2(.53f,.38f), new Vector2(.31f,.31f)
        };
        static readonly Vector2[] High = {
            new Vector2(.40f,.56f), new Vector2(.66f,.47f), new Vector2(.90f,.88f), new Vector2(.62f,.80f)
        };
        static readonly Vector2[] Wedge = {
            new Vector2(.07f,.18f), new Vector2(.92f,.18f), new Vector2(.65f,.89f), new Vector2(.42f,.76f)
        };
        static readonly Vector2[] Seal = {
            new Vector2(.06f,.45f), new Vector2(.45f,.12f), new Vector2(.94f,.53f), new Vector2(.57f,.91f)
        };

        internal static CombatLetterInk Caption(TMP_Text label, bool time)
        {
            if (label == null || label.transform.parent == null || CombatControlInk.Get("plate.key") == null) return null;
            var box = HudUi.Inset(label.transform.parent, time ? "InkClock" : "InkShortcut", 0, 0, 0, 0);
            if (time) box.SetAsFirstSibling();
            else box.SetSiblingIndex(Mathf.Min(1, box.parent.childCount - 1));
            var ink = box.gameObject.AddComponent<CombatLetterInk>();
            ink._shape = time ? Shape.Time : Shape.Key;
            ink.raycastTarget = false;
            ink.SetVerticesDirty();
            if (time) box.gameObject.SetActive(false);
            return ink;
        }

        internal static CombatLetterInk Notice(Image strip)
        {
            if (!Bootstrap.UseSculpture || strip == null) return null;
            var box = HudUi.Inset(strip.transform, "InkNoticeNib", 0, 0, 0, 0);
            // The native strip occupies 3 units. Extend only its painted child into the existing left inset.
            box.offsetMax = new Vector2(5f, 0f);
            var ink = box.gameObject.AddComponent<CombatLetterInk>();
            ink._shape = Shape.Info;
            ink.raycastTarget = false;
            return ink;
        }

        internal void NoticeTone(int tone, Color tint)
        {
            var shape = tone == 1 ? Shape.Good : tone == 2 ? Shape.Warn : tone == 3 ? Shape.Bad : Shape.Info;
            bool changed = shape != _shape;
            _shape = shape;
            if (color != tint) color = tint;
            else if (changed) SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (_shape == Shape.Key || _shape == Shape.Time)
            {
                Poly(vh, RimFace, Rim);
                Poly(vh, InkFace, Ink);
                Poly(vh, _shape == Shape.Key ? KeyNib : TimeNib, Glint);
                return;
            }
            switch (_shape)
            {
                case Shape.Good: Poly(vh, Low, color); Poly(vh, High, color); break;
                case Shape.Warn: Poly(vh, Wedge, color); break;
                case Shape.Bad: Poly(vh, Seal, color); break;
                default: Poly(vh, Slash, color); break;
            }
        }

        void Poly(VertexHelper vh, Vector2[] points, Color tint)
        {
            var rect = GetPixelAdjustedRect();
            int first = vh.currentVertCount;
            for (int i = 0; i < points.Length; i++)
            {
                var p = points[i];
                vh.AddVert(new Vector3(rect.xMin + p.x * rect.width, rect.yMin + p.y * rect.height, 0f), tint, Vector2.zero);
            }
            for (int i = 1; i < points.Length - 1; i++) vh.AddTriangle(first, first + i, first + i + 1);
        }
    }
}
