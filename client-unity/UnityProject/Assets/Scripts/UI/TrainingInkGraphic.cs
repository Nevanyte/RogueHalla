using UnityEngine;
using UnityEngine.UI;

namespace Roguehalla.Client
{
    /// <summary>Draw the court ridgeline, edge marks and opponent haloes on existing panels.</summary>
    // Flat, pixel-sized brush cuts. All vertices stay inside the existing control.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class TrainingInkGraphic : MaskableGraphic
    {
        public enum Motif { Panel, Control, Primary, Chooser, Field, Status, Halo }
        Motif motif;
        int _region = -1;

        public void Region(int index)
        {
            if (_region == index) return;
            _region = index;
            SetVerticesDirty();
        }

        public void SetMotif(Motif value)
        {
            motif = value;
            raycastTarget = false;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var r = rectTransform.rect;
            if (r.width < 18 || r.height < 18) return;
            var gold = (Color)UiTheme.Current.Accent;
            Color jade = new Color32(89, 175, 151, 255);
            Color seal = new Color32(213, 68, 42, 255);
            Color ink = new Color32(22, 26, 43, 255);
            gold.a = .72f; jade.a = .72f; seal.a = .94f; ink.a = .88f;

            // Coordinates are relative to the lower left, in canvas units.
            void Poly(Color c, params Vector2[] p)
            {
                c.a *= color.a;
                int first = mesh.currentVertCount;
                for (int i = 0; i < p.Length; i++)
                    mesh.AddVert(new Vector3(r.xMin + p[i].x, r.yMin + p[i].y), c, Vector2.zero);
                for (int i = 1; i + 1 < p.Length; i++) mesh.AddTriangle(first, first + i, first + i + 1);
            }
            Vector2 P(float x, float y) => new Vector2(x, y);
            float w = r.width, h = r.height;
            if (motif == Motif.Halo)
            {
                // A wide dry crescent leaves the outline open on the approach side.
                Vector2 centre = P(w * .5f, h * .5f);
                Color rim = UiTheme.Current.FactionColor(Mathf.Clamp(_region, 0, 4));
                Vector2 At(float t, float radius) => centre + P(Mathf.Cos(t), Mathf.Sin(t)) * (w * radius);
                const int n = 29;
                for (int j = 0; j < n; j++)
                {
                    float a = j * (2 * Mathf.PI / n), b = (j + 1) * (2 * Mathf.PI / n);
                    float R(float t) => .453f + .022f * Mathf.Sin(t * 7) + .012f * Mathf.Sin(t * 11);
                    Color body = Color.Lerp(ink, rim, .18f + .095f * Mathf.Sin(a));
                    Poly(body, centre, At(a, R(a)), At(b, R(b)));
                    if (j == 1 || j == 22 || j == 23) continue;
                    float cut = .065f * Mathf.Lerp(1f, .28f, j / (float)n);
                    Poly(j < 6 ? gold : rim, At(a, R(a)), At(b, R(b)), At(b, R(b) - cut), At(a, R(a) - cut));
                }
            }
            else if (motif == Motif.Panel)
            {
                float span = Mathf.Min(48, w * .19f), d = Mathf.Min(6, h * .08f);
                Poly(gold, P(2,h-2), P(span,h-2), P(span*.74f,h-d), P(4,h-d*.74f));
                if (span+10 < w-2) Poly(gold, P(span+3,h-2), P(span+10,h-2), P(span+5,h-d*.58f));
                Poly(gold, P(w-2,2), P(w-span,2), P(w-span*.72f,d), P(w-4,d*.8f));
                Poly(gold, P(w-2,h-3), P(w-2,h-17), P(w-d,h-12));
                // Two pieces of vermilion, split by a dark diagonal ink cut.
                float s = Mathf.Min(11, Mathf.Min(w,h)*.16f);
                if (transform.parent.name == "TutorialWelcome" && w >= 320f)
                {
                    // A seal sun over the same split ridgeline as the court's paper.
                    float xx = w - 47, yy = h - 21;
                    for (int k = 0; k < 14; ++k)
                    {
                        float a = Mathf.PI * k / 7, b = Mathf.PI * (k + 1) / 7;
                        Vector2 Rim(float t) => P(xx + Mathf.Cos(t) * 9, yy + Mathf.Sin(t) * (9 + .9f * Mathf.Cos(3 * t)));
                        Poly(seal, P(xx, yy), Rim(a), Rim(b));
                    }
                    var stroke = Color.Lerp(ink, jade, .58f);
                    Poly(stroke, P(w-111,h-34), P(w-82,h-24), P(w-72,h-27), P(w-60,h-33));
                    Poly(stroke, P(w-78,h-30), P(w-64,h-16), P(w-37,h-33));
                    Poly(ink, P(w-83,h-35), P(w-44,h-24), P(w-12,h-33));
                    Poly(gold, P(w-76,h-33), P(w-44,h-24), P(w-46,h-27));
                    Poly(jade, P(w-41,h-26), P(w-24,h-20), P(w-39,h-24));
                    return;
                }
                float x = w * .72f;
                if (transform.parent.name == "TutorialCard") return;
                Poly(ink, P(x,h-3), P(x+s+2,h-3), P(x+s+2,h-s-5), P(x,h-s-5));
                Poly(seal, P(x+1,h-4), P(x+s+1,h-4), P(x+1,h-s-1));
                Poly(seal, P(x+s+1,h-7), P(x+s+1,h-s-4), P(x+3,h-s-4));
            }
            else if (motif == Motif.Chooser || motif == Motif.Field || motif == Motif.Status)
            {
                Color accent = motif == Motif.Field ? jade : gold;
                float d = Mathf.Min(3, h*.13f);
                Poly(accent, P(1,h*.78f), P(1+d,h*.65f), P(1+d,h*.28f), P(1,h*.20f));
                Poly(accent, P(w-1,h*.20f), P(w-1-d,h*.30f), P(w-1-d,h*.48f));
            }
            else
            {
                float span = Mathf.Min(22, w*.23f), d = Mathf.Min(3, h*.13f);
                Poly(gold, P(1,h-1), P(span,h-1), P(span*.68f,h-d), P(2,h-d*.82f));
                Poly(gold, P(w-1,1), P(w-span,1), P(w-span*.65f,d), P(w-2,d*.8f));
                if (motif == Motif.Primary)
                {
                    float s = Mathf.Min(7, Mathf.Min(w,h)*.23f);
                    Poly(seal, P(w-2,h-2), P(w-s-2,h-2), P(w-2,h-s-2));
                }
            }
        }
    }
}
