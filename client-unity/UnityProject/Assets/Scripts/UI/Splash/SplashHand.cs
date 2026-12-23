using System.Collections.Generic;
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

        /// <summary>Width of the picture for its height that every pose fits into. A narrower window sees the champion smaller.</summary>
        internal const float Wide = 1.35f;
        internal static readonly string[] NoArms = new string[0];
        /// <summary>The held moment: the ability's clip and frame, how many frames the pose swings round it, and the weapon in hand.</summary>
        internal string Clip, Gear; internal float Frame, Swing = .45f;
        /// <summary>How slowly the move gathers from the held pose (1 is even), and how much longer than the clip that part takes.</summary>
        internal float Ease = 1.35f, Pace = 1;
        /// <summary>For a move whose end is the held pose: seconds to gather, then seconds to rush from the clip's start into the pose.
        /// Without a gathering the clip runs on from the pose to its end and comes round to it again.</summary>
        internal float Gather, Rush = .7f;
        /// <summary>How much of the splash's own bends stays during the move: a crouch that is kept holds the head under the wordmark.</summary>
        internal float Keep;
        /// <summary>How far the idle clip turns the head. A mask with a long beak has to stay near the viewer.</summary>
        internal float Gaze = 1.3f;
        /// <summary>What the splash adds to the clip's pose: turns of single joints in degrees, and a shift of the hips in metres.
        /// With <see cref="Stride"/> the feet follow these; otherwise they stay where the clip has them.</summary>
        internal (string joint, Vector3 turn)[] Bends = new (string, Vector3)[0]; internal Vector3 Sink; internal bool Stride;
        /// <summary>The weapon's handle: its half thickness, where along it the first hand closes, where the second one does (none below
        /// -9), and the weapon's turn in the hand.</summary>
        internal float Handle = .027f, First, Second = -10, Roll;
        /// <summary>How much longer the fingers grow to get round a thick handle.</summary>
        internal float Fingers = 1;
        /// <summary>Where the splash carries the weapon: the first is the held pose; more of them lead through the move, the last at its end.</summary>
        internal Carry[] Carries = new Carry[0];
        internal struct Carry
        {
            /// <summary>The first hand's place from the chest, the weapon's direction, and where the two elbows point: x right, y up, z away
            /// from the viewer.</summary>
            internal Vector3 At, Along, Elbow, Other;
            /// <summary>Share of the move at which it is reached, and whether it is struck rather than eased.</summary>
            internal float When; internal bool Strike;
        }
        /// <summary>The way the champion faces in degrees (90 is toward the player). The camera: up or down, its lean, its lens, the
        /// metres the picture is high, and the point it looks at.</summary>
        internal float View, Tilt, Lean, Lens = 40f, Span = 2.6f; internal Vector2 Middle;
        /// <summary>Arms that can move without breaking a grip; where hair and cloth stream to, and how hard; the depth of the breath.</summary>
        internal string[] FreeArms = NoArms; internal Vector2 Wind = new Vector2(-1, 0); internal float Gale = 1, Breath = 1;
        /// <summary>Direction of the brush over the painted figure and how far its hairs drag; then the levels at which deep, bright and light begin.</summary>
        internal Vector2 Flow; internal float Drag; internal Vector4 Tones;
        /// <summary>The wash: centre and size, then its form (stretch, seed, light heart).</summary>
        internal Rect Wash; internal Vector4 Form;
        internal float Bare;
        internal readonly List<InkMark> Back = new List<InkMark>(), Front = new List<InkMark>(), BurstBack = new List<InkMark>(), Burst = new List<InkMark>();
        /// <summary>The ink echo: its shift from the figure, its size beside it, and whether it is there at all.</summary>
        internal Vector2 Echo; internal float EchoSize = 1.04f, EchoShow = 1f;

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
        internal const int Sweep = 0, Written = 1, Dry = 2, Line = 3, Bar = 4, Point = 5;
        const int Spray = 0, Drops = 1;
        // The thin line past its knot serves twice: a piece of even width, and the whole of it running out to a point.
        static Rect Row(int row) => row == Bar ? new Rect(1110, 768, 360, 256) : row == Point ? new Rect(1110, 768, 930, 256) : new Rect(0, row * 256, 2048, 256);
        static Rect Cell(int cell) => new Rect(cell % 2 * 512, 1024 + cell / 2 * 512, 512, 512);
        static Rect Leaf(int k) => new Rect(512 + k % 2 * 256, 1536 + k / 2 * 128, 256, 128);
        static readonly Rect MothCut = new Rect(0, 1536, 256, 256);
        static readonly Rect[] RatCut = { new Rect(256, 1536, 256, 128), new Rect(256, 1664, 256, 128) };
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

        /// <summary>Lays marks round a point on the ground or in the air: they turn about it, and the circle may lie in perspective.</summary>
        static void Round(List<InkMark> to, float x, float y, float turning, float squash, float half, params InkMark[] marks)
        {
            foreach (var mark in marks) { mark.Pivot = new Vector2(x, y); mark.Turning = turning; mark.Squash = squash; mark.Half = half; to.Add(mark); }
        }

        static InkMark[] Sway(float x, float y, float degrees, params InkMark[] marks)
        {
            foreach (var mark in marks) { mark.Pivot = new Vector2(x, y); mark.Swaying = degrees; }
            return marks;
        }

        static Vector2 On(float x, float y, float angle, float along, float aside)
        {
            float a = angle * Mathf.Deg2Rad;
            return new Vector2(x + along * Mathf.Cos(a) - aside * Mathf.Sin(a), y + along * Mathf.Sin(a) + aside * Mathf.Cos(a));
        }

        /// <summary>A moth with beating wings, heading along the angle.</summary>
        static InkMark Moth(float x, float y, float size, float angle, float start, int wing, float own) =>
            new InkMark { Cut = MothCut, Path = new[] { new Vector2(x, y) }, Width = size, Turn = angle, Thin = wing, Thick = Ink, Start = start, Time = .1f, Hard = .3f, Drift = own, Winged = true };

        static InkMark Rat(int step, float x, float y, float size, float angle, float start) =>
            new InkMark { Cut = RatCut[step], Path = new[] { new Vector2(x, y) }, Width = size, Turn = angle, Thin = Light, Thick = Ink, Start = start, Time = .12f, Hard = .2f };

        /// <summary>A crack in ice: short straight breaks that change direction at each knot and throw off smaller cracks.</summary>
        static void Crack(List<InkMark> to, float x, float y, float angle, float length, float width, float start, int seed, int ink = Paper)
        {
            int breaks = Mathf.Max(3, Mathf.RoundToInt(length / .035f)); float turn = angle;
            for (int i = 0; i < breaks; i++)
            {
                float a = Mathf.Repeat((seed * 7 + i) * .618f, 1), b = Mathf.Repeat((seed * 3 + i) * .755f, 1), step = length / breaks * (.6f + .8f * b), left = 1 - i / (float)breaks;
                turn = angle + (i % 2 == 0 ? 1 : -1) * (14 + 30 * a);
                Vector2 next = On(x, y, turn, step, 0); float now = start + .10f * i / breaks;
                to.Add(Stroke(i == breaks - 1 ? Point : Bar, ink, ink, width * (.25f + .75f * left), now, .02f, (.25f + .75f * (left - 1f / breaks)) / (.25f + .75f * left), x, y, next.x, next.y));
                x = next.x; y = next.y;
                if (length > .12f && i % 3 == 1) Crack(to, x, y, turn + (a > .5f ? 48 : -52), length * .34f * left + .03f, width * .55f * left + .003f, now, seed + 5 + i, ink);
            }
        }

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

        /// <summary>A dry black dash under the wordmark's motto, so it reads on snow and sand. One unit is the motto's width.</summary>
        internal static readonly List<InkMark> Motto = new List<InkMark> { Stroke(Sweep, Ink, Ink, .20f, .10f, .18f, 1f, -.66f, -.01f, .0f, .0f, .80f, .01f) };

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

        static Carry Hold(float when, float x, float y, float z, float toX, float toY, float toZ, float elbowX, float elbowY, float elbowZ, bool strike = false) => new Carry
        { At = new Vector3(x, y, z), Along = new Vector3(toX, toY, toZ), Elbow = new Vector3(elbowX, elbowY, elbowZ), When = when, Strike = strike };

        // Eldra, Blaze: she dashes through the picture and the paint cannot keep up. Every streak lies along her line of travel.
        static SplashHand Fire()
        {
            var h = new SplashHand(0x160a10, 0x7d0d1c, 0xf23616, 0xffaa1c, 0xfdf0d2, 0xffe58a)
            {
                Clip = "Blaze", Gear = "Axe", Frame = 11, View = 52, Tilt = -10, Lean = -10, Lens = 50, Span = 2.26f, Middle = new Vector2(.29f, .77f),
                Bends = new[] { ("Spine", new Vector3(27, 0, 0)), ("Chest", new Vector3(9, 0, 0)), ("Head", new Vector3(-23, 12, 0)), ("Thigh.R", new Vector3(28, 0, 0)), ("Shin.R", new Vector3(-16, 0, 0)), },
                Handle = .031f, First = -.09f, Fingers = 1.4f, Carries = new[] { Hold(0, -.48f, -.10f, -.10f, -.75f, .55f, .35f, -.4f, .3f, .6f) },
                Sink = new Vector3(0, -.12f, 0), Stride = true, Gale = 1.35f, Wind = new Vector2(-.97f, .24f),
                Flow = new Vector2(.95f, -.3f), Drag = .22f, Tones = new Vector4(.66f, .80f, .93f, .72f), Echo = new Vector2(-.055f, .018f),
                Wash = new Rect(-.10f, .02f, 1.5f, .86f), Form = new Vector4(1.6f, 1.1f, 3.1f, .10f), Bare = .6f
            };
            // Feathers of the firebird rise out of the streaks behind her shoulder.
            for (int i = 0; i < 5; i++)
                h.Back.AddRange(Sway(-.1f, .1f, 1.4f, Stroke(i % 2 == 0 ? Written : Sweep, i % 2 == 0 ? Light : Deep, i % 2 == 0 ? Body : Ink, .13f - .012f * i, .10f + .03f * i, .20f, .3f,
                    -.04f, .10f, -.22f - .02f * i, .24f - .03f * i, -.42f - .02f * i, .37f - .055f * i, -.62f - .05f * i, .53f - .085f * i)));
            h.Back.AddRange(Sway(.1f, 0, .7f,
                Stroke(Sweep, Deep, Ink, .33f, .02f, .24f, .75f, .08f, -.02f, -.12f, .01f, -.48f, .10f, -.98f, .26f),
                Stroke(Sweep, Light, Body, .24f, .06f, .24f, .7f, .06f, .01f, -.12f, .03f, -.48f, .11f, -.96f, .25f),
                Stroke(Sweep, Body, Deep, .17f, .10f, .24f, .6f, .12f, -.17f, -.20f, -.19f, -.55f, -.14f, -.98f, -.04f),
                Stroke(Dry, Accent, Light, .09f, .16f, .20f, .6f, .16f, .05f, -.16f, .07f, -.50f, .15f, -.90f, .27f),
                Stroke(Dry, Light, Body, .09f, .20f, .20f, .6f, .08f, -.25f, -.26f, -.27f, -.60f, -.23f, -.98f, -.15f)));
            h.Back.Add(Stroke(Sweep, Ink, Ink, .13f, .12f, .20f, .6f, .34f, -.405f, -.05f, -.40f, -.45f, -.37f, -.98f, -.31f));
            h.Back.Add(Stroke(Dry, Accent, Body, .05f, .22f, .16f, .5f, .04f, -.335f, -.16f, -.345f, -.52f, -.31f, -.95f, -.24f));
            h.BurstBack.Add(Splash(Spray, Light, Body, -.40f, -.30f, .34f, 168, .02f, true));
            h.BurstBack.Add(Splash(Drops, Light, Body, -.30f, .20f, .44f, 170, .04f));
            for (int i = 0; i < 12; i++)
                h.Front.Add(Dab(i % 8, Light, Body, -.62f + .098f * i, -.30f + .52f * ((i * 5) % 12) / 12f, .013f + .007f * (i % 3), 160 + 9 * (i % 4), .4f + .02f * i, .1f + i * .37f));
            return h;
        }

        static Carry Varr(float when, float x, float y, float z, float toX, float toY, float toZ, bool strike = false)
        { var key = Hold(when, x, y, z, toX, toY, toZ, -.9f, -.35f, -.1f, strike); key.Other = new Vector3(.5f, -.9f, -.3f); return key; }

        // Varr, Trial: he stands in his own sentence, the sword raised. A circle turns on the ground round him; behind him hangs his mark
        // as the game draws it: a broken ring in two hooks, one long stroke down and one short across.
        static SplashHand Haunted()
        {
            var h = new SplashHand(0x0b0815, 0x3a1680, 0x8b45f2, 0xd6b4ff, 0xefe8ff, 0xe0244a)
            {
                Clip = "Trial", Gear = "Sword", Frame = 11, View = 68, Tilt = -12, Lens = 46, Span = 2.66f, Middle = new Vector2(.0f, 1.035f), Ease = 2.6f, Pace = 1.5f,
                Bends = new[] { ("Thigh.L", new Vector3(-34, 0, -8)), ("Shin.L", new Vector3(34, 0, 0)), ("Thigh.R", new Vector3(16, 0, 14)), ("Shin.R", new Vector3(10, 0, 0)), ("Spine", new Vector3(12, -5, 0)), ("Head", new Vector3(2, 6, 0)) },
                // Both hands on the hilt: a high guard beside his head, back over it, down into the circle, and up to the guard again.
                Handle = .026f, First = .024f, Second = -.092f, Carries = new[]
                {
                    Varr(0, -.25f, .24f, -.42f, -.50f, .80f, -.34f), Varr(.10f, -.16f, .38f, -.24f, -.15f, .90f, .36f), Varr(.15f, -.08f, .24f, -.44f, -.05f, .40f, -.90f), Varr(.195f, .0f, -.12f, -.46f, .06f, -.70f, -.70f, true),
                    Varr(.36f, .0f, -.15f, -.45f, .08f, -.73f, -.67f), Varr(.56f, -.22f, .0f, -.42f, -.72f, .05f, -.68f), Varr(.86f, -.25f, .24f, -.42f, -.50f, .80f, -.34f), Varr(1, -.25f, .24f, -.42f, -.50f, .80f, -.34f)
                },
                Sink = new Vector3(0, -.18f, 0), Stride = true, Wind = new Vector2(-.95f, -.3f), Gale = 1.2f,
                Flow = new Vector2(.95f, .3f), Drag = .26f, Tones = new Vector4(.50f, .64f, .82f, .85f), EchoShow = 0,
                Wash = new Rect(.0f, .02f, 1.45f, .90f), Form = new Vector4(1.3f, 1.1f, 9.4f, -.04f), Bare = .9f
            };
            const float mx = .13f, my = -.03f, r = .345f, cx = -.02f, cy = -.355f, flat = .25f;
            h.Back.Add(Stroke(Dry, Ink, Ink, .34f, .02f, .22f, .8f, .60f, .52f, .63f, .10f, .58f, -.36f));
            Round(h.Back, mx, my, 0, 1, 0, Ring(Sweep, Ink, Ink, .19f, .10f, .22f, .6f, mx, my, r + .005f, 68, 282), Ring(Sweep, Ink, Ink, .17f, .20f, .14f, .6f, mx, my, r + .005f, 296, 392));
            h.Back.AddRange(Sway(mx, my, 2.5f, Ring(Sweep, Body, Deep, .115f, .16f, .22f, .55f, mx, my, r, 70, 278), Ring(Sweep, Light, Body, .085f, .26f, .14f, .55f, mx, my, r * 1.03f, 299, 388),
                Ring(Line, Light, Light, .040f, .30f, .18f, .6f, mx, my, r * .82f, 96, 262)));
            h.Back.Add(Stroke(Sweep, Ink, Ink, .17f, .26f, .14f, .7f, mx + .062f, .345f, mx + .055f, .0f, mx + .06f, -.46f));
            h.Back.Add(Stroke(Written, Light, Body, .105f, .30f, .12f, .6f, mx + .065f, .325f, mx + .055f, .02f, mx + .063f, -.40f));
            h.Back.Add(Stroke(Written, Light, Body, .070f, .38f, .08f, .7f, mx - .15f, .045f, mx + .06f, .055f, mx + .28f, .035f));
            for (int i = 0; i < 6; i++)
            {
                float a = (205 + 24 * i) * Mathf.Deg2Rad, x = mx + r * Mathf.Cos(a), y = my + r * Mathf.Sin(a), run = .10f + .07f * ((i * 2) % 3);
                h.Back.Add(Stroke(Written, i % 2 == 0 ? Deep : Body, i % 2 == 0 ? Ink : Deep, .018f + .007f * (i % 3), .40f + .03f * i, .30f, .4f, x, y, x + .003f, y - run * .5f, x, y - run));
            }
            InkMark[] Circle()
            {
                var marks = new List<InkMark>
                {
                    Ring(Sweep, Body, Deep, .17f, .10f, .22f, .55f, cx, cy, .52f, 200, 75), Ring(Sweep, Body, Deep, .15f, .18f, .22f, .55f, cx, cy, .52f, 60, -50),
                    Ring(Sweep, Light, Body, .13f, .26f, .20f, .55f, cx, cy, .52f, -66, -150), Ring(Line, Light, Light, .055f, .30f, .24f, .8f, cx, cy, .375f, 170, -20), Ring(Line, Light, Light, .055f, .36f, .24f, .8f, cx, cy, .375f, -40, -175)
                };
                // Signs between the two rings: a long touch across and a short one beside it.
                for (int i = 0; i < 14; i++)
                {
                    float a = 360f / 14 * i; Vector2 at = On(cx, cy, a, .445f, 0), by = On(cx, cy, a + 5, .440f, 0);
                    marks.Add(Dab(i % 8, Paper, Light, at.x, at.y, .034f, a + (i % 3 == 0 ? 20 : -12), .34f + .015f * i)); marks.Add(Dab((i + 3) % 8, Light, Body, by.x, by.y, .022f, a + 80, .36f + .015f * i));
                }
                return marks.ToArray();
            }
            Round(h.Back, cx, cy, 9, flat, 1, Circle()); Round(h.Front, cx, cy, 9, flat, -1, Circle());
            h.Burst.Add(Splash(Drops, Body, Deep, -.46f, .06f, .34f, 100, .02f));
            h.BurstBack.Add(Splash(Spray, Light, Body, -.36f, -.30f, .30f, 160, .02f, true));
            for (int i = 0; i < 9; i++)
                h.Front.Add(Dab((i * 3) % 8, Light, Body, -.60f + .125f * i, -.24f + .52f * ((i * 4) % 9) / 9f, .012f + .005f * (i % 3), 80 + 12 * i, .5f + .02f * i, .2f + i * .41f));
            return h;
        }

        // Moss, Swarm: the cloud comes out of his cloak and goes round him, moths in the air and rats along the ground, before old bamboo.
        static SplashHand Plague()
        {
            var h = new SplashHand(0x0a1511, 0x0b5a3f, 0x2fb857, 0xc0ee42, 0xf1f5d3, 0xe6d34a)
            {
                Clip = "Swarm", Gear = "Bow", Frame = 13, View = 78, Tilt = -11, Lens = 46, Span = 2.14f, Middle = new Vector2(.16f, .84f),
                Bends = new[] { ("Spine", new Vector3(9, 0, -5)), ("Head", new Vector3(10, 0, 6)), ("Thigh.R", new Vector3(-10, 0, 15)), ("Thigh.L", new Vector3(-14, 0, -15)), ("Shin.R", new Vector3(22, 0, 0)), ("Shin.L", new Vector3(26, 0, 0)), ("Arm.R", new Vector3(0, 0, -12)) }, Sink = new Vector3(0, -.10f, 0), Stride = true,
                Handle = .024f, Gaze = .45f, Carries = new[] { Hold(0, .44f, -.02f, -.16f, .95f, .20f, -.10f, .3f, -1, .2f) }, FreeArms = new[] { "Arm.R" },
                Wind = new Vector2(-.95f, -.2f), Gale = 1.15f,
                Flow = new Vector2(.95f, .3f), Drag = .22f, Tones = new Vector4(.66f, .80f, .93f, .75f), EchoShow = 0,
                Wash = new Rect(-.04f, .03f, 1.40f, .86f), Form = new Vector4(1.6f, 1.1f, 5.7f, -.06f), Bare = .6f
            };
            const float cx = -.08f, cy = -.06f;
            h.Back.AddRange(Sway(.5f, -.6f, 1.1f, Stroke(Line, Deep, Ink, .16f, .02f, .20f, .9f, .50f, -.60f, .52f, .0f, .57f, .62f)));
            h.Back.AddRange(Sway(.62f, -.6f, -1.3f, Stroke(Line, Body, Deep, .11f, .06f, .20f, .9f, .64f, -.60f, .63f, .0f, .64f, .62f)));
            h.Back.AddRange(Sway(-.6f, -.6f, 1.2f, Stroke(Line, Deep, Ink, .12f, .10f, .20f, .9f, -.60f, -.60f, -.59f, .0f, -.53f, .62f)));
            h.Back.AddRange(Sway(-.45f, -.6f, -1.4f, Stroke(Line, Light, Body, .08f, .14f, .20f, .9f, -.46f, -.60f, -.46f, .0f, -.42f, .62f)));
            for (int i = 0; i < 8; i++)
                h.Back.AddRange(Sway(i < 4 ? -.6f : .5f, -.6f, i % 2 == 0 ? 1.4f : -1.4f, Dab(i, Body, i % 3 == 0 ? Ink : Deep, i < 4 ? -.57f + .05f * i : .44f + .06f * (i - 4), .40f - .05f * (i % 4), .06f, i < 4 ? -28 - 14 * i : -150 + 16 * i, .30f + .02f * i)));
            Round(h.Back, cx, cy, 10, .60f, 0, Ring(Sweep, Deep, Ink, .24f, .06f, .26f, .4f, cx, cy, .47f, 215, 55), Ring(Sweep, Body, Deep, .19f, .12f, .26f, .4f, cx, cy, .43f, 60, -110), Ring(Dry, Light, Body, .10f, .22f, .24f, .4f, cx, cy, .36f, 150, -20));
            // The outer coils are whole circles: behind him above, before him below.
            InkMark[] Coil() => new[] { Ring(Dry, Deep, Ink, .13f, .10f, .26f, .4f, cx, cy, .60f, 215, 55), Ring(Dry, Body, Deep, .11f, .16f, .26f, .4f, cx, cy, .59f, 40, -110), Ring(Dry, Light, Body, .08f, .22f, .26f, .4f, cx, cy, .61f, -120, -230) };
            Round(h.Back, cx, cy, 10, .60f, 1, Coil()); Round(h.Front, cx, cy, 10, .60f, -1, Coil());
            for (int i = 0; i < 13; i++)
            {
                // The moths circle at their own pace, the near ones large and before him.
                float a = i * 137.5f, r = .30f + .32f * ((i * 5) % 13) / 13f, size = .045f + .035f * ((i * 7) % 5) / 4f; bool near = i % 3 == 0;
                Vector2 at = On(cx, cy, a, near ? .57f + .03f * (i % 2) : r, 0);
Round(near ? h.Front : h.Back, cx, cy, 6 + 1.5f * (i % 3), .66f, 0, Moth(at.x, at.y, (near ? 1.9f : 1.7f) * size, a + 96, .34f + .02f * i, i % 3 == 1 ? Paper : i % 2 == 0 ? Light : Body, .1f + i * .37f));
            }
            for (int i = 0; i < 5; i++)
                h.Front.Add(Rat(i % 2, new[] { -.57f, -.36f, .02f, -.19f, -.47f }[i], new[] { -.36f, -.43f, -.45f, -.46f, -.47f }[i], new[] { .085f, .115f, .10f, .08f, .10f }[i], new[] { 7f, 2, -3, 4, 0 }[i], .40f + .04f * i));
            // The bow and its arm stand before a dark sweep, not before the green coils.
            h.Back.Add(Stroke(Sweep, Ink, Ink, .27f, .20f, .16f, .7f, .02f, -.10f, .24f, .0f, .62f, .13f));
            h.BurstBack.Add(Splash(Drops, Light, Body, .46f, -.16f, .38f, 40, .02f));
            h.BurstBack.Add(Splash(Spray, Light, Body, .44f, .16f, .30f, 24, .02f));
            return h;
        }

        // Torven, Frost Wall: he strikes the ground and it answers. Slabs of ice go up behind him, one after the other.
        static SplashHand Frost()
        {
            var h = new SplashHand(0x0a1026, 0x143c9e, 0x1f7ff5, 0x9cebff, 0xffffff, 0xe9fbff)
            {
                Clip = "IceWall", Gear = "Shield", Frame = 10, View = 66, Tilt = -8, Lens = 48, Span = 2.80f, Middle = new Vector2(.74f, .57f),
                Bends = new[] { ("Spine", new Vector3(22, 0, 0)), ("Chest", new Vector3(9, 0, 0)), ("Head", new Vector3(-20, 0, 0)) }, Sink = new Vector3(0, -.32f, .08f), Breath = 1.7f, Gather = .5f, Rush = .62f, Keep = .8f, Ease = 1.8f,
                Flow = new Vector2(.3f, .95f), Drag = .16f, Tones = new Vector4(.66f, .80f, .93f, .72f), EchoShow = 0,
                Wash = new Rect(-.12f, .06f, .88f, .62f), Form = new Vector4(1.5f, 1.1f, 7.7f, -.06f), Bare = .5f
            };
            // foot x, foot y, lean, height, width: the wall runs off to the right and grows; a few low slabs answer on the left.
            float[,] slabs = { { -.47f, -.27f, -.09f, .36f, .12f }, { -.30f, -.25f, -.05f, .48f, .13f }, { .06f, -.25f, .01f, .50f, .15f }, { .24f, -.26f, .05f, .64f, .15f },
                { .41f, -.28f, .08f, .76f, .17f }, { .60f, -.30f, .11f, .86f, .18f } };
            for (int i = 0; i < slabs.GetLength(0); i++)
            {
                float x = slabs[i, 0], y = slabs[i, 1], lean = slabs[i, 2], tall = slabs[i, 3], w = slabs[i, 4], at = .02f + .045f * i; int kind = i % 3;
                h.BurstBack.Add(Stroke(Sweep, Deep, Ink, w * 1.28f, at, .13f, .62f, x, y - .10f, x + lean, y + tall));
                h.BurstBack.Add(Stroke(kind == 1 ? Dry : Sweep, kind == 0 ? Body : Light, kind == 0 ? Deep : Body, w, at + .04f, .13f, .5f, x + .02f, y - .08f, x + .02f + lean * .9f, y + tall * .86f));
                h.BurstBack.Add(Stroke(Dry, Paper, Light, w * .42f, at + .09f, .10f, .4f, x - w * .28f, y, x - w * .22f + lean * .9f, y + tall * .80f));
                Crack(h.BurstBack, x + lean * .75f - w * .12f, y + tall * .74f, -100 + 24 * (i % 2), tall * .42f, .034f, at + .15f, i);
            }
            h.Front.Add(Stroke(Sweep, Deep, Ink, .10f, .10f, .20f, .7f, -.60f, -.375f, -.10f, -.405f, .46f, -.395f));
            // Cracks run over the ground from under the fist.
            const float fx = -.41f, fy = -.315f;
            for (int i = 0; i < 9; i++)
            {
                var ground = new List<InkMark>(); Crack(ground, fx, fy, 8 + 40 * i + 9 * (i % 2), .17f + .05f * (i % 3), .046f, .02f, 20 + i, i % 3 == 2 ? Light : Paper);
                Round(h.Burst, fx, fy, 0, .36f, 0, ground.ToArray());
            }
            h.BurstBack.Add(Splash(Spray, Paper, Light, -.56f, -.22f, .40f, 112, .0f)); h.BurstBack.Add(Splash(Spray, Paper, Light, .22f, -.20f, .34f, 58, .03f));
            h.BurstBack.Add(Splash(Drops, Paper, Light, -.36f, .02f, .50f, 90, .05f)); h.BurstBack.Add(Splash(Drops, Paper, Light, .46f, .06f, .44f, 20, .08f));
            for (int i = 0; i < 11; i++)
                h.Front.Add(Dab((i * 3) % 8, Paper, Light, -.60f + .115f * i, -.26f + .56f * ((i * 4) % 11) / 11f, .013f + .007f * (i % 3), 20 + 63 * i, .5f + .02f * i, .15f + i * .39f));
            return h;
        }

        // Solvi, Last Stand: a ring of sun drawn in one breath behind her head, light standing up from the ground, sand rising round her.
        static SplashHand Holy()
        {
            var h = new SplashHand(0x1d1018, 0x8c4e0c, 0xf5b01e, 0xffe07a, 0xfff8e0, 0x12b5a8)
            {
                Clip = "LastStand", Gear = "Wand", Frame = 13, View = 80, Tilt = -5, Lens = 44, Span = 2.84f, Middle = new Vector2(.05f, 1.13f),
                Bends = new[] { ("Head", new Vector3(19, 0, 9)), ("Arm.L", new Vector3(0, 0, 47)) },
                Handle = .027f, First = -.02f, Carries = new[] { Hold(0, -.50f, .28f, -.22f, -.70f, .70f, -.16f, -.5f, -1, .1f) }, FreeArms = new[] { "Arm.L" }, Wind = new Vector2(.3f, .95f),
                Flow = new Vector2(.95f, .3f), Drag = .24f, Tones = new Vector4(.54f, .68f, .84f, .78f), EchoShow = 0,
                Wash = new Rect(-.04f, .02f, 1.4f, .92f), Form = new Vector4(1.4f, 1.1f, 12.7f, -.04f), Bare = .5f
            };
            const float cx = -.08f, cy = .10f, gx = -.08f, gy = -.36f;
            for (int i = 0; i < 5; i++)
            {
                float x = new[] { -.52f, -.38f, .28f, .42f, .56f }[i], top = new[] { .42f, .50f, .34f, .52f, .40f }[i];
                h.Back.Add(Stroke(Dry, Paper, Light, .10f, .20f + .03f * i, .24f, .5f, x, -.34f, x + (x - gx) * .10f, top));
            }
            // The ring stays open at the top, where the wordmark stands.
            h.Back.AddRange(Sway(cx, cy, 5, Ring(Sweep, Ink, Ink, .19f, .02f, .28f, .5f, cx, cy, .41f, 141, 392), Ring(Sweep, Light, Body, .125f, .08f, .28f, .6f, cx, cy, .305f, 146, 390)));
            InkMark[] Sand() => new[] { Ring(Dry, Body, Deep, .26f, .14f, .26f, .4f, gx, gy, .52f, 200, 40), Ring(Sweep, Body, Deep, .20f, .20f, .26f, .4f, gx, gy, .46f, 20, -140), Ring(Dry, Light, Body, .14f, .26f, .24f, .4f, gx, gy, .60f, -100, -230), Ring(Line, Accent, Accent, .06f, .30f, .24f, .5f, gx, gy, .66f, 60, -100) };
            Round(h.Back, gx, gy, 9, .26f, 1, Sand()); Round(h.Front, gx, gy, 9, .26f, -1, Sand());
            // The curl leaves the ground on the right and climbs behind her.
            h.Back.AddRange(Sway(.2f, -.2f, 2, Stroke(Dry, Light, Body, .15f, .22f, .28f, .3f, .30f, -.38f, .52f, -.22f, .56f, .04f, .44f, .20f, .33f, .12f, .38f, .02f),
                Stroke(Line, Accent, Accent, .035f, .28f, .28f, .5f, .28f, -.33f, .46f, -.20f, .50f, .03f, .42f, .13f, .37f, .08f)));
            h.BurstBack.Add(Splash(Drops, Light, Body, -.46f, .20f, .36f, 40, .02f)); h.Burst.Add(Splash(Drops, Paper, Light, .22f, .02f, .44f, 90, .04f));
            for (int i = 0; i < 11; i++)
                h.Front.Add(Dab((i * 3) % 8, Light, i % 4 == 3 ? Accent : Body, -.60f + .11f * i, -.30f + .58f * ((i * 4) % 11) / 11f, .011f + .005f * (i % 3), 60 + 9 * i, .5f + .02f * i, .15f + i * .39f));
            return h;
        }
    }
}
