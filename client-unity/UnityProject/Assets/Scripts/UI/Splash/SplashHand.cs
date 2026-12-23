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
        /// <summary>The held moment: the ability's clip and frame, and the weapon in hand.</summary>
        internal string Clip, Gear; internal float Frame;
        /// <summary>What the splash adds to the clip's pose: turns of single joints in degrees, and a shift of the hips in metres.
        /// With <see cref="Stride"/> the feet follow these; otherwise they stay where the clip has them.</summary>
        internal (string joint, Vector3 turn)[] Bends = new (string, Vector3)[0]; internal Vector3 Sink; internal bool Stride;
        /// <summary>The weapon's handle: its half thickness, where along it the first hand closes, and where the second one does (none
        /// below -9).</summary>
        internal float Handle = .027f, First, Second = -10;
        /// <summary>How much longer the fingers grow to get round a thick handle.</summary>
        internal float Fingers = 1;
        /// <summary>Where the weapon is held: the first hand's place from the chest, the weapon's direction (none leaves both to the clip),
        /// and where the two elbows point: x right, y up, z away from the viewer.</summary>
        internal Vector3 At, Along, Elbow, Other;
        /// <summary>The way the champion faces in degrees (90 is toward the player). The camera: up or down, its lean, its lens, the
        /// metres the picture is high, and the point it looks at.</summary>
        internal float View, Tilt, Lean, Lens = 40f, Span = 2.6f; internal Vector2 Middle;
        /// <summary>Direction of the brush over the painted figure and how far its hairs drag; then the levels at which deep, bright and light begin.</summary>
        internal Vector2 Flow; internal float Drag; internal Vector4 Tones;
        /// <summary>The wash: centre and size, then its form (stretch, seed, light heart).</summary>
        internal Rect Wash; internal Vector4 Form;
        internal float Bare;
        internal readonly List<InkMark> Back = new List<InkMark>(), Front = new List<InkMark>();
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

        internal static InkMark Stroke(int row, int thin, int thick, float width, float end, params float[] xy)
        {
            var path = new Vector2[xy.Length / 2];
            for (int i = 0; i < path.Length; i++) path[i] = new Vector2(xy[2 * i], xy[2 * i + 1]);
            return new InkMark { Cut = Row(row), Path = path, Width = width, Thin = thin, Thick = thick, End = end };
        }

        /// <summary>A stroke along part of a circle, from one angle to another in degrees.</summary>
        static InkMark Ring(int row, int thin, int thick, float width, float end, float x, float y, float radius, float from, float to)
        {
            var xy = new float[14];
            for (int i = 0; i < 7; i++)
            {
                float a = Mathf.Lerp(from, to, i / 6f) * Mathf.Deg2Rad;
                xy[2 * i] = x + radius * Mathf.Cos(a); xy[2 * i + 1] = y + radius * Mathf.Sin(a);
            }
            return Stroke(row, thin, thick, width, end, xy);
        }

        static InkMark Splash(int cell, int thin, int thick, float x, float y, float size, float turn, bool flip = false) =>
            new InkMark { Cut = Cell(cell), Path = new[] { new Vector2(x, y) }, Width = size, Turn = turn, Thin = thin, Thick = thick, Flip = flip };

        static InkMark Dab(int k, int thin, int thick, float x, float y, float size, float turn, float drift = 0) =>
            new InkMark { Cut = Leaf(k), Path = new[] { new Vector2(x, y) }, Width = size, Turn = turn, Thin = thin, Thick = thick, Drift = drift };

        /// <summary>Lays marks round a point on the ground or in the air: turned by some degrees, they move to and fro about it, and the
        /// circle may lie in perspective.</summary>
        static void Round(List<InkMark> to, float x, float y, float turn, float swaying, float squash, float half, params InkMark[] marks)
        {
            foreach (var mark in marks) { mark.Pivot = new Vector2(x, y); mark.Turned = turn; mark.Swaying = swaying; mark.Squash = squash; mark.Half = half; to.Add(mark); }
        }

        static InkMark[] Turning(int turns, float x, float y, params InkMark[] marks)
        {
            foreach (var mark in marks) { mark.Pivot = new Vector2(x, y); mark.Turns = turns; }
            return marks;
        }

        static InkMark[] Sway(float x, float y, float degrees, params InkMark[] marks)
        {
            foreach (var mark in marks) { mark.Pivot = new Vector2(x, y); mark.Swaying = degrees; }
            return marks;
        }

        /// <summary>Lets paint run along strokes: brush loads in one loop, loads on the stroke at once, where the first one stands, and how
        /// bare the stroke gets between them.</summary>
        static InkMark[] Run(int passes, float loads, float start, float bare, params InkMark[] marks)
        {
            foreach (var mark in marks) { mark.Passes = passes; mark.Loads = loads; mark.Start = Mathf.Repeat(start, 1); mark.Bare = bare; }
            return marks;
        }

        /// <summary>Lets a splash or a fleck drift by a distance, dry up, and come again.</summary>
        static InkMark Adrift(int passes, float start, float x, float y, InkMark mark)
        {
            mark.Pivot = mark.Path[0]; mark.Passes = passes; mark.Start = Mathf.Repeat(start, 1); mark.Travel = new Vector2(x, y);
            return mark;
        }

        /// <summary>A thin ribbon that runs round the body on a tilted ring: behind it above the ring's middle, before it below.</summary>
        void Wisp(int row, int thin, int thick, float width, float x, float y, float wide, float high, float tilt, int passes, float start)
        {
            for (int half = 1; half >= -1; half -= 2)
            {
                var xy = new float[26];
                for (int i = 0; i < 13; i++) { float a = (90 + 30 * i) * Mathf.Deg2Rad; xy[2 * i] = x + wide * Mathf.Cos(a); xy[2 * i + 1] = y + high * Mathf.Sin(a); }
                var mark = Run(passes, 1, start, 1, Stroke(row, thin, thick, width, 1, xy))[0];
                mark.Loose = true; mark.Pivot = new Vector2(x, y); mark.Turned = tilt; mark.Half = half;
                (half > 0 ? Back : Front).Add(mark);
            }
        }

        static Vector2 On(float x, float y, float angle, float along, float aside)
        {
            float a = angle * Mathf.Deg2Rad;
            return new Vector2(x + along * Mathf.Cos(a) - aside * Mathf.Sin(a), y + along * Mathf.Sin(a) + aside * Mathf.Cos(a));
        }

        /// <summary>A moth with beating wings, heading along the angle.</summary>
        static InkMark Moth(float x, float y, float size, float angle, int wing, float own) =>
            new InkMark { Cut = MothCut, Path = new[] { new Vector2(x, y) }, Width = size, Turn = angle, Thin = wing, Thick = Ink, Hard = .3f, Drift = own, Winged = true };

        /// <summary>A rat that runs from the left edge to the right one and, out of sight, begins again. A slow one needs several loops to
        /// cross; as many of its kind then follow each other, so that every loop ends as it began. At its start one of them is at x.</summary>
        void Rat(List<InkMark> to, int kind, float x, float y, float size, float far, int loops, int strides, float beat, bool prints)
        {
            const float middle = -.05f; float p = (x - middle) / far + .5f;
            if (prints)
                for (int i = 0; i * size * .21f < 2.3f; i++)
                {
                    float at = -1.3f + i * size * .21f; var print = Dab(i % 8, Ink, Ink, at, y - size * (i % 2 == 0 ? .215f : .185f), size * .055f, 8 - 16 * (i % 2));
                    print.Print = true; print.Passes = 1; print.Start = Mathf.Repeat(loops * (p - ((at + size * .2f - middle) / far + .5f)), 1); to.Add(print);
                }
            for (int copy = 0; copy < loops; copy++)
            {
                InkMark Part(Rect cut, int thin, float width, float end, float turn, float swing, float lag, float lift, float jx, float jy, params float[] xy)
                {
                    // Lengths are in shares of the rat, from its joint; the joint from the middle of its cell.
                    Vector2 joint = new Vector2(middle + jx * size, y + jy * size); var path = new Vector2[xy.Length / 2];
                    for (int i = 0; i < path.Length; i++) path[i] = joint + new Vector2(xy[2 * i], xy[2 * i + 1]) * size;
                    return new InkMark { Cut = cut, Path = path, Width = width * size, End = end, Thin = thin, Thick = Ink, Hard = .2f, Pivot = joint,
                        Limb = new InkLimb { Crossings = 1f / loops, Start = Mathf.Repeat(p + copy / (float)loops, 1), Far = far, Strides = strides, Beat = beat + turn, Swing = swing, Lag = lag, Lift = lift * size } };
                }
                InkMark Hind(float turn, int thin) => Part(Row(Point), thin, .36f, .5f, turn, .58f, 1.3f, 0, -.055f, -.020f, 0, .03f, .035f, -.055f, -.035f, -.125f, .035f, -.185f);
                InkMark Fore(float turn, int thin) => Part(Row(Point), thin, .27f, .55f, turn, .56f, 1.1f, 0, .190f, -.020f, 0, .03f, -.024f, -.060f, .006f, -.125f, .045f, -.180f);
                to.Add(Hind(.55f, Deep)); to.Add(Fore(3.05f, Deep));
                to.Add(Part(Row(Point), Ink, .16f, .5f, 1.2f, .16f, 2.6f, 0, -.115f, -.010f, .02f, 0, -.10f, -.045f, -.22f, -.010f, -.36f, .095f));
                to.Add(Part(RatCut[kind], Light, .5f, 1, 2.0f, .040f, 0, .016f, 0, 0, -.5f, 0, 0, 0, .5f, 0));
                to.Add(Hind(0, Ink)); to.Add(Fore(2.5f, Ink));
            }
        }

        /// <summary>A crack in ice: short straight breaks that change direction at each knot and throw off smaller cracks. Light runs along it
        /// some times in a loop, and a glow goes with the light; the crack draws back to the open share between two of them.</summary>
        static void Crack(List<InkMark> to, List<InkMark> glow, float x, float y, float angle, float length, float width, int seed, int ink, int passes, float start, float open, float root = 0)
        {
            int breaks = Mathf.Max(3, Mathf.RoundToInt(length / .035f)); float turn = angle;
            for (int i = 0; i < breaks; i++)
            {
                float a = Mathf.Repeat((seed * 7 + i) * .618f, 1), b = Mathf.Repeat((seed * 3 + i) * .755f, 1), step = length / breaks * (.6f + .8f * b), left = 1 - i / (float)breaks;
                turn = angle + (i % 2 == 0 ? 1 : -1) * (14 + 30 * a);
                Vector2 next = On(x, y, turn, step, 0);
                // The ribbon is twice as wide as the crack at rest: the light swells it.
                var line = Stroke(i == breaks - 1 ? Point : Bar, ink == Paper ? Light : Body, ink, 2 * width * (.25f + .75f * left), (.25f + .75f * (left - 1f / breaks)) / (.25f + .75f * left), x, y, next.x, next.y);
                line.Spark = true; line.Passes = passes; line.Start = start; line.Open = open;
                line.From = Mathf.Lerp(root, 1, i / (float)breaks); line.To = Mathf.Lerp(root, 1, (i + 1f) / breaks); to.Add(line);
                glow.Add(new InkMark { Glow = true, Cut = Cell(Drops), Path = new[] { (new Vector2(x, y) + next) * .5f }, Width = 5.5f * width * (.5f + .5f * left), Thin = Body, Thick = Light, Alpha = .24f, Passes = passes, Start = start, Open = open, From = line.From, To = line.From });
                x = next.x; y = next.y;
                if (length > .12f && i % 3 == 1) Crack(to, glow, x, y, turn + (a > .5f ? 48 : -52), length * .34f * left + .03f, width * .55f * left + .003f, seed + 5 + i, ink, passes, start, open, Mathf.Sign(open) * line.To);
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
        internal static readonly List<InkMark> Motto = new List<InkMark> { Stroke(Sweep, Ink, Ink, .20f, 1f, -.66f, -.01f, .0f, .0f, .80f, .01f) };

        List<InkMark> _title;
        /// <summary>The written name on its black stroke. One unit is the width of the name.</summary>
        internal List<InkMark> Title(int faction)
        {
            if (_title != null) return _title;
            _title = new List<InkMark>
            {
                Stroke(Dry, Body, Body, .16f, 1f, -.60f, .110f, .0f, .125f, .62f, .150f),
                Stroke(Sweep, Ink, Ink, .47f, 1f, -.62f, -.075f, .06f, -.055f, .86f, -.045f)
            };
            _title.Add(new InkMark { Cut = Name(faction), Path = new[] { new Vector2(0, .012f) }, Width = .2f, Thin = Light, Thick = Paper, Hard = .2f, Fixed = true });
            return _title;
        }

        // Eldra, Blaze: she dashes through the picture and the paint cannot keep up. Every streak lies along her line of travel.
        static SplashHand Fire()
        {
            var h = new SplashHand(0x160a10, 0x7d0d1c, 0xf23616, 0xffa41c, 0xfdf0d2, 0xffe58a)
            {
                Clip = "Blaze", Gear = "Axe", Frame = 11, View = 52, Tilt = -10, Lean = -10, Lens = 50, Span = 2.26f, Middle = new Vector2(.29f, .77f),
                Bends = new[] { ("Spine", new Vector3(27, 0, 0)), ("Chest", new Vector3(9, 0, 0)), ("Head", new Vector3(-23, 12, 0)), ("Thigh.R", new Vector3(28, 0, 0)), ("Shin.R", new Vector3(-16, 0, 0)), },
                Handle = .031f, First = -.09f, Fingers = 1.4f, At = new Vector3(-.48f, -.10f, -.10f), Along = new Vector3(-.75f, .55f, .35f), Elbow = new Vector3(-.4f, .3f, .6f),
                Sink = new Vector3(0, -.12f, 0), Stride = true,
                Flow = new Vector2(.95f, -.3f), Drag = .22f, Tones = new Vector4(.66f, .80f, .93f, .72f), Echo = new Vector2(-.055f, .018f),
                Wash = new Rect(-.10f, .02f, 1.5f, .86f), Form = new Vector4(1.6f, 1.1f, 3.1f, .10f), Bare = .6f
            };
            // Feathers of the firebird rise out of the streaks behind her shoulder.
            for (int i = 0; i < 5; i++)
                h.Back.AddRange(Run(3, 1.05f, .15f + .37f * i, .95f, Stroke(i % 2 == 0 ? Written : Sweep, i % 2 == 0 ? Light : Deep, i % 2 == 0 ? Body : Ink, .13f - .012f * i, .3f,
                    -.04f, .10f, -.22f - .02f * i, .24f - .03f * i, -.42f - .02f * i, .37f - .055f * i, -.62f - .05f * i, .53f - .085f * i)));
            // The dark strokes keep most of their paint, so the bright ones always have a ground to run on.
            h.Back.AddRange(Run(3, 1.2f, .55f, .55f, Stroke(Sweep, Deep, Ink, .33f, .75f, .08f, -.02f, -.12f, .01f, -.48f, .10f, -.98f, .26f)));
            h.Back.AddRange(Run(3, 1.3f, .80f, .95f, Stroke(Sweep, Light, Body, .24f, .7f, .06f, .01f, -.12f, .03f, -.48f, .11f, -.96f, .25f)));
            h.Back.AddRange(Run(3, 1.25f, .30f, .85f, Stroke(Sweep, Body, Deep, .17f, .6f, .12f, -.17f, -.20f, -.19f, -.55f, -.14f, -.98f, -.04f)));
            h.Back.AddRange(Run(4, 1.5f, .05f, 1f, Stroke(Dry, Accent, Light, .09f, .6f, .16f, .05f, -.16f, .07f, -.50f, .15f, -.90f, .27f)));
            h.Back.AddRange(Run(4, 1.4f, .60f, 1f, Stroke(Dry, Light, Body, .09f, .6f, .08f, -.25f, -.26f, -.27f, -.60f, -.23f, -.98f, -.15f)));
            h.Back.AddRange(Run(3, 1.3f, .90f, .7f, Stroke(Sweep, Ink, Ink, .13f, .6f, .34f, -.405f, -.05f, -.40f, -.45f, -.37f, -.98f, -.31f)));
            h.Back.AddRange(Run(4, 1.4f, .35f, 1f, Stroke(Dry, Accent, Body, .05f, .5f, .04f, -.335f, -.16f, -.345f, -.52f, -.31f, -.95f, -.24f)));
            for (int i = 0; i < 2; i++)
            {
                h.Back.Add(Adrift(3, .5f + .5f * i, -.42f, .03f, Splash(Spray, Light, Body, -.40f, -.30f + .03f * i, .34f - .06f * i, 168, i == 0)));
                h.Back.Add(Adrift(3, .45f + .5f * i, -.44f, .16f, Splash(Drops, Light, Body, -.32f, .20f, .44f, 170 + 160 * i)));
            }
            // A lash of fire leaves her back, winds round before her knees and streams away under the axe.
            for (int half = 1; half >= -1; half -= 2)
            {
                var lash = Run(2, 1.2f, .62f, 1, Stroke(Sweep, Light, Body, .066f, .7f, .02f, -.15f, .27f, -.13f, .43f, -.19f, .36f, -.27f, .10f, -.315f, -.22f, -.30f, -.58f, -.24f, -.95f, -.16f))[0];
                lash.Loose = true; lash.Pivot = new Vector2(0, -.215f); lash.Half = half; (half > 0 ? h.Back : h.Front).Add(lash);
            }
            // Two of the sparks pass behind her, clear of the axe and the face.
            for (int i = 0; i < 12; i++)
                (i == 2 || i == 7 ? h.Back : h.Front).Add(Adrift(2 + i % 2, .45f + i * .382f, -.62f, .13f + .02f * (i % 4), Dab(i % 8, Light, Body, -.62f + .098f * i, -.30f + .52f * ((i * 5) % 12) / 12f, .015f + .008f * (i % 3), 160 + 5 * (i % 4))));
            return h;
        }

        // Varr, Trial: he stands in his own sentence, the sword raised. A circle lies on the ground round him; behind him hangs his mark
        // as the game draws it: a broken ring in two hooks, one long stroke down and one short across.
        static SplashHand Haunted()
        {
            var h = new SplashHand(0x0b0815, 0x3a1680, 0x8b45f2, 0xd6b4ff, 0xefe8ff, 0xe0244a)
            {
                Clip = "Trial", Gear = "Sword", Frame = 11, View = 68, Tilt = -12, Lens = 46, Span = 2.66f, Middle = new Vector2(.0f, 1.035f),
                Bends = new[] { ("Thigh.L", new Vector3(-34, 0, -8)), ("Shin.L", new Vector3(34, 0, 0)), ("Thigh.R", new Vector3(16, 0, 14)), ("Shin.R", new Vector3(10, 0, 0)), ("Spine", new Vector3(12, -5, 0)), ("Head", new Vector3(2, 6, 0)) },
                // Both hands on the hilt, in a high guard beside his head.
                Handle = .026f, First = .024f, Second = -.092f, At = new Vector3(-.25f, .24f, -.42f), Along = new Vector3(-.50f, .80f, -.34f), Elbow = new Vector3(-.9f, -.35f, -.1f), Other = new Vector3(.5f, -.9f, -.3f),
                Sink = new Vector3(0, -.18f, 0), Stride = true,
                Flow = new Vector2(.95f, .3f), Drag = .26f, Tones = new Vector4(.50f, .64f, .82f, .85f), EchoShow = 0,
                Wash = new Rect(.0f, .02f, 1.45f, .90f), Form = new Vector4(1.3f, 1.1f, 9.4f, -.04f), Bare = .9f
            };
            const float mx = .13f, my = -.03f, r = .345f, cx = -.02f, cy = -.355f, flat = .25f;
            h.Back.AddRange(Run(3, 1.2f, .75f, .75f, Stroke(Dry, Ink, Ink, .34f, .8f, .60f, .52f, .63f, .10f, .58f, -.36f)));
            // The black under the ring stays; the violet goes round on it, its loaded end first.
            Round(h.Back, mx, my, 0, 0, 1, 0, Ring(Sweep, Ink, Ink, .19f, .6f, mx, my, r + .005f, 68, 282), Ring(Sweep, Ink, Ink, .17f, .6f, mx, my, r + .005f, 296, 392));
            h.Back.AddRange(Turning(-1, mx, my, Ring(Sweep, Body, Deep, .115f, .55f, mx, my, r, 70, 278), Ring(Sweep, Light, Body, .085f, .55f, mx, my, r * 1.03f, 299, 388),
                Ring(Line, Light, Light, .040f, .6f, mx, my, r * .82f, 96, 262)));
            h.Back.AddRange(Run(3, 1.2f, .60f, .45f, Stroke(Sweep, Ink, Ink, .17f, .7f, mx + .062f, .345f, mx + .055f, .0f, mx + .06f, -.46f)));
            h.Back.AddRange(Run(3, 1.15f, .85f, 1f, Stroke(Sweep, Light, Body, .105f, .45f, mx + .065f, .325f, mx + .055f, .02f, mx + .063f, -.42f)));
            h.Back.AddRange(Run(4, 1.1f, .80f, .9f, Stroke(Written, Light, Body, .070f, .7f, mx - .15f, .045f, mx + .06f, .055f, mx + .28f, .035f)));
            for (int i = 0; i < 6; i++)
            {
                float a = (205 + 24 * i) * Mathf.Deg2Rad, x = mx + r * Mathf.Cos(a), y = my + r * Mathf.Sin(a), run = .16f + .08f * ((i * 2) % 3);
                h.Back.AddRange(Run(4, .7f, .3f + .43f * i, 1f, Stroke(Written, i % 2 == 0 ? Deep : Body, i % 2 == 0 ? Ink : Deep, .018f + .007f * (i % 3), .4f, x, y, x + .003f, y - run * .5f, x, y - run)));
            }
            InkMark[] Circle()
            {
                var marks = new List<InkMark>
                {
                    Ring(Sweep, Body, Deep, .17f, .55f, cx, cy, .52f, 200, 75), Ring(Sweep, Body, Deep, .15f, .55f, cx, cy, .52f, 60, -50),
                    Ring(Sweep, Light, Body, .13f, .55f, cx, cy, .52f, -66, -150), Ring(Line, Light, Light, .055f, .8f, cx, cy, .375f, 170, -20), Ring(Line, Light, Light, .055f, .8f, cx, cy, .375f, -40, -175)
                };
                // Signs between the two rings: a long touch across and a short one beside it.
                for (int i = 0; i < 14; i++)
                {
                    float a = 360f / 14 * i; Vector2 at = On(cx, cy, a, .445f, 0), by = On(cx, cy, a + 5, .440f, 0);
                    marks.Add(Dab(i % 8, Paper, Light, at.x, at.y, .034f, a + (i % 3 == 0 ? 20 : -12))); marks.Add(Dab((i + 3) % 8, Light, Body, by.x, by.y, .022f, a + 80));
                }
                return marks.ToArray();
            }
            Round(h.Back, cx, cy, 234, 0, flat, 1, Turning(1, cx, cy, Circle())); Round(h.Front, cx, cy, 234, 0, flat, -1, Turning(1, cx, cy, Circle()));
            // A thin ribbon runs round his thighs, against the circle on the ground.
            h.Wisp(Line, Light, Body, .085f, -.01f, -.20f, .36f, .075f, 6, -2, .65f);
            for (int i = 0; i < 2; i++)
            {
                h.Back.Add(Adrift(3, .5f + .5f * i, -.10f, .36f, Splash(Drops, Body, Deep, -.46f, .04f, .34f, 100 + 150 * i)));
                h.Back.Add(Adrift(3, .55f + .5f * i, -.22f, .05f, Splash(Spray, Light, Body, -.38f, -.30f, .30f - .06f * i, 160, i == 0)));
            }
            // One of the flecks passes behind him, clear of the hilt.
            for (int i = 0; i < 9; i++)
                (i > 1 && i < 7 ? h.Back : h.Front).Add(Adrift(2 + i % 2, .45f + i * .382f, .06f - .015f * i, .42f, Dab((i * 3) % 8, Light, Body, -.60f + .125f * i, -.24f + .52f * ((i * 4) % 9) / 9f, .014f + .006f * (i % 3), 80 + 4 * i)));
            return h;
        }

        // Moss, Swarm: the cloud comes out of his cloak and goes round him, moths in the air and rats along the ground, before old bamboo.
        static SplashHand Plague()
        {
            var h = new SplashHand(0x0a1511, 0x0b5a3f, 0x2fb857, 0xc0ee42, 0xf1f5d3, 0xe6d34a)
            {
                Clip = "Swarm", Gear = "Bow", Frame = 13, View = 78, Tilt = -11, Lens = 46, Span = 2.14f, Middle = new Vector2(.16f, .84f),
                Bends = new[] { ("Head", new Vector3(17, 0, 0)) },
                Handle = .024f, At = new Vector3(.44f, -.02f, -.16f), Along = new Vector3(.95f, .20f, -.10f), Elbow = new Vector3(.3f, -1, .2f),
                Flow = new Vector2(.95f, .3f), Drag = .22f, Tones = new Vector4(.66f, .80f, .93f, .75f), EchoShow = 0,
                Wash = new Rect(-.04f, .03f, 1.40f, .86f), Form = new Vector4(1.6f, 1.1f, 5.7f, -.06f), Bare = .6f
            };
            const float cx = -.08f, cy = -.06f;
            // Sap climbs the bamboo.
            h.Back.AddRange(Run(2, 1.1f, .10f, .5f, Stroke(Line, Deep, Ink, .16f, .9f, .50f, -.60f, .52f, .0f, .57f, .62f)));
            h.Back.AddRange(Run(2, 1.4f, .50f, .9f, Stroke(Line, Body, Deep, .11f, .9f, .64f, -.60f, .63f, .0f, .64f, .62f)));
            h.Back.AddRange(Run(2, 1.1f, .70f, .5f, Stroke(Line, Deep, Ink, .12f, .9f, -.60f, -.60f, -.59f, .0f, -.53f, .62f)));
            h.Back.AddRange(Run(2, 1.4f, .25f, .9f, Stroke(Line, Light, Body, .08f, .9f, -.46f, -.60f, -.46f, .0f, -.42f, .62f)));
            for (int i = 0; i < 8; i++)
                h.Back.AddRange(Sway(i < 4 ? -.6f : .5f, -.6f, i % 2 == 0 ? 1.4f : -1.4f, Dab(i, Body, i % 3 == 0 ? Ink : Deep, i < 4 ? -.57f + .05f * i : .44f + .06f * (i - 4), .40f - .05f * (i % 4), .06f, i < 4 ? -28 - 14 * i : -150 + 16 * i)));
            // The coils go round him once in a loop, their loaded ends first, and everything that flies or falls rides on them.
            Round(h.Back, cx, cy, -20, 0, .60f, 0, Turning(1, cx, cy, Ring(Sweep, Deep, Ink, .23f, .8f, cx, cy, .47f, 215, 55), Ring(Sweep, Body, Deep, .18f, .8f, cx, cy, .43f, 60, -110), Ring(Sweep, Light, Body, .09f, .8f, cx, cy, .36f, 150, -20)));
            // The outer coils are whole circles: behind him above, before him below.
            InkMark[] Coil() => new[] { Ring(Sweep, Deep, Ink, .10f, .9f, cx, cy, .60f, 215, 75), Ring(Sweep, Body, Deep, .09f, .9f, cx, cy, .59f, 40, -90), Ring(Sweep, Light, Body, .075f, .9f, cx, cy, .61f, -120, -225) };
            Round(h.Back, cx, cy, -20, 0, .60f, 1, Turning(1, cx, cy, Coil())); Round(h.Front, cx, cy, -20, 0, .60f, -1, Turning(1, cx, cy, Coil()));
            // A young vine winds round his legs, faster than the coils.
            h.Wisp(Sweep, Light, Body, .050f, -.06f, -.25f, .37f, .085f, -7, 2, .30f);
            void Ride(float turn, float sway, float squash, System.Func<InkMark> mark)
            {
                Round(h.Back, cx, cy, turn, sway, squash, 1, Turning(1, cx, cy, mark())); Round(h.Front, cx, cy, turn, sway, squash, -1, Turning(1, cx, cy, mark()));
            }
            for (int i = 0; i < 9; i++)
            {
                float a = i * 137.5f + 40, r = .34f + .28f * ((i * 7) % 9) / 9f; Vector2 at = On(cx, cy, a, r, 0); int leaf = i;
                Ride(0, 5 + i % 4, .60f, () => Dab(leaf % 8, Light, leaf % 3 == 0 ? Deep : Body, at.x, at.y, .022f + .010f * (leaf % 3), a + 70 + 13 * (leaf % 5)));
            }
            for (int i = 0; i < 10; i++)
            {
                // The moths fly round him on the coils, the outer ones large. Above the middle they pass behind him, below it before him.
                float a = i * 137.5f, r = .30f + .32f * ((i * 3) % 10) / 10f, size = .045f + .035f * ((i * 7) % 5) / 4f; bool near = i % 3 == 0; int k = i;
                Vector2 at = On(cx, cy, a, near ? .57f + .03f * (i % 2) : r, 0);
                Ride(new[] { -84, 75, -126 }[i % 3], 3 + 2 * (i % 3), .66f, () => Moth(at.x, at.y, (near ? 1.9f : 1.7f) * size, a + 96, k % 3 == 1 ? Paper : k % 2 == 0 ? Light : Body, .1f + k * .37f));
            }
            // Rats run over the ground in slow motion, two kinds behind his boots and two before them.
            // Where they start keeps them apart: three to five are in the open at any moment.
            h.Rat(h.Back, 1, -1.496f, -.350f, .21f, 3.6f, 3, 7, 1.1f, false);
            h.Rat(h.Back, 0, -1.315f, -.385f, .24f, 3.9f, 3, 6, 3.9f, true);
            h.Rat(h.Front, 0, -1.202f, -.415f, .31f, 3.6f, 2, 6, .4f, true);
            h.Rat(h.Front, 1, -.857f, -.450f, .22f, 4.2f, 2, 10, 2.5f, false);
            // The bow and its arm stand before a dark sweep, not before the green coils.
            h.Back.AddRange(Run(1, 1, .8f, .15f, Stroke(Sweep, Ink, Ink, .27f, .7f, .02f, -.06f, .24f, .04f, .62f, .18f)));
            for (int i = 0; i < 2; i++)
            {
                h.Back.Add(Adrift(2, .5f + .5f * i, -.08f, .34f, Splash(Drops, Light, Body, .46f, -.12f, .38f, 40 + 150 * i)));
                h.Back.Add(Adrift(2, .55f + .5f * i, .22f, .10f, Splash(Spray, Light, Body, .44f, .21f, .28f - .05f * i, 24)));
            }
            return h;
        }

        // Torven, Frost Wall: he strikes the ground and it answers. Slabs of ice go up behind him, one after the other.
        static SplashHand Frost()
        {
            var h = new SplashHand(0x0a1026, 0x143c9e, 0x1f7ff5, 0x9cebff, 0xffffff, 0xe9fbff)
            {
                Clip = "IceWall", Gear = "Shield", Frame = 10, View = 66, Tilt = -8, Lens = 48, Span = 2.80f, Middle = new Vector2(.74f, .57f),
                Bends = new[] { ("Spine", new Vector3(22, 0, 0)), ("Chest", new Vector3(9, 0, 0)), ("Head", new Vector3(-20, 0, 0)) }, Sink = new Vector3(0, -.32f, .08f),
                Flow = new Vector2(.3f, .95f), Drag = .16f, Tones = new Vector4(.66f, .80f, .93f, .72f), EchoShow = 0,
                Wash = new Rect(-.12f, .06f, .88f, .62f), Form = new Vector4(1.5f, 1.1f, 7.7f, -.06f), Bare = .5f
            };
            // foot x, foot y, lean, height, width: the wall runs off to the right and grows; a few low slabs answer on the left.
            float[,] slabs = { { -.47f, -.27f, -.09f, .36f, .12f }, { -.30f, -.25f, -.05f, .48f, .13f }, { .06f, -.25f, .01f, .50f, .15f }, { .24f, -.26f, .05f, .64f, .15f },
                { .41f, -.28f, .08f, .76f, .17f }, { .60f, -.30f, .11f, .86f, .18f } };
            for (int i = 0; i < slabs.GetLength(0); i++)
            {
                float x = slabs[i, 0], y = slabs[i, 1], lean = slabs[i, 2], tall = slabs[i, 3], w = slabs[i, 4], at = .02f + .045f * i; int kind = i % 3;
                // The ink climbs each slab from its foot, black first, then blue over it, then the white edge.
                h.Back.AddRange(Run(2, 1.1f, .60f + .31f * i, .30f, Stroke(Sweep, Deep, Ink, w * 1.28f, .62f, x, y - .10f, x + lean, y + tall)));
                h.Back.AddRange(Run(2, 1.05f, .80f + .31f * i, .95f, Stroke(kind == 1 ? Dry : Sweep, kind == 0 ? Body : Light, kind == 0 ? Deep : Body, w, .5f, x + .02f, y - .08f, x + .02f + lean * .9f, y + tall * .86f)));
                h.Back.AddRange(Run(2, 1.2f, .15f + .31f * i, .5f, Stroke(Dry, Paper, Light, w * .42f, .4f, x - w * .28f, y, x - w * .22f + lean * .9f, y + tall * .80f)));
                // The light climbs the slabs one after the other, the ones next to the fist first.
                var sparks = new List<InkMark>(); var shine = new List<InkMark>(); Crack(sparks, shine, x + lean * .75f - w * .12f, y + tall * .74f, -100 + 24 * (i % 2), tall * .42f, .034f, i, Paper, 2, .62f - .16f * i, -.74f);
                h.Back.AddRange(shine); h.Back.AddRange(sparks);
            }
            // One great stroke sets off from the fist, runs along the foot of the wall and climbs it.
            h.Back.AddRange(Run(2, 1.25f, .55f, .35f, Stroke(Sweep, Deep, Ink, .22f, .55f, -.40f, -.34f, -.05f, -.36f, .26f, -.31f, .46f, -.12f, .47f, .12f, .41f, .30f, .45f, .43f)));
            var climb = Run(2, 1.25f, .72f, 1, Stroke(Sweep, Light, Body, .165f, .5f, -.40f, -.33f, -.05f, -.35f, .26f, -.30f, .455f, -.115f, .465f, .12f, .405f, .30f, .445f, .42f))[0];
            climb.Loose = true; h.Back.Add(climb);
            // Before him the ink runs out from under the fist in short streams.
            const float fx = -.41f, fy = -.315f;
            for (int i = 0; i < 6; i++)
            {
                float a = 186 + 25 * i, far = new[] { .19f, .23f, .30f, .36f, .40f, .37f }[i]; Vector2 mid = On(fx, fy, a + 9, far * .5f, 0), end = On(fx, fy, a - 4, far, 0);
                Round(h.Front, fx, fy, 0, 0, .40f, 0, Run(3, .9f, .55f + .38f * i, i % 2 == 0 ? .7f : 1, Stroke(Sweep, i % 2 == 0 ? Deep : Light, i % 2 == 0 ? Ink : Body, i % 2 == 0 ? .15f : .10f, .45f, fx, fy, mid.x, mid.y, end.x, end.y)));
            }
            // A cold ribbon goes round him on the ground, behind him and before his boots, under the rim of the shield.
            h.Wisp(Line, Light, Body, .095f, -.10f, -.262f, .55f, .236f, 0, -1, .30f);
            // From each blow a ring of ink widens over the ground, clear of the shield, and is gone before the next.
            for (int half = 1; half >= -1; half -= 2)
                foreach (var wave in new[] { Ring(Dry, Body, Deep, .052f, .6f, fx, fy, .285f, 118, -228), Ring(Line, Light, Body, .040f, .8f, fx, fy, .255f, -60, -400) })
                {
                    wave.Widens = true; wave.Passes = 3; wave.Start = .45f; wave.Pivot = new Vector2(fx, fy); wave.Squash = .40f; wave.Half = half; (half > 0 ? h.Back : h.Front).Add(wave);
                }
            // Drops slide outward with it.
            for (int i = 0; i < 8; i++)
            {
                float a = 184 + 23 * i; Vector2 near = On(fx, fy, a, .13f + .05f * (i % 3), 0), way = On(0, 0, a, .15f, 0); near.y = fy + (near.y - fy) * .6f;
                h.Front.Add(Adrift(3, .62f + .382f * i, way.x, way.y * .5f, Dab((i * 3) % 8, i % 3 == 0 ? Light : Body, i % 3 == 0 ? Body : Deep, near.x, near.y, .018f + .007f * (i % 3), a)));
            }
            // The cracks spread from under the fist one after the other and draw back.
            for (int i = 0; i < 9; i++)
            {
                var ground = new List<InkMark>(); var shine = new List<InkMark>(); Crack(ground, shine, fx, fy, 8 + 40 * i + 9 * (i % 2), .18f + .055f * (i % 3), .046f, 20 + i, i % 3 == 2 ? Light : Paper, 3, .30f + .382f * i, .58f);
                Round(h.Back, fx, fy, 0, 0, .36f, 0, shine.ToArray()); Round(h.Front, fx, fy, 0, 0, .36f, 0, ground.ToArray());
            }
            for (int i = 0; i < 2; i++)
            {
                h.Back.Add(Adrift(2, .5f + .5f * i, -.05f, .16f, Splash(Spray, Paper, Light, -.56f, -.22f, .40f - .08f * i, 112))); h.Back.Add(Adrift(2, .3f + .5f * i, .08f, .20f, Splash(Spray, Paper, Light, .22f, -.20f, .34f, 58)));
                h.Back.Add(Adrift(2, .45f + .5f * i, -.04f, .40f, Splash(Drops, Paper, Light, -.36f, .02f, .50f, 90 + 140 * i))); h.Back.Add(Adrift(2, .65f + .5f * i, .08f, .44f, Splash(Drops, Paper, Light, .46f, .06f, .38f, 20 + 140 * i)));
            }
            for (int i = 0; i < 11; i++)
                h.Back.Add(Adrift(2 + i % 2, .45f + i * .382f, .05f, .44f, Dab((i * 3) % 8, Paper, Light, -.60f + .115f * i, -.22f + .52f * ((i * 4) % 11) / 11f, .016f + .008f * (i % 3), 60 + 9 * i)));
            return h;
        }

        // Solvi, Last Stand: a ring of sun drawn in one breath behind her head, light standing up from the ground, sand rising round her.
        static SplashHand Holy()
        {
            var h = new SplashHand(0x1d1018, 0x86570b, 0xf6bd1c, 0xffe684, 0xfff8e0, 0x1fcabb)
            {
                Clip = "LastStand", Gear = "Wand", Frame = 13, View = 80, Tilt = -5, Lens = 44, Span = 2.84f, Middle = new Vector2(.05f, 1.13f),
                Bends = new[] { ("Head", new Vector3(19, 0, 9)), ("Arm.L", new Vector3(0, 0, 47)) },
                Handle = .027f, First = -.02f, At = new Vector3(-.50f, .28f, -.22f), Along = new Vector3(-.70f, .70f, -.16f), Elbow = new Vector3(-.5f, -1, .1f),
                Flow = new Vector2(.95f, .3f), Drag = .24f, Tones = new Vector4(.54f, .68f, .84f, .78f), EchoShow = 0,
                Wash = new Rect(-.04f, .02f, 1.4f, .92f), Form = new Vector4(1.4f, 1.1f, 12.7f, -.04f), Bare = .5f
            };
            const float cx = -.08f, cy = .10f, gx = -.08f, gy = -.36f;
            for (int i = 0; i < 5; i++)
            {
                float x = new[] { -.52f, -.38f, .28f, .42f, .56f }[i], top = new[] { .42f, .50f, .34f, .52f, .40f }[i];
                h.Back.AddRange(Run(3, 1, .7f + .37f * i, .8f, Stroke(Dry, Paper, Light, .10f, .5f, x, -.34f, x + (x - gx) * .10f, top)));
            }
            // The ring stays open at the top, where the wordmark stands.
            // So it does not turn: the gold runs round the arc, and the whole arc swings a little with it.
            h.Back.AddRange(Sway(cx, cy, 6, Run(3, 1.25f, .55f, .5f, Ring(Sweep, Ink, Ink, .19f, .5f, cx, cy, .41f, 141, 392))));
            h.Back.AddRange(Sway(cx, cy, 6, Run(3, 1.15f, .75f, .97f, Ring(Sweep, Light, Body, .135f, .6f, cx, cy, .305f, 146, 390))));
            InkMark[] Sand() => new[] { Ring(Dry, Body, Deep, .26f, .4f, gx, gy, .52f, 200, 40), Ring(Sweep, Body, Deep, .20f, .4f, gx, gy, .46f, 20, -140), Ring(Dry, Light, Body, .14f, .4f, gx, gy, .57f, -100, -230), Ring(Line, Accent, Accent, .09f, .5f, gx, gy, .60f, 60, -100) };
            Round(h.Back, gx, gy, 234, 0, .26f, 1, Turning(1, gx, gy, Sand())); Round(h.Front, gx, gy, 234, 0, .26f, -1, Turning(1, gx, gy, Sand()));
            // The teal ribbon runs round her skirt, against the sand.
            h.Wisp(Line, Paper, Accent, .125f, -.06f, -.17f, .37f, .080f, 7, -2, .60f);
            // The curl leaves the ground on the right and climbs behind her.
            h.Back.AddRange(Run(3, 1.1f, .65f, .9f, Stroke(Dry, Light, Body, .15f, .3f, .30f, -.38f, .52f, -.22f, .56f, .04f, .44f, .20f, .33f, .12f, .38f, .02f)));
            h.Back.AddRange(Run(3, 1, .35f, .95f, Stroke(Line, Accent, Accent, .06f, .5f, .28f, -.33f, .46f, -.20f, .50f, .03f, .42f, .13f, .37f, .08f)));
            for (int i = 0; i < 2; i++)
            {
                h.Back.Add(Adrift(3, .5f + .5f * i, -.06f, .34f, Splash(Drops, Light, Body, -.46f, .16f, .36f, 40 + 140 * i))); h.Back.Add(Adrift(3, .7f + .5f * i, .08f, .36f, Splash(Drops, Paper, Light, .30f, .02f, .44f, 90 + 140 * i)));
            }
            for (int i = 0; i < 11; i++)
                h.Back.Add(Adrift(2 + i % 2, .45f + i * .382f, .05f, .42f, Dab((i * 3) % 8, Light, i % 4 == 3 ? Accent : Body, -.60f + .11f * i, -.26f + .54f * ((i * 4) % 11) / 11f, .014f + .006f * (i % 3), 70 + 5 * i)));
            return h;
        }
    }
}
