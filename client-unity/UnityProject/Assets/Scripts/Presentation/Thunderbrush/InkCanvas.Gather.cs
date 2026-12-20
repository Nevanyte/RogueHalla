using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Windup draws inward. A terminal can cut any of these drawings without firing a release.</summary>
    public sealed partial class InkCanvas
    {
        /// <summary>Local windup only. The confirmed landing and its warning own world-space geometry.</summary>
        public void GatherWish(InkMove move, Vector3 at, float angle, float phase, float size, uint seed, bool aimed)
        {
            if (!(phase >= 0 && phase < 1)) return;
            float p = _reduced ? .72f : phase;
            if (!Frame(at, angle, size, seed, _reduced ? .68f : .42f + .58f * Ease(p))) return;
            var floor = Lift(.075f);
            float aim = aimed ? 1f : 0f;
            switch (move)
            {
                case InkMove.Blaze:
                {
                    // Paired folded flame feathers draw into a high, forward-facing coal.
                    float gather = Ease(p), flare = Ease(Phase(.46f, .98f, p));
                    var coal = V(.22f * aim, 0, 1.17f + .18f * flare);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        for (int j = 0; j < (_low ? 2 : 3); j++)
                        {
                            float k = j / 2f;
                            var heel = V(-.84f + .29f * k + .22f * gather, side * (1.09f - .30f * gather + .17f * k), .20f + .22f * k);
                            var tip = coal + V(-.15f * k, side * (.12f + .12f * k), -.18f * k);
                            Brush(heel, heel + V(-.12f, side * .20f, .52f), tip + V(-.50f, side * .20f, -.12f), tip,
                                .30f - .06f * k, Thin(Fire.Deep, .52f), Fire.Tip, dry: .9f, standing: true);
                            Bow(heel + Lift(.05f), tip, V(-.26f, side * .20f, .29f), .066f, Fire.Body, Paper);
                        }
                    }
                    Glint(coal, .3f, .12f + .19f * flare, Fire.Tip);
                    break;
                }
                case InkMove.Swarm:
                {
                    // Three folded moths arrive in staggered inward hooks.
                    for (int j = 0; j < (_low ? 2 : 3); j++)
                    {
                        float q = Ease(Phase(j * .10f, .89f + j * .05f, p));
                        float a = .66f + j * 2.09f + q * 1.34f;
                        var moth = floor + Ray(a, 1.12f - .75f * q, .43f + .44f * q + .10f * j);
                        var tail = floor + Ray(a - .85f, 1.35f - .42f * q, .24f + .14f * j);
                        Bow(tail, moth, Ray(a - 1.57f, .30f, .20f), .13f, Thin(Moss.Deep, .18f), Moss.Light);
                        Moth(moth, a + 1.57f, .23f, .35f + .50f * q, false);
                    }
                    Glint(V(0, 0, .82f), .8f, .08f + .09f * p, Moss.Tip);
                    break;
                }
                case InkMove.Trial:
                {
                    // Unequal hanging ink curtains tighten toward the casting line.
                    float close = Ease(Phase(.05f, .90f, p));
                    for (int side = -1; side <= 1; side += 2)
                    {
                        for (int j = 0; j < (_low ? 1 : 2); j++)
                        {
                            float x = -.42f + .54f * j + .14f * aim;
                            float y = side * (1.04f - .36f * close + .12f * j);
                            var top = V(x, y, 1.53f - .15f * j);
                            var foot = V(x - .16f, y * .88f, .20f + .09f * j);
                            Brush(foot, foot + Lift(.38f), top + V(-.19f, side * .12f), top,
                                .19f, Thin(Dusk.Deep, .75f), Dusk.Body, dry: 1, standing: true);
                            Chain(top, foot + Lift(.15f), V(0, side * .12f), .059f, 3, p, Dusk.Light);
                        }
                    }
                    var left = V(-.23f, -.70f + .20f * (1 - close), 1.35f);
                    var right = V(-.23f, .70f - .20f * (1 - close), 1.35f);
                    Bow(left, right, Lift(.12f), .11f, Dusk.Deep, Dusk.Light);
                    Glint((left + right) * .5f + Lift(.12f), 0, .10f + .11f * close, Dusk.Tip);
                    break;
                }
                case InkMove.Freeze:
                case InkMove.IceWall:
                {
                    bool wall = move == InkMove.IceWall;
                    float q = Ease(Phase(.02f, .91f, p));
                    for (int j = -1; j <= 1; j++)
                    {
                        var foot = wall ? V(0, j * (1.00f - .24f * q), .08f) : V(-.64f + .30f * q, j * .50f, .12f);
                        var tip = wall ? V(.10f, j * (.91f - .17f * q), .72f + .51f * q + (j == 0 ? .28f : 0))
                            : V(.28f + .31f * q + .11f * aim, j * (.24f + .15f * (1 - q)), .82f + .36f * q + (j == 0 ? .22f : 0));
                        Ice(foot, tip, .15f + (j == 0 ? .065f : 0), j * .36f, .3f);
                        Bow(foot, tip, V(-.08f, j * .05f, .16f), .062f, Frost.Body, Frost.Tip);
                    }
                    if (!wall) Glint(V(.51f + .20f * aim, 0, 1.18f), .2f, .12f + .12f * q, Frost.Tip);
                    break;
                }
                case InkMove.LastStand:
                {
                    // A low corolla opens first, followed by a single ascending sunseed.
                    float open = Ease(Phase(.02f, .67f, p));
                    float rise = Ease(Phase(.34f, .99f, p));
                    Lotus(floor, -.32f + .23f * open, .58f + .36f * open, open, _low ? 6 : 10, Sun);
                    var sunseed = V(0, 0, .68f + .69f * rise);
                    Seal(sunseed, .22f + .17f * rise, .19f, .074f, Sun.Deep, Sun.Light, .6f);
                    Glint(sunseed + Lift(.06f), .78f, .12f + .18f * rise, Sun.Tip);
                    break;
                }
            }
        }

        public void Gather(InkMove move, Vector3 at, float angle, float phase, float size, int pigment, uint seed)
        {
            if (!(phase >= 0 && phase < 1) || move == InkMove.None) return;
            float p = _reduced ? .72f : phase;
            if (!Frame(at, angle, size, seed, _reduced ? .68f : .42f + .58f * Ease(p))) return;
            bool weapon = move >= InkMove.Sword && move <= InkMove.Fists;
            Set col = move switch
            {
                InkMove.Blaze => Fire, InkMove.Swarm => Moss, InkMove.Trial => Dusk,
                InkMove.LastStand => Sun, InkMove.Freeze or InkMove.IceWall => Frost, _ => Faction(pigment)
            };
            float press = p * p, r = (weapon ? .95f : 1.54f) - (weapon ? .47f : .87f) * press;
            var c = Lift(weapon ? .79f : .12f);
            if (weapon)
            {
                if (_reduced) return;
                float sign = move == InkMove.Axe ? -1 : 1;
                float mount = move == InkMove.Bow ? 0 : sign * .93f;
                var hand = c + Ray(mount, .61f, .17f);
                for (int j = -1; j <= 1; j += 2)
                {
                    var start = hand + V(-r, .31f * j);
                    Bow(start, hand, V(0, .17f * j), .11f, Thin(col.Deep, .035f), col.Light, press * .62f);
                }
                return;
            }
            int count = move == InkMove.Swarm ? 5 : 3;
            for (int i = 0; i < count; i++)
            {
                float a = Tau * (i / (float)count + p * .24f + press * .28f);
                float span = move == InkMove.Swarm ? 1.14f : 2.02f;
                var tip = c + Ray(a + span, r * .58f, .81f + p * .34f);
                Arc(c, r, a, span, .172f, Thin(col.Deep, .13f), col.Body, .81f + p * .34f, -.42f * r);
                Arc(c, r, a, span, .074f, Thin(col.Light, .16f), col.Tip, .81f + p * .34f, -.42f * r);
                if (move == InkMove.Swarm) Moth(tip, a, .22f, .32f + Wave(p * 2 + i * .16f) * .27f, false);
                else if (move == InkMove.Trial)
                    Chain(tip, tip - Lift(.72f), Ray(a, .29f), .075f, 4, p * 2, Dusk.Light);
                else if (move == InkMove.Freeze || move == InkMove.IceWall)
                    Ice(tip - Lift(.44f), tip, .085f, a, .44f);
                else if (move == InkMove.LastStand) Glint(tip, a, .17f, Sun.Tip);
                else Brush(tip, tip + V(.42f, 0), tip - V(.11f, .24f), tip + Lift(.65f), .22f, Fire.Body, Fire.Tip, standing: true);
            }
        }

        /// <summary>The same drawing is sampled once per actual wall tile. No extrapolated segment or radius.</summary>
        public void WallTile(Vector3 at, float angle, float phase, uint seed)
        {
            if (!(phase >= 0 && phase < 1) || !Frame(at, angle, 1, seed, Fade(phase, .39f))) return;
            float t = _reduced ? .4f : phase;
            float rise = Ease(t * 4.3f) * (1 - .43f * t);
            var foot = V(0, 0, .06f);
            for (int j = -1; j <= 1; j++)
            {
                var a = foot + V(.29f * j, 0, 0);
                var b = a + V(.13f * j, 0, (.77f + .53f * Dice(5 + j)) * rise);
                Ice(a, b, .217f, 0, Dice(15 + j));
            }
            Scatter(foot, 1.57f, Tau, .44f, .062f, 5, t, Frost, 1f);
        }
    }
}
