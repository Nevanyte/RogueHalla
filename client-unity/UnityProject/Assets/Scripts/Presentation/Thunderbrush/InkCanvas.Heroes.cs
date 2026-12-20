using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Class fittings change pressure, colour and finish. All moving edges start from the authored socket.</summary>
    public sealed partial class InkCanvas
    {
        void Champion(in PaintedPose pose, Set col, float w, float p)
        {
            var tip = pose.Tip;
            string who = pose.Trace.Body;
            bool fire = who == "Eldra", ice = who == "Torven", sun = who == "Solvi";
            bool dusk = who == "Varr", fen = who == "Moss";
            float sign = pose.Index == 1 ? -1 : 1;
            switch (pose.Weapon)
            {
                case InkMove.Sword:
                    if (dusk)
                    {
                        var hilt = V(.41f, tip.y * .52f, tip.z - .17f);
                        Quill(hilt, tip + V(.42f, 0), V(.11f, .021f), .21f * w, col, p);
                        CutAir(tip, w * .76f, col, p, .82f);
                        break;
                    }
                    SweepPath(pose, col, w * (ice ? .56f : fen ? .32f : .43f), p, fen ? 3.8f : 5.6f);
                    if (ice) Fragments(tip, col, w, p);
                    else if (sun) Silk(pose, p, w, sign);
                    else if (fire) Wick(tip, w, p, sign);
                    else if (fen) Thorn(tip, w, p, sign);
                    break;
                case InkMove.Axe:
                    SweepPath(pose, col, w * (fen ? .71f : .65f), p, ice || sun ? 6.7f : 5);
                    if (sun) Silk(pose, p, w, sign);
                    else if (dusk || fen) Chop(tip, col, w, p, dusk ? 0 : .28f);
                    else if (ice) Fragments(tip, col, w, p);
                    else Wick(tip, w, p, sign);
                    break;
                case InkMove.Fists:
                    if (fen) Claw(tip, Acid, w, p, sign);
                    else if (sun)
                    {
                        SweepPath(pose, Jade, .34f * w, p, 5.6f);
                        Silk(pose, p, w * .79f, sign);
                    }
                    else if (fire)
                    {
                        CutAir(tip, w * 1.28f, col, p, .59f);
                        Wick(tip, .82f * w, p, sign);
                    }
                    else
                    {
                        SweepPath(pose, col, .39f * w, p, ice ? 4.8f : 3.1f);
                        Chop(tip, col, w * .78f, p, dusk ? .13f : 0);
                        if (ice) Fragments(tip, col, w * .63f, p);
                    }
                    break;
                case InkMove.Bow:
                    Loose(tip, col, w, p, fen ? .17f : sun ? .85f : ice ? .67f : .51f, dusk);
                    if (fire) Wick(tip, .75f * w, p, sign);
                    if (ice) Fragments(tip, col, w * .49f, p);
                    if (sun) LiftRing(tip, .52f, .68f, .23f, .067f * w, .31f, 5.93f, Jade);
                    break;
                case InkMove.Wand:
                    SweepPath(pose, col, .22f * w, p, 3.8f);
                    if (sun)
                    {
                        LiftRing(tip, .44f, .55f, .37f, .155f * w, -.41f, 5.89f, col);
                        CutAir(tip, w * 1.17f, col, p, .71f);
                    }
                    else if (fen) MothWing(tip, col, w, p);
                    else if (fire)
                    {
                        Wick(tip, w * 1.21f, p, sign);
                        CutAir(tip, w, col, p, .67f, -.11f);
                    }
                    else if (ice)
                    {
                        SplitIce(tip, col, w);
                        Fragments(tip, col, w, p);
                    }
                    else
                    {
                        CutAir(tip, w, col, p, .63f);
                        Glint(tip, .57f, .31f * w * Fade(p), Garnet.Light);
                    }
                    break;
                case InkMove.Shield:
                    if (dusk) Portcullis(tip, col, w, p);
                    else
                    {
                        float tilt = fen ? .4f : fire ? -.29f : ice ? -.14f : .05f;
                        Buckler(tip, col, w, p, tilt);
                        if (sun) Glint(tip + V(.29f, 0), .69f, .54f * w, col.Tip);
                        if (ice) Fragments(tip, col, w * .74f, p);
                        if (fire) Wick(tip, .77f * w, p, sign);
                        if (fen) Thorn(tip, .81f * w, p, sign);
                    }
                    break;
            }
        }

        void Silk(in PaintedPose pose, float p, float w, float sign)
        {
            var a = pose.At(pose.Trace.Mark - 3.2f);
            var b = pose.Tip;
            float t = Ease(p);
            var lift = V(.14f, .12f * sign, -.26f);
            Bow(b + V(.09f, 0), a + lift, V(.25f, -.14f * sign, -.11f),
                .103f * w, Jade.Light, Jade.Tip, Phase(.52f, 1, p), .45f + .55f * t);
            if (!_low) Bow(b, a + lift, V(.26f, -.17f * sign, -.17f), .046f * w,
                Jade.Body, Jade.Light, .09f, .43f + t * .56f);
        }

        void Wick(Vector3 centre, float w, float p, float side)
        {
            for (int j = 0; j < (_low ? 1 : 3); j++)
            {
                var spark = centre + V(.054f * j, side * (.19f - j * .17f), .08f);
                var tip = spark + V(.42f - .13f * j, side * (.37f - j * .24f), .27f + j * .11f);
                var bend = V(.12f, -.18f * side, .07f);
                Brush(spark, spark + bend, tip - bend, tip + Lift(.08f * p),
                    w * (.23f - .044f * j), Fire.Body, Fire.Light, .4f * p, 1, .92f, -.73f, 8);
                Bow(spark, tip, -bend * .32f, w * .069f, Fire.Light, Fire.Tip, p * .7f);
            }
        }

        void Thorn(Vector3 point, float w, float p, float side)
        {
            var bend = V(.13f, -.28f * side);
            var root = point + V(-.22f, .04f);
            var tip = point + V(.32f, .28f * side, .23f);
            Bow(root, tip, bend, .24f * w, Moss.Body, Acid.Tip, Ease(p) * .6f);
            if (!_low) Scatter(point, .22f, 2.6f, .51f, .11f * w, 6, p, Acid, .27f);
        }

        void Loose(Vector3 point, Set col, float w, float p, float tilt, bool wings = false)
        {
            float reach = .49f * w * (1 - .46f * p);
            for (int sign = -1; sign <= 1; sign += 2)
            {
                var limb = point + V(-.21f, sign * (.84f - tilt) * reach, sign * tilt * 1.53f * reach);
                var end = point + V(.38f, sign * .038f);
                var bend = V(.13f, sign * .16f, sign * .079f);
                Bow(limb, end, bend, w * (wings ? .27f : .18f), col.Deep, col.Light, p * .72f);
                Bow(limb, end, bend, .069f * w, col.Echo, col.Tip, p * .82f);
                if (wings && !_low) Bow(limb - V(.24f, 0), point, bend, .14f * w, col.Body, col.Echo, .49f * p);
            }
            CutAir(point, .75f * w, col, p, .57f);
        }
    }
}
