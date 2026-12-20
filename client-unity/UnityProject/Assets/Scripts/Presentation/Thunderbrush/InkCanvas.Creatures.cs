using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Regional attacks use anatomy and held implements even when they share a network weapon code.</summary>
    public sealed partial class InkCanvas
    {
        bool Creature(in PaintedPose pose, Set col, float w, float p)
        {
            var at = pose.Tip;
            float side = pose.Index == 1 ? -1 : 1;
            float grow = Ease(1.82f * p);
            switch (pose.Trace.Body)
            {
                case "EmberImp":
                    Wick(at, .75f * w, p, side);
                    CutAir(at, w, col, p, .51f, .15f * side);
                    break;
                case "CinderHound":
                    Bite(at, w, p, col);
                    Wick(at, .56f * w, p, side);
                    break;
                case "MagmaBrute":
                    SweepPath(pose, col, w * .56f, p);
                    Chop(at, col, w, p, .36f * side);
                    Fragments(at, col, w * .94f, p);
                    break;
                case "FlameCaller":
                    Wick(at, w * 1.26f, p, side);
                    Arc(at, .21f + grow * .27f, .28f + p, 4.27f, .15f * w, col.Deep, col.Light, .29f);
                    break;
                case "Wyrmling":
                    SweepPath(pose, col, .64f * w, p, 7);
                    Quill(at, at + V(.74f, .49f, .06f), V(.18f, -.05f, .11f), .27f * w, col, p);
                    Wick(at, w * .86f, p, side);
                    break;
                case "AshDrake":
                    Breath(at, col, w, p);
                    break;
                case "Bailiff":
                    SweepPath(pose, col, .3f * w, p);
                    Chop(at, col, w * .78f, p, -.18f);
                    break;
                case "ChainWarden":
                    Links(at, col, w, p);
                    break;
                case "Inquisitor":
                    SweepPath(pose, col, .18f * w, p, 3.6f);
                    CutAir(at, w * .73f, col, p, .87f, .079f * side);
                    Bow(at + V(-.14f, .35f), at + V(.58f, -.32f), V(.17f, .08f),
                        w * .086f, col.Light, col.Echo, .52f * p);
                    break;
                case "Pardoner":
                    Loose(at, col, w, p, .67f, true);
                    break;
                case "Executioner":
                    SweepPath(pose, col, w * .84f, p, 5.7f);
                    Chop(at, col, 1.33f * w, p, 0);
                    if (!_low) Dash(at + Lift(1.28f), at, w * .061f, Paper);
                    break;
                case "Gaoler":
                    Portcullis(at, col, w * 1.23f, p);
                    break;
                case "PlagueRat":
                    CutAir(at, .7f * w, col, p, .32f, -.052f);
                    Arc(at, .23f, 1.1f, 3.66f, .08f * w, col.Deep, col.Light, -.16f);
                    break;
                case "Bloatfly":
                    MothWing(at, col, .73f * w, p);
                    Arc(at, .18f + .23f * grow, .98f, 5.62f, .12f * w, col.Body, col.Light);
                    break;
                case "RotMonk":
                    Loose(at, col, w, p, .31f);
                    Thorn(at, .67f * w, p, side);
                    break;
                case "MiasmaWitch":
                    MothWing(at, col, .92f * w, p);
                    if (!_low) Scatter(at, 0, 2.1f, .66f, .108f * w, 6, p, col, .42f);
                    break;
                case "RatOgre":
                    Loose(at, col, w * 1.31f, p, .08f);
                    Fragments(at, col, w, p);
                    break;
                case "PoxBehemoth":
                    SweepPath(pose, col, .68f * w, p, 7);
                    LiftRing(at, .37f, .36f, .22f, .21f * w, p, 4.9f, Acid);
                    if (!_low) Scatter(at, 0, 2.27f, .91f, .138f * w, 9, p, col, .76f);
                    break;
                case "FrostWisp":
                    Seal(at + V(.22f, 0), .33f + .3f * grow, .48f, w * .16f, col.Body, col.Light, .56f);
                    Glint(at, .76f, .38f * w * Fade(p), col.Tip);
                    break;
                case "IceGolem":
                    SweepPath(pose, col, .54f * w, p);
                    Fragments(at + V(.18f, 0), col, 1.24f * w, p);
                    CutAir(at, w * 1.11f, col, p, .72f);
                    break;
                case "RimeStalker":
                    Claw(at, col, w, p, side);
                    break;
                case "FrostbowSentry":
                    Loose(at, col, w, p, .58f);
                    Fragments(at, col, w * .62f, p);
                    break;
                case "GlacialWarden":
                    Buckler(at, col, w * 1.12f, p, -.22f);
                    SplitIce(at + V(.18f, 0), col, w);
                    Fragments(at, col, .96f * w, p);
                    break;
                case "AvalancheTroll":
                    SweepPath(pose, col, .89f * w, p, 6.2f);
                    Chop(at, col, 1.18f * w, p, -.25f);
                    Fragments(at, col, w * 1.33f, p);
                    break;
                case "Acolyte":
                    Glint(at, .31f, .46f * w * Fade(p), col.Light);
                    CutAir(at, .72f * w, col, p, .51f, .055f);
                    break;
                case "SeraphShard":
                    LiftRing(at, .49f, .28f, .22f, .18f * w, -.81f, 5.73f, col);
                    Glint(at + V(.26f, 0), .84f, .45f * w * Fade(p), col.Tip);
                    break;
                case "Penitent":
                    Seal(at, .44f + .21f * grow, p + .8f, .13f * w, col.Body, col.Tip, .46f);
                    if (!_low) Scatter(at, 0, 2.25f, .64f, .13f, 6, p, Jade);
                    break;
                case "Zealot":
                    SweepPath(pose, col, .54f * w, p);
                    Arc(at, .43f, -1.18f, 2.73f, .18f * w, col.Body, col.Tip, .33f);
                    break;
                case "BloodSaint":
                    LiftRing(at, .42f * w, .51f * w, .23f, .18f * w, p, 5.77f, col);
                    Glint(at, .18f, .55f * w * Fade(p), col.Tip);
                    if (!_low) Scatter(at, 0, Tau, .69f, .087f, 8, p, col);
                    break;
                case "Archon":
                    SweepPath(pose, col, .37f * w, p);
                    CutAir(at, w, col, p, 1.23f);
                    Pinions(at, w, p);
                    break;
                case "Zombie":
                    Claw(at, Steel, (pose.OtherPalm.HasValue ? .58f : .78f) * w, p, side);
                    if (pose.OtherPalm.HasValue && !_low)
                        Claw(pose.OtherPalm.Value, Steel, .58f * w, p, -side);
                    break;
                default: return false;
            }
            return true;
        }

        void Bite(Vector3 point, float w, float p, Set col)
        {
            foreach (int s in BothSides)
            {
                var angle = V(-.21f, .39f * s, .11f);
                Bow(point + angle, point + V(.51f, 0), V(.13f, s * .16f),
                    .16f * w, col.Deep, col.Body, .8f * p);
                Bow(point + angle, point + V(.51f, 0), V(.13f, s * .16f),
                    .067f * w, col.Light, col.Tip, .76f * p);
            }
        }

        void Breath(Vector3 point, Set col, float w, float p)
        {
            for (int j = -1; j <= 1; j++)
            {
                var flare = point + V(j == 0 ? .91f : .69f, .48f * j, .17f - .11f * j);
                var bend = V(.069f, -.18f * j, .113f);
                Bow(point, flare, bend, .32f * w, col.Deep, col.Body, p * .53f);
                Bow(point, flare, bend, .15f * w, col.Light, col.Tip, p * .53f);
            }
            Glint(point, .68f, .47f * w * Fade(p), col.Tip);
            Scatter(point, 0, 1.5f, .92f, .087f, 7, p, col);
        }

        void Links(Vector3 point, Set col, float w, float p)
        {
            var tip = point + V(.64f + .41f * Ease(p), .24f, .04f);
            Bow(point, tip, V(-.05f, .19f, .07f), .17f * w, col.Deep, col.Body, p * .48f);
            int count = _low ? 3 : 5;
            for (int i = 0; i < count; i++)
            {
                float t = (i + .46f) / count;
                var c = Vector3.Lerp(point, tip, t) + V(0, .12f * Bell(t), .08f * Bell(t));
                Arc(c, .113f * w, .83f, 5.93f, .073f * w, col.Light, col.Tip, squeeze: i % 2 == 1 ? .36f : 1);
            }
        }

        void Pinions(Vector3 at, float w, float p)
        {
            foreach (int s in BothSides)
            for (int i = 0; i < (_low ? 1 : 3); i++)
            {
                var tail = at + V(-.29f + .12f * i, s * (.69f - .13f * i), .79f - .26f * i);
                Bow(tail, at + V(.54f, 0), V(.42f, .09f * s), .139f * w, i == 1 ? Jade.Light : Sun.Light,
                    Sun.Tip, p * .53f);
            }
        }
    }
}
