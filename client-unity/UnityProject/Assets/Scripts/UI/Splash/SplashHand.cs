using System.Collections.Generic;
using Roguehalla.Net;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>How one region paints: its six colours, the pose taken from the champion's own attack, and the marks of the brush.</summary>
    internal sealed class SplashHand
    {
        // Colours. Ink is near black, Deep the region's dark, Body its one bright colour, Light the second, Paper the bare ground.
        internal const int Ink = 0, Deep = 1, Body = 2, Light = 3, Paper = 4, Accent = 5;
        internal readonly Color[] Colours;
        internal readonly Vector4[] Palette = new Vector4[6];

        internal WeaponId Weapon;
        internal InkMove Move;
        /// <summary>The live figure: its height in the model's metres, the share of the picture it fills, and the way it faces (degrees).</summary>
        internal float Metres, Tall, Facing = 78f;
        /// <summary>The painted moment: which of the three blows, the frame of it, the view, and where the painting hangs.</summary>
        internal int Blow; internal float Frame, View, Tilt, Lean, Lens = 42f, Span = 2.5f; internal Vector2 Middle = new Vector2(.1f, .95f);
        internal Vector2 Centre; internal float Size; internal bool Mirror;
        /// <summary>Direction of the brush over the painted figure and how far its hairs drag; then the levels at which deep, bright and light begin.</summary>
        internal Vector2 Flow; internal float Drag; internal Vector4 Tones;
        /// <summary>The wash: centre and size, then its form (stretch, seed, light heart).</summary>
        internal Rect Wash; internal Vector4 Form;
        internal float Bare;
        internal readonly List<InkMark> Back = new List<InkMark>(), Mid = new List<InkMark>(), Front = new List<InkMark>();

        SplashHand(params int[] rgb)
        {
            Colours = new Color[6];
            for (int i = 0; i < 6; i++)
            {
                Colours[i] = new Color32((byte)(rgb[i] >> 16), (byte)(rgb[i] >> 8), (byte)rgb[i], 255);
                Palette[i] = Colours[i].linear;
            }
        }

        // The sheet's rows and cells, in pixels from its upper left (tools/art/splash/paint.py).
        internal const int Sweep = 0, Written = 1, Dry = 2, Line = 3;
        const int Burst = 0, Drops = 1, Drips = 2;
        static Rect Row(int row) => new Rect(0, row * 256, 2048, 256);
        static Rect Cell(int cell) => new Rect(cell % 2 * 512, 1024 + cell / 2 * 512, 512, 512);
        static Rect Leaf(int k) => new Rect(512 + k % 2 * 256, 1536 + k / 2 * 128, 256, 128);
        internal static Rect Name(int faction) => new Rect(1024, 1024 + 204 * faction, 1024, 204);

        internal static InkMark Stroke(int row, int thin, int thick, float width, float start, float time, float end, params float[] xy)
        {
            var path = new Vector2[xy.Length / 2];
            for (int i = 0; i < path.Length; i++) path[i] = new Vector2(xy[2 * i], xy[2 * i + 1]);
            return new InkMark { Cut = Row(row), Path = path, Width = width, Thin = thin, Thick = thick, Start = start, Time = time, End = end };
        }

        /// <summary>A stroke along part of a circle, from one angle to another in degrees.</summary>
        static InkMark Ring(int row, int thin, int thick, float width, float start, float time, float end, float x, float y, float radius, float from, float to)
        {
            var xy = new float[14];
            for (int i = 0; i < 7; i++)
            {
                float a = Mathf.Lerp(from, to, i / 6f) * Mathf.Deg2Rad;
                xy[2 * i] = x + radius * Mathf.Cos(a); xy[2 * i + 1] = y + radius * Mathf.Sin(a);
            }
            return Stroke(row, thin, thick, width, start, time, end, xy);
        }

        static InkMark Splash(int cell, int thin, int thick, float x, float y, float size, float turn, float start, bool flip = false) =>
            new InkMark { Cut = Cell(cell), Path = new[] { new Vector2(x, y) }, Width = size, Turn = turn, Thin = thin, Thick = thick, Start = start, Time = .16f, Flip = flip };

        static InkMark Dab(int k, int thin, int thick, float x, float y, float size, float turn, float start, float drift = 0) =>
            new InkMark { Cut = Leaf(k), Path = new[] { new Vector2(x, y) }, Width = size, Turn = turn, Thin = thin, Thick = thick, Start = start, Time = .06f, Drift = drift };

        static readonly SplashHand[] All = new SplashHand[5];
        internal static SplashHand Of(int faction) => All[faction] ??= Make(faction);

        static SplashHand Make(int faction)
        {
            switch (faction)
            {
                case 0: return Fire();
                case 1: return Haunted();
                case 2: return Plague();
                case 3: return Frost();
                default: return Holy();
            }
        }

        List<InkMark> _title;
        /// <summary>The written name on its black stroke. One unit is the width of the name.</summary>
        internal List<InkMark> Title(int faction)
        {
            if (_title != null) return _title;
            _title = new List<InkMark>
            {
                Stroke(Dry, Body, Body, .16f, .40f, .18f, 1f, -.60f, .110f, .0f, .125f, .62f, .150f),
                Stroke(Sweep, Ink, Ink, .47f, .44f, .20f, 1f, -.62f, -.075f, .0f, -.055f, .68f, -.03f)
            };
            _title.Add(new InkMark { Cut = Name(faction), Path = new[] { new Vector2(0, .012f) }, Width = .2f, Thin = Light, Thick = Paper, Start = .62f, Written = true, Hard = .2f });
            return _title;
        }

        // Eldra: one great curved sweep over everything, vermilion running into gold, black where the brush was full; embers fly off its end.
        static SplashHand Fire()
        {
            var h = new SplashHand(0x160a10, 0x7d0d1c, 0xf23a17, 0xffb41f, 0xfdf0d2, 0xffe58a)
            {
                Weapon = WeaponId.Axe, Move = InkMove.Axe, Metres = 1.83f, Tall = .86f,
                Blow = 0, Frame = 9.4f, View = 115, Tilt = -12, Lean = 6, Lens = 46, Span = 2.55f, Middle = new Vector2(-.34f, 1.08f), Mirror = true,
                Centre = new Vector2(.55f, .48f), Size = 1.48f,
                Flow = new Vector2(.8f, .6f), Drag = .22f, Tones = new Vector4(.50f, .64f, .82f, .72f),
                Wash = new Rect(.27f, .49f, 1.62f, .98f), Form = new Vector4(1.4f, 1.1f, 3.1f, -.26f), Bare = .6f
            };
            // The blow: from behind the shoulder, over, down, and out under her own feet.
            h.Back.Add(Stroke(Sweep, Deep, Ink, .36f, .02f, .30f, .62f, .18f, .76f, .56f, .98f, .92f, .96f, 1.06f, .60f, .92f, .20f, .56f, .02f, .02f, -.03f, -.62f, .03f));
            h.Back.Add(Stroke(Sweep, Light, Body, .27f, .09f, .30f, .45f, .22f, .72f, .54f, .86f, .84f, .88f, .97f, .58f, .85f, .24f, .54f, .07f, .04f, .025f, -.50f, .09f));
            h.Back.Add(Stroke(Dry, Accent, Light, .09f, .20f, .22f, .5f, .78f, .93f, .90f, .74f, .905f, .46f, .77f, .23f, .52f, .11f));
            h.Back.Add(Splash(Burst, Light, Body, -.50f, .06f, .24f, 176, .38f, true));
            h.Mid.Add(Splash(Drops, Light, Body, .80f, .46f, .40f, 40, .42f));
            for (int i = 0; i < 9; i++)
                h.Front.Add(Dab(i % 8, Light, Body, -.40f + .165f * i, .16f + .41f * ((i * 5) % 9) / 9f + .25f * (i % 2), .020f + .010f * (i % 3), 35 + 47 * i, .5f + .02f * i, .1f + i * .37f));
            return h;
        }

        // Varr: one bleeding cut from above, violet into black, and a broken ring of runes behind the head.
        static SplashHand Haunted()
        {
            var h = new SplashHand(0x0b0815, 0x3a1680, 0x8b45f2, 0xd6b4ff, 0xefe8ff, 0xe0244a)
            {
                Weapon = WeaponId.Sword, Move = InkMove.Sword, Metres = 1.93f, Tall = .87f,
                Blow = 2, Frame = 13, View = 45, Tilt = -14, Lean = -10, Lens = 45, Span = 2.6f, Middle = new Vector2(.12f, .98f),
                Centre = new Vector2(.50f, .46f), Size = 1.34f,
                Flow = new Vector2(.95f, .3f), Drag = .26f, Tones = new Vector4(.50f, .64f, .82f, .85f),
                Wash = new Rect(.27f, .49f, 1.62f, .98f), Form = new Vector4(1.3f, 1.1f, 9.4f, -.26f), Bare = .6f
            };
            h.Back.Add(Stroke(Sweep, Deep, Ink, .36f, .02f, .22f, .8f, .80f, 1.20f, .85f, .70f, .80f, .20f, .83f, -.12f));
            h.Back.Add(Stroke(Dry, Light, Body, .24f, .12f, .22f, .7f, .84f, 1.18f, .89f, .70f, .84f, .10f));
            h.Back.Add(Stroke(Line, Accent, Accent, .045f, .20f, .20f, .6f, .70f, 1.12f, .74f, .66f, .71f, .22f));
            h.Back.Add(Splash(Drips, Deep, Ink, .82f, .24f, .52f, 0, .34f));
            // The broken ring of runes behind his head: three arcs that do not meet, with signs between them.
            h.Back.Add(Ring(Written, Body, Deep, .085f, .16f, .16f, .8f, 0, .70f, .37f, 205, 95));
            h.Back.Add(Ring(Written, Body, Deep, .085f, .22f, .12f, .8f, 0, .70f, .37f, 80, 5));
            h.Back.Add(Ring(Line, Light, Body, .05f, .26f, .14f, .6f, 0, .70f, .29f, 175, 60));
            for (int i = 0; i < 8; i++)
            {
                float a = (200 - 27 * i) * Mathf.Deg2Rad;
                h.Back.Add(Dab(i, Light, Body, .455f * Mathf.Cos(a), .70f + .455f * Mathf.Sin(a), .028f, 200 - 27 * i + (i % 2 == 0 ? 90 : 25), .30f + .02f * i));
            }
            h.Back.Add(Stroke(Dry, Ink, Ink, .13f, .16f, .20f, .8f, -.50f, .02f, .0f, .0f, .62f, .02f));
            h.Mid.Add(Splash(Drops, Body, Deep, .74f, .56f, .42f, 90, .42f));
            for (int i = 0; i < 6; i++)
                h.Front.Add(Dab((i * 3) % 8, Light, Body, -.36f + .22f * i, .20f + .40f * ((i * 4) % 7) / 7f, .014f + .006f * (i % 3), 80 + 12 * i, .5f + .02f * i, .2f + i * .41f));
            return h;
        }

        // Moss: long strokes like bamboo, and one line drawn straight across the picture: the arrow's.
        static SplashHand Plague()
        {
            var h = new SplashHand(0x0a1511, 0x0b5a3f, 0x2fb857, 0xc0ee42, 0xf1f5d3, 0xe6d34a)
            {
                Weapon = WeaponId.Bow, Move = InkMove.Bow, Metres = 1.62f, Tall = .82f,
                Blow = 0, Frame = 13, View = 120, Tilt = -10, Lean = 4, Lens = 42, Span = 2.3f, Middle = new Vector2(-.08f, .86f), Mirror = true,
                Centre = new Vector2(.54f, .46f), Size = 1.36f,
                Flow = new Vector2(.95f, .3f), Drag = .22f, Tones = new Vector4(.50f, .63f, .80f, .75f),
                Wash = new Rect(.27f, .49f, 1.62f, .98f), Form = new Vector4(1.6f, 1.1f, 5.7f, -.26f), Bare = .6f
            };
            h.Back.Add(Stroke(Line, Deep, Ink, .19f, .02f, .20f, .9f, .82f, -.10f, .85f, .50f, .93f, 1.22f));
            h.Back.Add(Stroke(Line, Body, Deep, .14f, .06f, .20f, .9f, .98f, -.10f, .97f, .50f, 1.02f, 1.22f));
            h.Back.Add(Stroke(Line, Deep, Ink, .13f, .10f, .20f, .9f, -.44f, -.10f, -.43f, .50f, -.36f, 1.22f));
            h.Back.Add(Stroke(Line, Light, Body, .10f, .14f, .20f, .9f, -.30f, -.10f, -.31f, .46f, -.27f, 1.10f));
            h.Back.Add(Stroke(Line, Light, Body, .09f, .16f, .20f, .9f, .60f, 1.20f, .62f, .60f, .58f, .10f));
            for (int i = 0; i < 8; i++)
                h.Back.Add(Dab(i, Body, i % 3 == 0 ? Ink : Deep, i < 4 ? -.42f + .07f * i : .70f + .085f * (i - 4), .93f - .055f * (i % 4), .075f, i < 4 ? -28 - 14 * i : -150 + 16 * i, .30f + .02f * i));
            h.Back.Add(Stroke(Dry, Ink, Ink, .12f, .16f, .20f, .8f, -.50f, .02f, .0f, .0f, .62f, .02f));
            h.Mid.Add(Stroke(Line, Ink, Ink, .035f, .44f, .10f, .7f, -.55f, .555f, .25f, .60f, 1.06f, .655f));
            h.Mid.Add(Splash(Burst, Light, Body, .92f, .66f, .34f, 4, .52f));
            for (int i = 0; i < 7; i++)
                h.Front.Add(Dab((i * 3) % 8, Light, Body, -.40f + .21f * i, .18f + .46f * ((i * 3) % 7) / 7f, .022f + .008f * (i % 3), -30 + 41 * i, .5f + .02f * i, .15f + i * .39f));
            return h;
        }

        // Torven: short strokes, straight and angular, splintering outward from where the shield strikes.
        static SplashHand Frost()
        {
            var h = new SplashHand(0x0a1026, 0x143c9e, 0x1f7ff5, 0x9cebff, 0xffffff, 0xe9fbff)
            {
                Weapon = WeaponId.Shield, Move = InkMove.Shield, Metres = 2.11f, Tall = .89f,
                Blow = 0, Frame = 10, View = 40, Tilt = -12, Lean = -8, Lens = 45, Span = 2.6f, Middle = new Vector2(.15f, 1.05f),
                Centre = new Vector2(.50f, .46f), Size = 1.32f,
                Flow = new Vector2(.97f, .24f), Drag = .22f, Tones = new Vector4(.52f, .66f, .82f, .72f),
                Wash = new Rect(.27f, .49f, 1.62f, .98f), Form = new Vector4(1.5f, 1.1f, 7.7f, -.26f), Bare = .5f
            };
            float hx = .72f, hy = .60f;
            for (int i = 0; i < 13; i++)
            {
                float turn = (-62 + 27.7f * i + 9 * ((i * 5) % 3)) * Mathf.Deg2Rad, near = .16f + .05f * (i % 3), far = .56f + .22f * ((i * 7) % 4) / 3f;
                Vector2 way = new Vector2(Mathf.Cos(turn), Mathf.Sin(turn));
                int thin = i % 3 == 0 ? Body : i % 3 == 1 ? Paper : Deep, thick = i % 3 == 0 ? Deep : i % 3 == 1 ? Light : Ink;
                h.Back.Add(Stroke(i % 2 == 0 ? Sweep : Written, thin, thick, i % 3 == 2 ? .19f : .12f, .02f + .02f * i, .12f, .35f,
                    hx + way.x * near, hy + way.y * near, hx + way.x * far, hy + way.y * far));
            }
            h.Back.Add(Stroke(Sweep, Deep, Ink, .13f, .16f, .20f, .7f, -.52f, .05f, .05f, .0f, .62f, .02f));
            for (int i = 0; i < 6; i++)
                h.Mid.Add(Dab(i, i % 2 == 0 ? Paper : Light, i % 2 == 0 ? Light : Body, hx + .33f * Mathf.Cos(i * .52f - 1f), hy + .40f * Mathf.Sin(i * .52f - 1f), .06f, i * 30 - 57, .48f + .01f * i));
            for (int i = 0; i < 7; i++)
                h.Front.Add(Dab((i * 3) % 8, Paper, Light, -.40f + .21f * i, .18f + .46f * ((i * 3) % 7) / 7f, .018f + .007f * (i % 3), 20 + 63 * i, .5f + .02f * i, .15f + i * .39f));
            return h;
        }

        // Solvi: a ring of sun drawn in one breath behind her head, and a curl of sand rising from her feet.
        static SplashHand Holy()
        {
            var h = new SplashHand(0x1d1018, 0x8c4a0c, 0xf4a81b, 0xffe07a, 0xfff8e0, 0x12b5a8)
            {
                Weapon = WeaponId.Wand, Move = InkMove.Wand, Metres = 2.30f, Tall = .92f,
                Blow = 0, Frame = 10, View = 60, Tilt = -14, Lean = -8, Lens = 46, Span = 2.8f, Middle = new Vector2(.1f, 1.12f),
                Centre = new Vector2(.54f, .46f), Size = 1.38f,
                Flow = new Vector2(.95f, .3f), Drag = .24f, Tones = new Vector4(.54f, .68f, .84f, .78f),
                Wash = new Rect(.27f, .49f, 1.62f, .98f), Form = new Vector4(1.5f, 1.1f, 12.7f, -.26f), Bare = .5f
            };
            h.Back.Add(Ring(Sweep, Ink, Ink, .22f, .02f, .26f, .5f, 0, .66f, .40f, 225, -60));
            h.Back.Add(Ring(Sweep, Light, Body, .11f, .08f, .26f, .6f, 0, .66f, .27f, 205, -120));
            h.Back.Add(Stroke(Dry, Body, Deep, .18f, .12f, .28f, .4f, -.50f, .06f, .10f, .0f, .70f, .08f, 1.00f, .40f, .92f, .78f, .66f, .84f, .56f, .66f));
            h.Back.Add(Stroke(Line, Accent, Accent, .05f, .20f, .28f, .6f, -.50f, .16f, .10f, .08f, .62f, .16f, .88f, .42f, .82f, .70f));
            h.Mid.Add(Splash(Drops, Light, Body, .86f, .56f, .46f, 40, .44f));
            for (int i = 0; i < 8; i++)
                h.Front.Add(Dab((i * 3) % 8, Light, i == 3 ? Accent : Body, -.40f + .18f * i, .16f + .44f * ((i * 3) % 7) / 7f, .014f + .006f * (i % 3), 15 + 23 * i, .5f + .02f * i, .15f + i * .39f));
            return h;
        }
    }
}
