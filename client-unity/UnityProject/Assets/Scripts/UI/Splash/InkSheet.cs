using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Roguehalla.Client
{
    /// <summary>One mark of the brush in a splash: a ribbon laid along a path, or a single splash. Lengths are in shares of the
    /// picture's height, from the middle of the picture: x to the right, y up.</summary>
    internal sealed class InkMark
    {
        internal Rect Cut;              // the part of the ink sheet, in its pixels from the upper left
        internal Vector2[] Path;        // two points or more; a splash has one
        internal float Width, Turn;     // across the ribbon, or the splash's height; the splash's turn in degrees
        internal int Thin, Thick;       // palette entries for thin and for pooled ink
        internal float Hard = .10f, Drift, Alpha = 1f;
        internal float End = 1f;        // the ribbon's width where it ends, as a share of its width where it begins
        internal bool Flip, Winged;
        internal bool Fixed;            // lettering and what it stands on: it takes no part in the slow motion
        // The mark is turned about a point by some degrees, and sways about it by some more. A squash lays its circle on the ground;
        // then Half 1 keeps only what lies behind the point, and -1 what lies before it.
        internal Vector2 Pivot;
        internal float Turned, Swaying, Squash = 1f, Half;
        internal int Turns;             // full turns about that point in one loop
        // Paint that runs along a stroke, in brush loads that follow each other: how many pass in a loop (below zero from the end to the
        // beginning), how many lie on it at once, the share of a round it begins with, and how bare the stroke gets between two loads.
        // A mark with one point travels instead, by Travel, and comes again as many times.
        internal int Passes;
        internal float Loads = 1f, Start, Bare;
        internal bool Loose;            // each load is a ribbon of its own with open air behind it; on a full ring Loads is a whole number
        internal Vector2 Travel;
        internal bool Fleck;            // a single small dab; low quality leaves out the ones that travel
        internal bool Widens;           // a ring that grows from its pivot to its full size and fades, Passes times in a loop
        // A crack that light runs along Passes times in a loop, or a soft glow beside it: where the mark begins and ends along the crack, and how
        // much of the crack is open at rest (below zero when the light runs from its end to its root).
        internal bool Spark, Glow;
        internal float From, To, Open;
        internal bool Print;            // left on the ground once in a loop, from Start on, and dries
        internal InkLimb Limb;          // part of a running animal; Pivot is its joint
    }

    /// <summary>How a part of a running animal moves. The animal crosses the picture at an even pace; its parts swing on the beat of its
    /// stride, and what lies further along a part follows a little later, so legs fold and the tail and the back bend.</summary>
    internal sealed class InkLimb
    {
        internal float Crossings, Start, Far;   // crossings in one loop (or a part of one), the share it begins with, and the width it crosses
        internal int Strides;                   // whole strides in a loop
        internal float Beat, Swing, Lag, Lift;  // its place in the stride, how far it swings, how late its end follows (radians), its rise in the middle
    }

    /// <summary>Draws ink marks as one mesh from the shared ink sheet. The material moves them, so a frame of the slow motion costs no
    /// new mesh.</summary>
    [DisallowMultipleComponent, RequireComponent(typeof(CanvasRenderer))]
    internal sealed class InkSheet : MaskableGraphic
    {
        const float SheetSize = 2048f;
        IReadOnlyList<InkMark> _marks;
        Vector2 _origin;
        float _unit = 1f;
        Texture _sheet;
        bool _calm;

        public override Texture mainTexture => _sheet ? _sheet : Texture2D.blackTexture;

        internal static InkSheet Open(Transform parent, string name, Material material)
        {
            var sheet = HudUi.Inset(parent, name, 0, 0, 0, 0).gameObject.AddComponent<InkSheet>();
            sheet.raycastTarget = false; sheet.material = material;
            return sheet;
        }

        /// <summary>Takes the marks to draw. A calm sheet leaves out the flecks that drift through the picture.</summary>
        internal void Show(Texture ink, IReadOnlyList<InkMark> marks, bool calm = false) { _sheet = ink; _marks = marks; _calm = calm; SetAllDirty(); }

        /// <summary>Places the marks: the origin in this rect from its lower left, and the length of one unit.</summary>
        internal void Fit(Vector2 origin, float unit)
        {
            if (_origin == origin && _unit == unit) return;
            _origin = origin; _unit = unit; SetVerticesDirty();
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            if (canvas) canvas.additionalShaderChannels |= AdditionalCanvasShaderChannels.TexCoord1 | AdditionalCanvasShaderChannels.TexCoord2 | AdditionalCanvasShaderChannels.TexCoord3;
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (_marks == null || !_sheet) return;
            Vector2 corner = rectTransform.rect.min + _origin;
            foreach (var mark in _marks)
            {
                if (_calm && mark.Fleck && mark.Passes != 0 && !mark.Print) continue;
                if (mark.Path.Length == 1) Splash(mesh, mark, corner); else Ribbon(mesh, mark, corner);
            }
        }

        static Vector2 Sheet(float x, float y) => new Vector2(x / SheetSize, 1f - y / SheetSize);

        void Vertex(VertexHelper mesh, InkMark mark, Vector2 at, Vector2 uv, Vector2 fold = default, float along = 0)
        {
            var v = UIVertex.simpleVert;
            Vector2 pivot = rectTransform.rect.min + _origin + mark.Pivot * _unit, arm = at - pivot;
            v.position = pivot + new Vector2(arm.x, arm.y * mark.Squash); v.color = new Color(1, 1, 1, mark.Alpha);
            bool spark = mark.Spark || mark.Glow, own = spark || mark.Widens, runs = mark.Passes != 0 && mark.Path.Length > 1 && !own, travels = mark.Passes != 0 && !runs && !own;
            if (mark.Limb != null) { Limb(mesh, mark, v, arm, uv, along); return; }
            if (spark) fold = new Vector2(Mathf.Lerp(mark.From, mark.To, along), mark.Open);
            if (runs) fold = new Vector2(mark.Loads, mark.Bare + (mark.Loose ? 2 : 0)); else if (travels) fold = mark.Travel;
            v.uv0 = new Vector4(uv.x, uv.y, mark.Fixed ? 0 : mark.Print ? 5 : mark.Spark ? 6 : mark.Glow ? 7 : mark.Widens ? 8 : runs ? 3 : travels ? 2 : 1, mark.Passes);
            v.uv1 = new Vector4(mark.Thin, mark.Thick, mark.Hard, runs || travels || own ? mark.Start : mark.Drift);
            v.uv2 = new Vector4(arm.x, arm.y, mark.Turned, mark.Swaying + 1000 * mark.Turns);
            v.uv3 = new Vector4(mark.Squash, mark.Half, fold.x, fold.y);
            mesh.AddVert(v);
        }

        static void Limb(VertexHelper mesh, InkMark mark, UIVertex v, Vector2 arm, Vector2 uv, float along)
        {
            var limb = mark.Limb; float middle = 2 * along - 1;
            v.uv0 = new Vector4(uv.x, uv.y, 4, limb.Crossings);
            v.uv1 = new Vector4(mark.Thin, mark.Thick, mark.Hard, limb.Start);
            v.uv2 = new Vector4(arm.x, arm.y, limb.Far, limb.Strides);
            v.uv3 = new Vector4(1, limb.Beat - limb.Lag * along, limb.Swing, limb.Lift * (1 - 1.5f * middle * middle));
            mesh.AddVert(v);
        }

        void Splash(VertexHelper mesh, InkMark mark, Vector2 corner)
        {
            float high = mark.Width * _unit, wide = high * mark.Cut.width / mark.Cut.height, a = mark.Turn * Mathf.Deg2Rad;
            Vector2 centre = corner + mark.Path[0] * _unit, x = new Vector2(Mathf.Cos(a), Mathf.Sin(a)), y = new Vector2(-x.y, x.x);
            int n = mesh.currentVertCount;
            for (int i = 0; i < 4; i++)
            {
                float u = i == 1 || i == 2 ? 1 : 0, w = i > 1 ? 1 : 0;
                Vertex(mesh, mark, centre + x * ((u - .5f) * wide) + y * ((w - .5f) * high * (mark.Flip ? -1 : 1)),
                    mark.Glow ? new Vector2(2 * u - 1, 2 * w - 1) : Sheet(mark.Cut.x + 1 + u * (mark.Cut.width - 2), mark.Cut.yMax - 1 - w * (mark.Cut.height - 2)), mark.Winged ? y * ((w - .5f) * high) : default);
            }
            mesh.AddTriangle(n, n + 1, n + 2); mesh.AddTriangle(n, n + 2, n + 3);
        }

        static Vector2 At(Vector2[] p, float t)
        {
            float f = t * (p.Length - 1); int i = Mathf.Min((int)f, p.Length - 2); f -= i;
            if (p.Length == 2) return Vector2.Lerp(p[0], p[1], f);
            Vector2 b = p[i], c = p[i + 1], a = i > 0 ? p[i - 1] : 2 * b - c, d = i + 2 < p.Length ? p[i + 2] : 2 * c - b;
            return .5f * (2 * b + (c - a) * f + (2 * a - 5 * b + 4 * c - d) * (f * f) + (3 * b - a - 3 * c + d) * (f * f * f));
        }

        void Ribbon(VertexHelper mesh, InkMark mark, Vector2 corner)
        {
            int steps = mark.Path.Length == 2 ? 6 : 14 * (mark.Path.Length - 1);
            float length = 0; Vector2 last = At(mark.Path, 0);
            for (int i = 1; i <= steps; i++) { var next = At(mark.Path, i / (float)steps); length += (next - last).magnitude; last = next; }
            float gone = 0; last = At(mark.Path, 0);
            int n = mesh.currentVertCount;
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps; Vector2 at = At(mark.Path, t);
                gone += (at - last).magnitude; last = at;
                Vector2 way = (At(mark.Path, Mathf.Min(1, t + .01f)) - At(mark.Path, Mathf.Max(0, t - .01f))).normalized;
                Vector2 side = new Vector2(-way.y, way.x) * (.5f * mark.Width * _unit * (mark.Flip ? -1 : 1));
                float s = gone / Mathf.Max(1e-4f, length); side *= Mathf.Lerp(1f, mark.End, Mathf.SmoothStep(0, 1, s));
                float x = mark.Cut.x + 1 + s * (mark.Cut.width - 2);
                Vertex(mesh, mark, corner + at * _unit + side, Sheet(x, mark.Cut.y + 2), default, s);
                Vertex(mesh, mark, corner + at * _unit - side, Sheet(x, mark.Cut.yMax - 2), default, s);
                if (i == 0) continue;
                int k = n + 2 * i;
                mesh.AddTriangle(k - 2, k - 1, k); mesh.AddTriangle(k, k - 1, k + 1);
            }
        }
    }
}
