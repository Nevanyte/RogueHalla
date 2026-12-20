using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Builds the articulated Gallows and Scorch signs and selects the shape for the current step.</summary>
    internal sealed partial class QuestCarving
    {
        // These are artwork captions from the server's direction, used only to
        // vary the sculpture at the first mark. Any other wording, including a
        // translated objective, retains the general model for that quest.
        internal static string Illustration(Roguehalla.Net.QuestRowView row) => (row.Def, row.Objective) switch
        {
            ("two_banners", "Take flag to rival outpost") => "gallows_standard",
            ("two_banners", "Take the rival banner" or "Bring flag to Gallows") => "rival_standard",
            ("let_him_cook", "Gather the apple") => "apple",
            ("let_him_cook", "Gather wildberries") => "berries",
            ("let_him_cook", "Gather turtle stew") => "stew",
            ("barrow_run", "Visit the Warren tunnel") => "tunnel",
            ("feed_or_hunt", "Feed the Warren Forager") => "forager",
            ("pilgrims_path", "Visit the light bay") => "light_bay",
            _ => row.Def
        };

        internal static string Secondary(string key) => key switch
        {
            "the_warden" => "palisade",
            "let_him_cook" or "feed_or_hunt" or "pilgrims_path" or "barrow_run" => "waystone",
            _ => key
        };

        // Each small assembly is a navigation sign. No shape on the field
        // constitutes a pickup, an actor or a new collision surface.
        internal static QuestCarving Build(FieldBook book, string key)
        {
            var enamel = Enamel(book, key);
            if (enamel != null) return enamel;

            var s = new Cut();
            var t = new Cut();
            QuestCarving Join(float height, Motion move, float x = 0, float z = 0) =>
                new QuestCarving(book, key, s, t, V(x, height, z), move);

            switch (key)
            {
                // Gallows. Forged violet iron, garnet and hot brass.
                case "the_warden":
                    s.Arc(V(0, .52f), .32f, .094f, Iron, -24, 228);
                    s.Box(V(0, .32f), V(.83f, .54f, .46f), Coal);
                    s.Box(V(0, .35f, -.21f), V(.68f, .34f, .1f), Ruby);
                    s.Box(V(0, .05f), V(.88f, .11f, .5f), Brass);
                    t.Arc(V(0, 0), .12f, .058f, Gold);
                    t.Rod(V(.09f, -.09f), V(.42f, -.42f), .057f, Light);
                    t.Rod(V(.29f, -.29f), V(.18f, -.4f), .06f, Gold);
                    return Join(.42f, Motion.Rock, -.07f, -.34f);

                case "hold_the_fort":
                case "watchtowers":
                    bool frost = key == "watchtowers";
                    int stone = frost ? Pine : Iron, trim = frost ? Ice : Gold;
                    s.Lathe(.05f, .52f, .53f, .37f, stone, 4);
                    s.Box(V(0, .52f), V(.82f, .12f, .72f), trim);
                    s.Box(V(0, .28f, -.36f), V(.21f, .3f, .12f), Coal);
                    for (int i = -1; i <= 1; i += 2)
                        s.Box(V(.3f * i, .65f), V(.2f, .22f, .66f), frost ? Pearl : Iron);
                    if (frost)
                    {
                        s.Lathe(.71f, 1.01f, .63f, .08f, Blue, 4);
                        s.Lathe(.82f, 1.06f, .48f, .04f, Pearl, 4);
                        t.Gem(V(0, 0), V(.105f, .19f, .12f), Ice);
                        t.Arc(V(0, 0), .21f, .037f, Gold);
                        return Join(.57f, Motion.Bell, 0, -.41f);
                    }
                    s.Rod(V(-.16f, .54f), V(-.16f, 1.29f), .047f, Gold);
                    Pennant(t, Ruby, Light);
                    return Join(1.18f, Motion.Wave, -.16f);

                case "bounty_hunter":
                    s.Arc(V(0, .52f), .42f, .085f, Ruby);
                    s.Arc(V(0, .52f), .24f, .05f, Gold);
                    s.Gem(V(0, .52f), V(.14f, .14f, .11f), Light);
                    Arrow(t, Gold, Ruby);
                    return Join(.52f, Motion.Rock, 0, -.17f);

                case "smugglers_run":
                    s.Box(V(0, .31f), V(.86f, .57f, .62f), Wood);
                    s.Box(V(0, .54f), V(.91f, .13f, .66f), Brass);
                    s.Box(V(0, .31f), V(.11f, .66f, .71f), Light);
                    s.Box(V(0, .325f), V(.94f, .1f, .72f), Light);
                    t.Box(V(0, -.08f), V(.28f, .37f, .065f), Ruby, -12);
                    t.Box(V(0, -.08f, -.05f), V(.13f, .13f, .04f), Gold, 45);
                    return Join(.44f, Motion.Bell, .13f, -.42f);

                case "gallows_standard":
                case "rival_standard":
                case "two_banners":
                    s.Lathe(0, .18f, .39f, .22f, Iron);
                    s.Rod(V(-.15f, .03f), V(-.15f, 1.11f), .06f, Brass);
                    s.Shaft(V(-.15f, 1.05f), V(-.15f, 1.32f), .12f, 0, Light, 4);
                    if (key == "two_banners")
                    {
                        s.Box(V(-.35f, .54f), V(.32f, .44f, .09f), Teal, -12);
                        s.Box(V(-.35f, .54f, -.07f), V(.14f, .14f, .06f), Light, 45);
                    }
                    Pennant(t, key == "rival_standard" ? Teal : Ruby, Gold);
                    return Join(1.02f, Motion.Wave, -.15f);

                // Scorch. Black basalt silhouettes split by copper and molten seams.
                case "ember_walk":
                    Bowl(s, Coal, Rust);
                    t.Shaft(V(-.03f, -.24f), V(.11f, .48f), .26f, 0, Flame);
                    t.Shaft(V(-.15f, -.27f, -.05f), V(-.32f, .22f), .17f, 0, Brass);
                    t.Shaft(V(.13f, -.27f, -.08f), V(.34f, .13f), .19f, 0, Gold);
                    t.Gem(V(.02f, -.08f, -.23f), V(.14f, .24f, .11f), Light);
                    return Join(.67f, Motion.Flame);

                case "the_burning_crown":
                    s.Lathe(0, .19f, .44f, .33f, Coal);
                    s.Lathe(.13f, .21f, .37f, .45f, Flame);
                    t.Lathe(-.2f, .02f, .39f, .45f, Brass);
                    t.Lathe(-.19f, -.12f, .43f, .43f, Light);
                    for (int i = 0; i < 7; i++)
                    {
                        float a = i * 2 * Mathf.PI / 7;
                        var d = V(Mathf.Sin(a), 0, -Mathf.Cos(a));
                        var tip = d * .54f + V(0, i == 0 ? .45f : .29f);
                        t.Shaft(d * .36f, tip, .19f, .035f, Gold, 4);
                        t.Gem(tip, V(.067f, .08f, .067f), Ruby, 5);
                    }
                    t.Box(V(0, -.045f, -.46f), V(.19f, .19f, .085f), Ruby, 45);
                    return Join(.54f, Motion.Hover);

                case "apple":
                case "let_him_cook":
                    Bowl(s, Rust, Light);
                    t.Gem(V(-.1f, 0), V(.27f, .245f, .25f), Ruby);
                    t.Gem(V(.09f, .01f), V(.235f, .22f, .23f), Flame);
                    t.Rod(V(0, .13f), V(.05f, .38f), .031f, Wood);
                    t.Shaft(V(.04f, .27f), V(.29f, .43f), .09f, .01f, Acid, 5);
                    if (key == "let_him_cook")
                        for (int i = 0; i < 3; i++)
                            s.Gem(V(-.27f + i * .205f, .4f, -.32f), V(.12f, .12f, .12f), i == 1 ? Lilac : Dusk);
                    return Join(.68f, Motion.Rock);

                case "berries":
                    Bowl(s, Pine, Ice);
                    for (int i = 0; i < 6; i++)
                    {
                        float a = i * Mathf.PI / 3;
                        t.Gem(V(.255f * Mathf.Cos(a), -.08f, .22f * Mathf.Sin(a)),
                            V(.175f, .165f, .18f), i % 2 == 0 ? Dusk : Lilac);
                    }
                    t.Gem(V(0, .09f), V(.205f, .19f, .2f), Dusk);
                    t.Shaft(V(0, .22f), V(-.32f, .4f), .125f, 0, Moss, 5);
                    t.Shaft(V(0, .22f), V(.26f, .46f), .106f, 0, Acid, 5);
                    return Join(.64f, Motion.Turn);

                case "stew":
                    Bowl(s, Rust, Gold);
                    s.Lathe(.41f, .43f, .45f, .45f, Flame);
                    s.Rod(V(.19f, .4f), V(.56f, .86f), .049f, Wood);
                    for (int i = -1; i <= 1; i++)
                    {
                        var a = V(i * .22f, -.19f, -.04f);
                        var b = V(i * .22f - .063f, .02f);
                        t.Shaft(a, b, .035f, .051f, Light, 5);
                        t.Shaft(b, a + V(.04f, i == 0 ? .58f : .43f), .051f, .006f, Pearl, 5);
                    }
                    return Join(.74f, Motion.Breathe);

                case "elite_slayer":
                    s.Gem(V(0, .28f), V(.34f, .26f, .26f), Coal);
                    foreach (int i in new[] { -1, 1 })
                    {
                        s.Shaft(V(i * .16f, .26f), V(i * .55f, .67f), .19f, .035f, Flame);
                        s.Shaft(V(i * .51f, .6f), V(i * .48f, .91f), .1f, 0, Gold);
                    }
                    t.Shaft(V(0, -.26f), V(0, .54f), .16f, .016f, Light, 4);
                    t.Box(V(0, -.12f, -.05f), V(.53f, .08f, .175f), Brass);
                    t.Gem(V(0, -.11f, -.14f), V(.12f, .15f, .07f), Ruby);
                    return Join(.61f, Motion.Hover, 0, -.11f);

                case "tuber_eats":
                    Bowl(s, Wood, Brass);
                    t.Gem(V(0, 0), V(.43f, .29f, .33f), Brass);
                    t.Gem(V(.19f, .05f, -.23f), V(.13f, .12f, .08f), Moss);
                    t.Gem(V(-.19f, -.05f, -.26f), V(.09f, .1f, .07f), Wood);
                    t.Shaft(V(-.06f, .22f), V(.2f, .49f), .115f, 0, Acid);
                    t.Shaft(V(-.06f, .22f), V(-.3f, .36f), .095f, 0, Moss);
                    return Join(.65f, Motion.Rock);
            }
            return BuildShrines(book, key, s, t);
        }

        static void Pennant(Cut t, int cloth, int trim)
        {
            // Two rigid folds joined along their common hem at the mast.
            t.Box(V(.23f, -.24f), V(.46f, .48f, .073f), cloth);
            t.Box(V(.52f, -.2f, .03f), V(.19f, .4f, .085f), cloth, 12);
            t.Box(V(.31f, -.035f, -.05f), V(.62f, .065f, .05f), trim);
            t.Box(V(.23f, -.24f, -.055f), V(.18f, .18f, .05f), trim, 45);
        }

        static void Bowl(Cut s, int clay, int trim)
        {
            s.Lathe(.01f, .09f, .32f, .26f, clay);
            s.Lathe(.08f, .36f, .23f, .48f, clay);
            s.Lathe(.32f, .41f, .51f, .49f, trim);
        }

        static void Arrow(Cut c, int shaft, int flight)
        {
            c.Rod(V(-.38f, .38f), V(.22f, -.22f), .044f, shaft);
            c.Shaft(V(.14f, -.14f), V(.41f, -.41f), .15f, 0, Pearl, 4);
            c.Box(V(-.31f, .31f), V(.31f, .168f, .085f), flight, -45);
        }
    }
}
