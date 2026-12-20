using System;
using System.Runtime.InteropServices;
using Roguehalla.Net;
using UnityEngine;
using UnityEngine.Rendering;

namespace Roguehalla.Client
{
    /// <summary>Bounded, batched ground relief for existing surface events. Coordinates in tile space.</summary>
    internal sealed partial class SurfaceStrokeBatch
    {
        // Three water arcs of eight three-point sections are the largest profile.
        const int MaxVertices = 72, MaxIndices = 252;
        const float Run = ArenaView.GroundSquash;
        const MeshUpdateFlags Flags = MeshUpdateFlags.DontRecalculateBounds |
            MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers;
        [StructLayout(LayoutKind.Sequential)]
        struct Vertex
        {
            public Vector3 Centre;
            public Color32 Color;
            public Vector3 Shape; // east, south, height in tiles
            public Vector4 Life; // birth, lifetime, fade, start scale
            public float EndScale;
            public Vector4 Motion; // terminal east, south, apex or lift, signed seconds
        }

        readonly Mesh mesh;
        readonly MeshRenderer renderer;
        readonly Vertex[] scratch = new Vertex[MaxVertices];
        readonly ushort[] local = new ushort[MaxIndices], draw, slots;
        readonly float[] birth, life, cx, cy, radius;
        readonly int[] counts, bindings;
        readonly SurfaceFxMesh ledger;
        readonly Func<float, float, SurfaceKind> surfaceAt;
        readonly int allocated;
        int limit, next, nv, ni;
        Vector2 centre;
        Color32 color;
        Vector4 clock;
        float endScale;
        internal int LastDrawn { get; private set; }

        /// <summary>Creates a single mesh batch. A missing shader leaves the caller on the original effects.</summary>
        internal SurfaceStrokeBatch(Transform parent, Material material, int capacity, int order,
            Func<float, float, SurfaceKind> lookup, SurfaceFxMesh marks)
        {
            ledger = marks;
            surfaceAt = lookup; allocated = capacity; limit = capacity;
            if (capacity < 1 || capacity * MaxVertices > 65535) throw new ArgumentOutOfRangeException(nameof(capacity));
            birth = new float[capacity]; life = new float[capacity]; cx = new float[capacity];
            cy = new float[capacity]; radius = new float[capacity]; counts = new int[capacity]; bindings = new int[capacity];
            draw = new ushort[capacity * MaxIndices]; slots = new ushort[capacity * MaxIndices];
            var go = new GameObject("Surface relief strokes"); go.transform.SetParent(parent, false);
            mesh = new Mesh { name = "Surface relief strokes" }; mesh.MarkDynamic();
            mesh.SetVertexBufferParams(capacity * MaxVertices,
                new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
                new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 3),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.Float32, 4),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord2, VertexAttributeFormat.Float32, 1),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord3, VertexAttributeFormat.Float32, 4));
            mesh.SetIndexBufferParams(capacity * MaxIndices, IndexFormat.UInt16);
            mesh.subMeshCount = 1;
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 100000f);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            renderer = go.AddComponent<MeshRenderer>(); renderer.sharedMaterial = material;
            renderer.sortingOrder = order; renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false; renderer.enabled = false;
        }

        internal void SetLimit(int value)
        {
            value = Mathf.Clamp(value, 0, allocated);
            if (value == limit) return;
            limit = value; Clear();
        }
        internal void Clear() { Array.Clear(counts, 0, counts.Length); next = 0; LastDrawn = 0; renderer.enabled = false; }
        internal void Dispose()
        {
            SurfaceFxMesh.Release(mesh);
            if (renderer) SurfaceFxMesh.Release(renderer.gameObject);
        }

        // Grow a verified rectangle from the contact cell. Reject triangles
        // reaching past that rectangle at either extreme of a growing mark.
        // The stroke can break at a bank, with no new ripple on the far side.
        Rect support;
        readonly bool[] inside = new bool[MaxVertices];
        bool Safe(Vector2 p, float r, SurfaceKind expected)
        {
            if (surfaceAt == null || !(r >= 0 && r <= 12)) return false;
            float x = p.x, y = -p.y / Run;
            int col = Mathf.FloorToInt(x), row = Mathf.FloorToInt(y);
            bool Fits(int i, int j) => surfaceAt((i + .5f) * 32f, (j + .5f) * 32f) == expected;
            if (!Fits(col, row)) return false;
            int left = col, right = col, top = row, bottom = row;
            while (left > Mathf.FloorToInt(x - r) && Fits(left - 1, row)) left--;
            while (right < Mathf.FloorToInt(x + r) && Fits(right + 1, row)) right++;
            bool Strip(int j)
            {
                for (int i = left; i <= right; i++) if (!Fits(i, j)) return false;
                return true;
            }
            while (top > Mathf.FloorToInt(y - r) && Strip(top - 1)) top--;
            while (bottom < Mathf.FloorToInt(y + r) && Strip(bottom + 1)) bottom++;
            support = Rect.MinMaxRect(left - x, top - y, right + 1 - x, bottom + 1 - y);
            return true;
        }

        void Begin(Vector2 p, Color32 col, float at, float duration, float fade, float g0, float g1)
        {
            centre = p; color = col; clock = new Vector4(at, duration, fade, g0);
            endScale = g1; nv = ni = 0;
        }
        int Point(Vector2 q, float height, float opacity, float light)
        {
            if (nv >= MaxVertices) throw new InvalidOperationException("Stroke vertex budget exceeded");
            byte channel(byte b) => (byte)Mathf.Clamp(Mathf.RoundToInt(b * light), 0, 255);
            var c = new Color32(channel(color.r), channel(color.g), channel(color.b),
                (byte)Mathf.Clamp(Mathf.RoundToInt(color.a * opacity), 0, 255));
            int k = nv++;
            inside[k] = support.Contains(q * Mathf.Max(clock.w, endScale));
            scratch[k] = new Vertex { Centre = new Vector3(centre.x, centre.y, 0), Color = c,
                Shape = new Vector3(q.x, q.y, height), Life = clock, EndScale = endScale };
            return k;
        }
        void Tri(int a, int b, int c)
        {
            if (!inside[a] || !inside[b] || !inside[c]) return;
            if (ni + 3 > MaxIndices) throw new InvalidOperationException("Stroke index budget exceeded");
            local[ni++] = (ushort)a; local[ni++] = (ushort)b; local[ni++] = (ushort)c;
        }
        // Three vertices across each stroke create a low ridge, with tapered, irregular ends.
        void Row(Vector2 q, Vector2 normal, float width, float height, float opacity, float light, ref int previous)
        {
            int k = Point(q-normal*width, .001f, opacity*.60f, light*.80f);
            Point(q, height, opacity, light);
            Point(q+normal*width, .001f, opacity*.68f, light*.92f);
            if (previous >= 0)
            {
                Tri(previous, k, previous+1); Tri(previous+1, k, k+1);
                Tri(previous+1, k+1, previous+2); Tri(previous+2, k+1, k+2);
            }
            previous = k;
        }
        static float Taper(float t) => Mathf.Max(.06f, Mathf.Sin(t * Mathf.PI));
        bool Commit(float bound)
        {
            // When all detailed slots are occupied, let the existing atlas take this
            // event. Reusing an occupied relief slot cannot silently erase a live mark.
            if (ledger.Capacity == 0 || ni == 0) return false;
            int slot = next;
            int skipped = 0;
            while (counts[slot] > 0 && ledger.Owns(bindings[slot], slot))
            {
                if (++skipped == limit) return false;
                slot = (slot + 1) % limit;
            }
            float reach = bound * Mathf.Max(clock.w, endScale) + .1f;
            bindings[slot] = ledger.AddStroke(slot, centre, reach, clock.x, clock.y);
            if (bindings[slot] < 0) return false;
            next = (slot + 1) % limit;
            int offset = slot * MaxVertices;
            mesh.SetVertexBufferData(scratch, 0, offset, nv, 0, Flags);
            for (int i=0; i<ni; i++) slots[slot*MaxIndices+i] = (ushort)(offset+local[i]);
            counts[slot] = ni; birth[slot] = clock.x; life[slot] = clock.y;
            cx[slot] = centre.x; cy[slot] = centre.y; radius[slot] = reach;
            return true;
        }

        internal bool Ring(Vector2 p, float extent, WaterReaction reaction, Color32 col, float at, WaterSpec spec)
        {
            if (limit == 0) return false;
            float g = Mathf.Max(spec.SizeFrom, spec.SizeTo), r = extent*.41f;
            var surface = reaction == WaterReaction.Bog ? SurfaceKind.Bog : SurfaceKind.ShallowWater;
            if (!Safe(p, extent*.47f*g+.08f, surface)) return false;
            Begin(p,col,at,spec.Life,spec.Life*.85f,spec.SizeFrom,spec.SizeTo);
            bool bog = reaction == WaterReaction.Bog;
            for (int arc=0; arc<3; arc++)
            {
                int prev=-1;
                for (int i=0; i<=7; i++)
                {
                    float t=i/7f, a=(arc*120f+8f+t*(bog?96f:104f))*Mathf.Deg2Rad;
                    var n = new Vector2(Mathf.Cos(a),Mathf.Sin(a));
                    float uneven = 1f+.035f*Mathf.Sin(a*5f+.6f);
                    Row(n*(r*uneven),n,extent*(bog ? .035f : .014f)*Taper(t),
                        bog ? .014f : .008f, Taper(t)*.92f, .96f+.07f*Mathf.Sin(a*3f), ref prev);
                }
            }
            return Commit(extent*.47f);
        }

        // A broken rim on a bubble, three narrow droplets on a splash and
        // a pale, low fan under disturbed water. All use the original birth times.
        internal bool Accent(Vector2 p, float extent, WaterReaction reaction, int cell,
            Color32 col, float at, WaterSpec spec, Vector2 direction = default, bool right = false)
        {
            if (limit == 0) return false;
            var floor = reaction == WaterReaction.Bog ? SurfaceKind.Bog : SurfaceKind.ShallowWater;
            if (direction.sqrMagnitude > .5f && (cell == SurfaceFxAtlas.Splash || cell == SurfaceFxAtlas.Glow))
                return Pool(p, direction.normalized, right, floor, extent, at, spec);
            if (!Safe(p, extent * .55f * Mathf.Max(spec.SizeFrom, spec.SizeTo) + .08f, floor)) return false;
            Begin(p, col, at, spec.Life, spec.Life * .85f, spec.SizeFrom, spec.SizeTo);
            float turn = Mathf.Repeat(p.x * .742f + p.y * .615f, 1f) * Mathf.PI * 2;
            if (cell == SurfaceFxAtlas.Splash)
            {
                for (int i = 0; i < 3; i++)
                {
                    int prev = -1;
                    float angle = turn + i * 2.23f;
                    var axis = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                    var cross = new Vector2(-axis.y, axis.x);
                    for (int j = 0; j < 4; j++)
                    {
                        float t = j / 3f, bulge = Taper(t);
                        Row(axis * (extent * (.10f + t * (.32f - i * .04f))), cross,
                            extent * .056f * bulge, extent * (.01f + t * .1f), bulge * .72f, 1, ref prev);
                    }
                }
            }
            else if (cell == SurfaceFxAtlas.Bubble)
            {
                int last = -1;
                for (int j = 0; j <= 9; j++)
                {
                    float a = turn + j * .57f;
                    var n = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                    float fat = Taper(j / 9f);
                    Row(n * (extent * .34f), n, extent * .1f * fat, .016f, fat, .9f + n.y * .15f, ref last);
                }
            }
            else if (cell == SurfaceFxAtlas.Glow || cell == SurfaceFxAtlas.Smudge)
            {
                int heart = Point(Vector2.zero, .01f, .60f, .9f);
                int prior = -1;
                for (int j = 0; j <= 12; j++)
                {
                    float a = turn + j * Mathf.PI / 6;
                    float length = extent * (.4f + Mathf.Sin(a * 5) * .035f);
                    int edge = Point(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * length, .001f, 0f, .64f);
                    if (prior != -1) Tri(heart, prior, edge);
                    prior = edge;
                }
            }
            else return false;
            return Commit(extent * .52f);
        }

        internal bool Wake(Vector2 p, Vector2 direction, float size, WaterReaction reaction,
            Color32 col, float at, WaterSpec spec)
        {
            if (limit == 0 || direction.sqrMagnitude < .5f) return false;
            float g = Mathf.Max(spec.SizeFrom, spec.SizeTo);
            var surface = reaction == WaterReaction.Bog ? SurfaceKind.Bog : SurfaceKind.ShallowWater;
            if (!Safe(p, 1.8f*size*g+.1f, surface)) return false;
            Begin(p,col,at,spec.Life,spec.Life*.8f,spec.SizeFrom,spec.SizeTo);
            bool bog = reaction == WaterReaction.Bog;
            Vector2 lateral = new Vector2(-direction.y, direction.x);
            int arms = bog ? 1 : 2;
            for (int arm = 0; arm < arms; arm++)
            {
                // Vary the crest with the place it was shed. Strands peel away from
                // the feet and split into foam, leaving the middle of the wake clear.
                float seed = Salt(p, arm == 1);
                Vector2 side = lateral * (arm == 0 ? -1 : 1);
                float swell = .3f + .15f * seed;
                int prev = -1;
                for (int i = 0; i <= 7; i++)
                {
                    float t = i / 7f;
                    float crease = Mathf.Sin(t * Mathf.PI);
                    float spread = bog ? .047f * crease : .127f + swell * t + crease * (.126f - .054f * seed);
                    float reach = (.16f + .94f * t) * (.86f + .23f * seed);
                    var q = (side * spread - direction * reach) * size;
                    float width = (bog ? .128f : .064f) * size * Taper(t);
                    float ink = Taper(t) * (bog ? .73f : .34f + .15f * seed);
                    Row(q, side, width, .012f, ink, .89f, ref prev);
                }
                if (bog) continue;
                prev = -1;
                for (int i = 0; i < 3; i++)
                {
                    float t = .37f + .22f * seed + i * .135f;
                    var q = (side * (.341f + swell * t) - direction * t) * size;
                    float taper = i == 1 ? 1 : .15f;
                    Row(q, side, size * .045f * taper, .006f, .36f * taper, .98f, ref prev);
                }
            }
            return Commit(1.3f*size);
        }

        internal bool Print(Vector2 p, Vector2 d, float len, float wid, PrintStyle style,
            SurfaceKind surface, Color32 col, float at, float duration, float fade, bool right, Vector2 travel = default)
        {
            if (limit == 0 || d.sqrMagnitude < .5f || style == PrintStyle.None) return false;
            if (style == PrintStyle.Grass)
                return PressMoving(p, d.normalized, len / 1.7f, style, surface, at, duration, fade, right, travel);
            if (style == PrintStyle.Sand || style == PrintStyle.Mud)
                return PressMoving(p, d.normalized, len / .9f, style, surface, at, duration, fade, right, travel);
            float bound = Mathf.Sqrt(len*len+wid*wid)*.55f;
            if (!Safe(p,bound+.06f,surface)) return false;
            // Indigo settles into snow. Warm clay and olive stay below the boot.
            // Mesh COLOR is linear. A wet heel in shadow needs its own dark core
            // underneath the bright water edge, including on the darker banks.
            bool wet = style == PrintStyle.Wet;
            if (wet) col = new Color32(2, 4, 7, col.a);
            if (style == PrintStyle.Snow) col = new Color32(17, 35, 61, col.a);
            if (style == PrintStyle.Ash && surface == SurfaceKind.Basalt) col = new Color32(78, 63, 61, 99);
            Begin(p,col,at,duration,fade,1,1);
            float handed = right ? 1f : -1f;
            float wash = Mathf.Repeat(p.x * .321f - p.y * .183f + (right ? .38f : .05f), 1);
            var across = new Vector2(-d.y,d.x);
            d = (d + across * (handed * (.053f + .112f * wash))).normalized;
            var side = new Vector2(-d.y,d.x) * handed;
            if (style == PrintStyle.Ash)
            {
                for (int strand=0;strand<3;strand++)
                {
                    int prev=-1;
                    for (int i=0;i<=4;i++)
                    {
                        float t=i/4f, s=(strand-1)*wid*.19f + wid*.065f*Mathf.Sin(t*3.14f+strand+wash);
                        var q=d*((t-.5f)*len*(.61f+wash*.19f-strand*.11f))+side*s;
                        Row(q,side,wid*(.071f-strand*.012f)*Taper(t),.009f,Taper(t)*.62f,.78f+wash*.1f,ref prev);
                    }
                }
            }
            else
            {
                // Mirrored heel, narrowing instep and split toe. The step
                // stays centred on the delivered foot. Only its ink varies.
                len *= .72f + .08f * wash;
                wid *= .68f + .08f * wash;
                int prev = -1;
                void Band(float along, float acrossSole, float size, float weight, float dye)
                {
                    Row(d*(along*len) + side*(acrossSole*wid), side, wid*size, .012f,
                        wet ? Mathf.Min(1f, weight * 1.36f) : weight, dye * (.86f + .19f * wash), ref prev);
                }
                Band(-.46f, .018f, .115f, .31f, .84f);
                Band(-.39f, .012f, .255f, .73f, .91f);
                Band(-.24f, .024f, .235f, .66f, .82f);
                Band(-.17f, .054f, .15f, .23f, .91f);
                prev = -1;
                Band(-.115f, .095f, .125f, .16f, .88f);
                Band(.022f, .049f, .246f, .49f, .84f);
                Band(.18f, -.02f, .328f, .73f, .88f);
                Band(.33f, -.06f, .288f, .59f, 1.08f);
                Band(.409f, -.108f, .174f, .39f, 1.16f);
                Band(.462f, -.16f, .055f, .12f, 1.1f);
                prev = -1;
                Band(.14f, .353f, .019f, .12f, .83f);
                Band(.197f, .356f, .033f, .38f, .88f);
                Band(.28f, .302f, .017f, .16f, .94f);
                if (wet)
                {
                    // Water left by a dry-ground step catches a broken, muted
                    // edge light. It stays on this sole and fades with its ink.
                    color = new Color32(93, 111, 116, (byte)(col.a * .36f));
                    void DampEdge(float along, float lateral, float width, float opacity)
                    {
                        Row(d * (along * len) + side * (lateral * wid), side,
                            wid * width, .015f, opacity, .91f + .06f * wash, ref prev);
                    }
                    prev = -1;
                    DampEdge(.16f, .259f, .010f, .25f);
                    DampEdge(.25f, .225f, .080f, .82f);
                    DampEdge(.35f, .133f, .012f, .27f);
                    prev = -1;
                    DampEdge(-.43f, -.092f, .009f, .23f);
                    DampEdge(-.35f, -.163f, .074f, .71f);
                    DampEdge(-.24f, -.176f, .011f, .22f);
                }
            }
            return Commit(bound);
        }

        internal void Flush(float now, Vector4 view, bool cull)
        {
            int n=0, visible=0;
            for (int slot=0;slot<limit;slot++)
            {
                if (counts[slot]==0) continue;
                if (!ledger.Owns(bindings[slot], slot) || now >= birth[slot]+life[slot])
                {
                    counts[slot] = 0;
                    continue;
                }
                if (now < birth[slot]) continue;
                float r=radius[slot];
                if (cull && (cx[slot]+r<view.x || cy[slot]+r<view.y || cx[slot]-r>view.z || cy[slot]-r>view.w)) continue;
                Array.Copy(slots,slot*MaxIndices,draw,n,counts[slot]); n+=counts[slot]; visible++;
            }
            LastDrawn=visible; renderer.enabled=n>0;
            if (n==0) return;
            mesh.SetIndexBufferData(draw,0,0,n,Flags);
            mesh.SetSubMesh(0,new SubMeshDescriptor(0,n,MeshTopology.Triangles) { bounds=mesh.bounds },Flags);
        }
    }
}
