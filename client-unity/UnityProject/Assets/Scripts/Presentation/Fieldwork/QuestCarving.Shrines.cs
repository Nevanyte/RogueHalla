using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Models the Warren, Rime and Sanctum contacts, including their moving parts and pivots.</summary>
    internal sealed partial class QuestCarving
    {
        static QuestCarving BuildShrines(FieldBook book, string key, Cut s, Cut t)
        {
            QuestCarving Join(float height, Motion move, float x = 0, float z = 0) =>
                new QuestCarving(book, key, s, t, V(x, height, z), move);

            switch (key)
            {
                case "waystone":
                    s.Lathe(.08f, .26f, .43f, .29f, Pine, 5);
                    s.Lathe(.26f, .34f, .32f, .32f, Brass, 5);
                    t.Gem(V(0, 0), V(.22f, .32f, .18f), Jade, 4);
                    return Join(.72f, Motion.Hover);

                case "palisade":
                    for (int i = -1; i <= 1; i++)
                    {
                        s.Box(V(i * .31f, .37f), V(.21f, .75f, .22f), Wood);
                        s.Shaft(V(i * .31f, .74f), V(i * .31f, 1.02f), .16f, 0, Iron, 4);
                    }
                    s.Box(V(0, .54f, -.14f), V(1.05f, .13f, .1f), Brass);
                    t.Box(V(0, -.14f), V(.29f, .32f, .09f), Ruby, 45);
                    return Join(.63f, Motion.Bell, 0, -.22f);

                // Warren. Chipped stone, bent wood, malachite and violet.
                case "tunnel":
                    s.Arc(V(0, .42f), .43f, .135f, Pine, -8, 196);
                    for (int i = -1; i <= 1; i+=2)
                        s.Box(V(i * .43f, .18f), V(.26f, .42f, .45f), Moss);
                    s.Box(V(0, .86f, -.05f), V(.27f, .34f, .27f), Brass);
                    t.Rod(V(0, 0), V(0, -.17f), .04f, Coal);
                    t.Gem(V(0, -.27f), V(.17f, .22f, .17f), Gold, 5);
                    t.Gem(V(0, -.27f, -.11f), V(.085f, .13f, .1f), Light);
                    return Join(.8f, Motion.Bell, 0, -.22f);

                case "barrow_run":
                    s.Gem(V(0, .14f), V(.56f, .19f, .46f), Pine);
                    s.Gem(V(-.08f, .31f), V(.39f, .17f, .36f), Moss);
                    s.Box(V(0, .59f), V(.45f, .67f, .32f), Iron, -9);
                    s.Box(V(0, .7f), V(.88f, .19f, .29f), Pine, -9);
                    s.Box(V(0, .68f, -.185f), V(.29f, .29f, .1f), Gold, 36);
                    t.Box(V(0, 0), V(.23f, .23f, .1f), Jade, 45);
                    return Join(.68f, Motion.Turn, 0, -.26f);

                case "the_bargain":
                    s.Lathe(0, .17f, .42f, .22f, Dusk);
                    s.Shaft(V(0, .14f), V(0, .94f), .135f, .04f, Brass);
                    t.Rod(V(-.5f, 0), V(.5f, 0), .046f, Gold);
                    t.Gem(V(0, 0, -.02f), V(.13f, .17f, .13f), Acid);
                    for (int i = -1; i <= 1; i += 2)
                    {
                        float x = i * .42f;
                        t.Rod(V(x, 0), V(x, -.32f), .027f, Light);
                        t.Shaft(V(x, -.38f), V(x, -.26f), .065f, .235f, Brass);
                        t.Gem(V(x, -.23f), V(.12f, .115f, .13f), i < 0 ? Ruby : Jade);
                    }
                    return Join(.87f, Motion.Balance);

                case "a_cruel_joke":
                    s.Lathe(0, .16f, .43f, .26f, Pine);
                    s.Rod(V(0, .1f), V(0, .67f), .069f, Wood);
                    t.Gem(V(0, 0), V(.45f, .44f, .28f), Dusk);
                    foreach (int sign in new[] { -1, 1 })
                    {
                        t.Shaft(V(.24f * sign, .18f), V(.5f * sign, .48f), .154f, .026f, Lilac);
                        t.Box(V(sign * .17f, .06f, -.25f), V(.22f, .087f, .08f), Acid, 25 * sign);
                        t.Shaft(V(.15f * sign, -.13f, -.24f), V(.19f * sign, -.32f, -.24f), .08f, 0, Light);
                    }
                    return Join(.65f, Motion.Rock);

                case "a_bone_to_pick":
                    s.Gem(V(0, .58f), V(.41f, .4f, .32f), Pearl);
                    s.Box(V(0, .31f, -.09f), V(.44f, .36f, .36f), Light);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        s.Gem(V(side * .155f, .58f, -.278f), V(.1f, .115f, .08f), Coal);
                        s.Box(V(side * .09f, .225f, -.29f), V(.044f, .15f, .05f), Iron);
                    }
                    // A curved yew limb, taut string and nocked green fletching.
                    // The bow rocks beside the skull, clear of the eye sockets.
                    t.Arc(V(-.35f, 0), .68f, .061f, Moss, -58, 116);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        var tip = V(.01f, side * .577f);
                        t.Rod(tip, V(-.46f, -.16f), .018f, Light);
                        t.Gem(tip, V(.068f, .085f, .066f), Brass);
                    }
                    t.Rod(V(-.46f, -.16f), V(.38f, -.16f), .033f, Wood);
                    t.Box(V(-.36f, -.16f), V(.21f, .115f, .073f), Acid);
                    t.Shaft(V(.35f, -.16f), V(.59f, -.16f), .116f, 0, Pearl, 4);
                    return Join(.51f, Motion.Rock, .31f, -.33f);

                case "forager":
                    Bowl(s, Pine, Gold);
                    t.Gem(V(0, -.11f), V(.25f, .18f, .18f), Jade);
                    for (int i = -1; i <= 1; i++)
                        t.Gem(V(.245f * i, .225f - .1f * i * i), V(.101f, .147f, .13f), Acid);
                    return Join(.74f, Motion.Breathe);

                case "feed_or_hunt":
                    Bowl(s, Pine, Gold);
                    t.Rod(V(0, -.26f), V(0, .35f), .052f, Acid);
                    for (int i = 0; i < 4; i++)
                    {
                        float side = i % 2 == 0 ? -1 : 1;
                        t.Shaft(V(0, -.17f + .11f * i), V(side * (.44f - .05f * i), .08f + .11f * i, .04f * i),
                            .12f, .025f, i < 2 ? Moss : Acid, 5);
                    }
                    t.Gem(V(0, .37f), V(.115f, .145f, .105f), Flame);
                    return Join(.67f, Motion.Breathe);

                // Rime. Pale ice against blue pine silhouettes.
                case "rime_hunt":
                    s.Arc(V(-.25f, .56f), .55f, .073f, Blue, -78, 156);
                    s.Rod(V(-.14f, 0), V(-.14f, 1.11f), .028f, Pearl);
                    for (int i = -1; i <= 1; i += 2)
                        s.Shaft(V(.12f, .55f + i * .39f), V(.38f, .55f + i * .5f), .1f, 0, Ice);
                    Arrow(t, Ice, Blue);
                    return Join(.55f, Motion.Rock, 0, -.1f);

                case "whispers_in_the_brush":
                    for (int i = 0; i < 5; i++)
                    {
                        float a = 2 * Mathf.PI * i / 5;
                        var p = V(.43f * Mathf.Sin(a), .46f - .17f * Mathf.Cos(a), -.4f * Mathf.Cos(a));
                        s.Shaft(V(0, .03f), p, .18f, .024f, i % 2 == 0 ? Pine : Teal);
                    }
                    t.Arc(V(0, 0), .22f, .045f, Ice);
                    t.Box(V(0, 0), V(.21f, .21f, .17f), Gold, 45);
                    return Join(.74f, Motion.Hover);

                case "even_skeletons_get_cold":
                    s.Rod(V(0, .03f), V(0, 1.02f), .05f, Wood);
                    s.Rod(V(-.38f, .87f), V(.38f, .87f), .05f, Brass);
                    t.Lathe(-.74f, -.05f, .48f, .28f, Blue);
                    t.Lathe(-.74f, -.64f, .5f, .48f, Ice);
                    t.Box(V(0, -.33f, -.365f), V(.08f, .58f, .06f), Gold);
                    foreach (int sign in new[] { -1, 1 })
                    {
                        t.Shaft(V(.22f * sign, -.1f), V(.51f * sign, -.49f), .16f, .1f, Pine);
                        t.Gem(V(.22f * sign, -.02f), V(.24f, .18f, .25f), Pearl);
                    }
                    t.Gem(V(0, -.12f, -.32f), V(.115f, .11f, .11f), Ruby);
                    return Join(.9f, Motion.Wave);

                case "lost_brother":
                    s.Arc(V(0, .62f), .47f, .075f, Blue, 117, 303);
                    s.Lathe(.04f, .2f, .4f, .19f, Pine);
                    t.Gem(V(0, 0), V(.26f, .48f, .24f), Ice, 5);
                    t.Arc(V(0, 0), .3f, .043f, Gold, 4, 326, 64);
                    t.Gem(V(0, .06f, -.23f), V(.08f, .14f, .065f), Pearl, 4);
                    return Join(.62f, Motion.Turn);

                // Sanctum. Ivory, turquoise, gold and warm stone.
                case "light_bay":
                    s.Lathe(0, .16f, .59f, .49f, Teal, 4);
                    s.Lathe(.16f, .23f, .54f, .54f, Gold, 4);
                    for (int i = -1; i <= 1; i += 2)
                        s.Shaft(V(.4f * i, .22f), V(.51f * i, .65f), .113f, .015f, Pearl, 4);
                    t.Gem(V(0, 0), V(.22f, .38f, .21f), Jade);
                    t.Arc(V(0, 0), .35f, .044f, Light, 0, 360, 62);
                    return Join(.68f, Motion.Hover);

                case "pilgrims_path":
                    s.Lathe(0, .14f, .59f, .54f, Light, 4);
                    s.Lathe(.12f, .23f, .49f, .47f, Brass, 4);
                    s.Arc(V(0, .7f, .11f), .44f, .065f, Gold);
                    t.Gem(V(0, 0), V(.145f, .15f, .18f), Jade);
                    for (int i = 0; i < 6; i++)
                    {
                        var d = Quaternion.AngleAxis(i * 60, Vector3.forward) * Vector3.up;
                        t.Shaft(d * .13f, d * .37f, .085f, .008f, i % 2 == 0 ? Gold : Pearl, 4);
                    }
                    return Join(.7f, Motion.Orbit);

                case "gatecrasher":
                    for (int i = -1; i <= 1; i += 2)
                    {
                        s.Box(V(i * .43f, .49f), V(.2f, .92f, .32f), Pearl);
                        s.Box(V(i * .43f, .14f), V(.31f, .21f, .46f), Brass);
                    }
                    s.Box(V(0, .99f), V(1.22f, .21f, .47f), Light);
                    s.Box(V(0, .98f, -.26f), V(.22f, .22f, .09f), Ruby, 45);
                    for (int i = -1; i <= 1; i++)
                        t.Shaft(V(i * .19f, .29f), V(i * .19f, -.3f), .067f, .037f, Iron);
                    t.Box(V(0, .19f), V(.65f, .12f, .16f), Brass);
                    return Join(.44f, Motion.Gate);

                case "letters":
                    s.Lathe(.02f, .16f, .41f, .34f, Brass);
                    t.Box(V(0, 0), V(.92f, .59f, .17f), Pearl);
                    for (int side = -1; side <= 1; side += 2)
                        t.Rod(V(.44f * side, .26f, -.105f), V(0, -.07f, -.105f), .038f, Brass);
                    t.Gem(V(0, -.05f, -.16f), V(.16f, .16f, .08f), Ruby, 8);
                    t.Box(V(0, -.04f, -.22f), V(.1f, .1f, .035f), Gold, 45);
                    return Join(.67f, Motion.Hover);

                case "stay_a_while":
                    Bowl(s, Teal, Gold);
                    for (int i = 0; i < 7; i++)
                    {
                        float a = 2 * Mathf.PI * i / 7;
                        var d = V(Mathf.Sin(a), 0, -Mathf.Cos(a));
                        s.Shaft(d * .2f + V(0, .34f), d * .61f + V(0, .58f), .157f, 0, Pearl, 5);
                    }
                    t.Gem(V(0, 0), V(.24f, .32f, .24f), Jade);
                    t.Arc(V(0, 0), .34f, .029f, Light, 0, 303, 57);
                    return Join(.83f, Motion.Breathe);

                case "trade_up":
                    for (int i = 0; i < 3; i++)
                    {
                        float h = .22f + .125f * i, x = -.35f + .35f * i;
                        s.Rod(V(x, .03f), V(x, h), .21f, Brass, 8);
                        s.Rod(V(x, h), V(x, h + .065f), .22f, Light, 8);
                    }
                    t.Rod(V(0, 0, -.069f), V(0, 0, .069f), .34f, Gold, 9);
                    t.Box(V(0, 0), V(.29f, .29f, .19f), Teal, 45);
                    return Join(.88f, Motion.Turn);
                default:
                    return null;
            }
        }
    }
}
