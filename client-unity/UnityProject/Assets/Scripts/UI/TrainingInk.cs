using UnityEngine;
using UnityEngine.UI;

namespace Roguehalla.Client
{
    /// <summary>Connect practice controls to the painted HUD without introducing input surfaces.</summary>
    internal static class TrainingInk
    {
        internal static void Panel(RectTransform rect)
        {
            GuidanceInk.Panel(rect);
            Add(rect, TrainingInkGraphic.Motif.Panel);
        }

        internal static void Control(Button button, bool primary = false)
        {
            GuidanceInk.Control(button, primary);
            if (button != null) Add(button.transform as RectTransform,
                primary ? TrainingInkGraphic.Motif.Primary : TrainingInkGraphic.Motif.Control);
        }

        internal static void Chooser(Transform row) => Add(row as RectTransform, TrainingInkGraphic.Motif.Chooser);
        internal static void Field(RectTransform rect) => Add(rect, TrainingInkGraphic.Motif.Field);
        internal static void Status(RectTransform rect)
        {
            if (!GuidanceInk.Enabled) return;
            rect.GetComponent<TMPro.TMP_Text>().margin = new Vector4(11, 0, 10, 0);
            Add(rect, TrainingInkGraphic.Motif.Status);
        }

        internal static void Availability(Button button)
        {
            GuidanceInk.Availability(button);
            if (!GuidanceInk.Enabled || button == null) return;
            var child = button.transform.Find("__TrainingInk");
            var graphic = child != null ? child.GetComponent<TrainingInkGraphic>() : null;
            float alpha = button.interactable ? 1f : .32f;
            if (graphic != null && !Mathf.Approximately(graphic.color.a, alpha))
                graphic.color = new Color(1, 1, 1, alpha);
        }

        static void Add(RectTransform rect, TrainingInkGraphic.Motif motif)
        {
            if (!GuidanceInk.Enabled || rect == null || rect.Find("__TrainingInk") != null) return;
            var layer = MythicUi.Rect(rect, "__TrainingInk", Vector2.zero, Vector2.one);
            var graphic = layer.gameObject.AddComponent<TrainingInkGraphic>();
            graphic.SetMotif(motif);
            // Keep button captions and native focus graphics above the brush.
            if (motif == TrainingInkGraphic.Motif.Control || motif == TrainingInkGraphic.Motif.Primary ||
                motif == TrainingInkGraphic.Motif.Field) layer.SetAsFirstSibling();
            layer.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
        }
    }
}
