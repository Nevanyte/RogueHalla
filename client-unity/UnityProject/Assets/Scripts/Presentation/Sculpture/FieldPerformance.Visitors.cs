namespace Roguehalla.Client
{
    /// <summary>Quiet personal gestures for visitors. The free arm and folio acknowledge a public quest return.</summary>
    internal readonly partial struct FieldPerformance
    {
        static bool Archivist(string id) => id is "QuestArchivist" or "QuestArchivist_Fire" or
            "QuestArchivist_Frost" or "QuestArchivist_Plague" or "QuestArchivist_Holy" or
            "QuestArchivist_Sentenced";

        void Visitor()
        {
            // Each keeper has a different point of attention. Do not animate a
            // transaction here. An actual receipt still requires the public row.
            (float crest, int side, int chin) = rig.id switch
            {
                "Apothecary" => (.31f, 1, 7),
                "BargainHag" => (.41f, -1, -5),
                "CoatScout" => (.24f, 1, -3),
                "SoulBroker" => (.43f, -1, 4),
                "WanderingVillager" => (.35f, 1, 4),
                "QuestArchivist" => (.4f, 1, 4),
                "QuestArchivist_Fire" => (.31f, -1, 4),
                "QuestArchivist_Frost" => (.46f, 1, 4),
                "QuestArchivist_Holy" => (.51f, -1, -6),
                "QuestArchivist_Plague" => (.29f, 1, 4),
                "QuestArchivist_Sentenced" => (.48f, -1, 4),
                _ => (0f, 0, 0)
            };
            if (side == 0) return;
            float inhale = Pulse(phase, .015f, crest, .93f) - .17f * Pulse(phase, .7f, .86f, 1);
            float shoulder = Pulse(phase, .10f, crest + .12f, .995f);
            float sleeve = Pulse(phase, .16f, crest + .17f, 1);
            float look = side * (Pulse(phase, .01f, crest - .035f, .7f) - .4f * Pulse(phase, .48f, .74f, .966f));
            if (rig.id == "QuestArchivist_Plague") look += .35f * Pulse(phase, .42f, .56f, .71f);
            Turn("Spine", 2.1f*inhale, side*2.9f*shoulder);
            Turn("Head", chin*inhale, 8*look, 1.9f*shoulder);
            Turn("Shoulder -1", -4.4f*shoulder, 2.8f*look, 4.5f*sleeve);
            Turn("Elbow -1", -4.9f*sleeve, 1.4f*look);
            Turn("Shoulder 1", 2.5f*shoulder, side*2*inhale);
            switch (rig.id)
            {
                case "Apothecary": Turn("Offered tincture", -2.1f*inhale - 2.5f*shoulder, -5*shoulder); break;
                case "SoulBroker": Turn("Suspended soul seal", -6*sleeve, 10*inhale); break;
                case "BargainHag": Turn("Elbow 1", 5.5f*shoulder, -3*sleeve); break;
                case "WanderingVillager": Turn("Elbow 1", 3.8f*sleeve, 2.6f*inhale); break;
            }
        }

        void Acknowledge(float frame)
        {
            float focus = Pulse(frame, 1, 10.8f, 20.8f) - .12f * Pulse(frame, 15, 19, 24);
            float sleeve = Pulse(frame, 3, 13.8f, 24);
            float lead = Pulse(frame, 1.5f, 10.5f, 22);
            Turn("Head", 13*focus, 4*sleeve);
            Turn("Shoulder -1", -23*lead, 9*sleeve, 14*sleeve);
            Turn("Elbow -1", -20*sleeve, -8*lead);
            Turn("Shoulder 1", 5*focus, 0, -4*focus);
            Turn("Elbow 1", 8*sleeve);
            Turn("Held folio", 9*sleeve);
        }
    }
}
