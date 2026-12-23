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
        internal int Blow; internal float Frame, View, Tilt, Lean;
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

        internal static InkMark Stroke(int row, int thin, int thick, float width, float start, float time, params float[] xy)
        {
            var path = new Vector2[xy.Length / 2];
            for (int i = 0; i < path.Length; i++) path[i] = new Vector2(xy[2 * i], xy[2 * i + 1]);
            return new InkMark { Cut = Row(row), Path = path, Width = width, Thin = thin, Thick = thick, Start = start, Time = time };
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
                Stroke(Sweep, Ink, Ink, .40f, .40f, .20f, -.60f, -.035f, .0f, -.015f, .66f, .015f),
                Stroke(Dry, Body, Body, .10f, .52f, .18f, -.50f, .150f, .0f, .152f, .56f, .165f)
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
                Blow = 0, Frame = 8, View = 58, Tilt = -10, Centre = new Vector2(.50f, .50f), Size = 1.42f,
                Flow = new Vector2(.6f, .8f), Drag = .10f, Tones = new Vector4(.52f, .66f, .84f, .55f),
                Wash = new Rect(.22f, .52f, 1.7f, 1.12f), Form = new Vector4(1.6f, 1.1f, 3.1f, -.18f), Bare = .8f
            };
            h.Back.Add(Stroke(Sweep, Deep, Ink, .40f, .02f, .24f, -.50f, .16f, -.36f, .78f, .12f, 1.08f, .66f, .98f, 1.00f, .52f, .98f, .06f));
            h.Back.Add(Stroke(Sweep, Light, Body, .25f, .10f, .26f, -.42f, .10f, -.28f, .72f, .16f, 1.00f, .64f, .90f, .92f, .48f, .90f, .04f));
            h.Mid.Add(Stroke(Dry, Accent, Light, .10f, .20f, .22f, -.30f, .30f, -.12f, .80f, .28f, .96f, .68f, .82f, .86f, .44f));
            h.Mid.Add(Splash(Burst, Body, Deep, .93f, .10f, .46f, -78, .36f));
            h.Mid.Add(Splash(Drops, Light, Body, .80f, .30f, .50f, 10, .40f));
            h.Back.Add(Stroke(Dry, Ink, Ink, .16f, .16f, .20f, -.52f, .03f, .05f, .00f, .60f, .035f));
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
                Blow = 0, Frame = 13, View = 40, Tilt = -10, Centre = new Vector2(.42f, .50f), Size = 1.36f,
                Flow = new Vector2(.95f, .3f), Drag = .12f, Tones = new Vector4(.34f, .52f, .74f, .7f),
                Wash = new Rect(.14f, .54f, 1.5f, 1.14f), Form = new Vector4(1.3f, 1.1f, 9.4f, -.14f), Bare = .9f
            };
            h.Back.Add(Stroke(Sweep, Deep, Ink, .34f, .02f, .20f, .60f, 1.12f, .66f, .60f, .60f, -.04f));
            return h;
        }

        static SplashHand Plague()
        {
            var h = new SplashHand(0x0a1511, 0x0b5a3f, 0x2fb857, 0xc0ee42, 0xf1f5d3, 0xe6d34a)
            {
                Weapon = WeaponId.Bow, Move = InkMove.Bow, Metres = 1.62f, Tall = .82f,
                Blow = 0, Frame = 13, View = 40, Tilt = -8, Centre = new Vector2(.46f, .47f), Size = 1.36f,
                Flow = new Vector2(.98f, .2f), Drag = .08f, Tones = new Vector4(.40f, .56f, .78f, .6f),
                Wash = new Rect(.2f, .52f, 1.7f, 1.12f), Form = new Vector4(1.6f, 1.1f, 5.7f, -.18f), Bare = .9f
            };
            return h;
        }

        static SplashHand Frost()
        {
            var h = new SplashHand(0x0a1026, 0x143c9e, 0x1f7ff5, 0x9cebff, 0xffffff, 0xe9fbff)
            {
                Weapon = WeaponId.Shield, Move = InkMove.Shield, Metres = 2.11f, Tall = .89f,
                Blow = 0, Frame = 10, View = 40, Tilt = -10, Centre = new Vector2(.46f, .50f), Size = 1.40f,
                Flow = new Vector2(.97f, .24f), Drag = .08f, Tones = new Vector4(.40f, .58f, .78f, .6f),
                Wash = new Rect(.2f, .52f, 1.6f, 1.12f), Form = new Vector4(1.5f, 1.1f, 7.7f, -.18f), Bare = .9f
            };
            return h;
        }

        static SplashHand Holy()
        {
            var h = new SplashHand(0x1d1018, 0x8c4a0c, 0xf4a81b, 0xffe07a, 0xfff8e0, 0x12b5a8)
            {
                Weapon = WeaponId.Wand, Move = InkMove.Wand, Metres = 2.30f, Tall = .92f,
                Blow = 0, Frame = 12, View = 40, Tilt = -10, Centre = new Vector2(.46f, .50f), Size = 1.40f,
                Flow = new Vector2(.95f, .3f), Drag = .10f, Tones = new Vector4(.44f, .60f, .80f, .6f),
                Wash = new Rect(.2f, .52f, 1.6f, 1.12f), Form = new Vector4(1.5f, 1.1f, 12.7f, -.18f), Bare = .8f
            };
            return h;
        }
    }
}
