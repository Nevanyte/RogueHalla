namespace Roguehalla.Client
{
    /// <summary>The ribcage leads each rest pose. Staggered turns follow the weight of the head, arms and tail.</summary>
    internal readonly partial struct FieldPerformance
    {
        float Breath(float crest, float settle = 0) =>
            Pulse(phase, 0, crest, 1) - settle * Pulse(phase, crest + .05f, (1 + crest)*.5f + .06f, 1);

        void Breathe()
        {
            float chest = Breath(.42f), follow = Breath(.57f, .09f), weight = Breath(.67f, .05f);
            float look = Pulse(phase, .06f, .33f, .68f) - .26f * Pulse(phase, .48f, .75f, .97f);
            float flick = Pulse(phase, .18f, .55f, .78f) - .28f * Pulse(phase, .61f, .81f, .99f);
            switch (rig.id)
            {
                case "EmberImp":
                    Torso("Squat imp", -3*chest, 5*look, 2*follow, .013f*chest);
                    Turn("Imp arm", 18*follow, -5*chest, 9*look);
                    Turn("Imp arm.001", -12*look, 0, -6*follow);
                    Turn("Imp tail", -10*weight, 25*flick);
                    break;
                case "CinderHound":
                    Torso("Lean running body", -1.1f*chest, look, 0, .009f*chest);
                    Turn("Neck hinge", -7*look, 9*look);
                    Turn("Long muzzle", 4*follow, 6*chest, -3*look);
                    Turn("Whiplike tail", 6*follow, -15*flick, -4*chest);
                    break;
                case "MagmaBrute":
                    float heavy = Breath(.53f);
                    Torso("Basalt mass", -2.75f*heavy, 2.7f*heavy, -1.9f*look, .014f*heavy);
                    Turn("Basalt arm", 8*follow, 0, -4*weight);
                    Turn("Basalt arm.001", -6*chest, 0, 4*weight);
                    break;
                case "FlameCaller":
                    Torso("Ritual body", 2.9f*chest, 3.3f*follow, 0, .012f*look);
                    Turn("Robe arm", 9*follow, 0, 3*look);
                    Turn("Robe arm.001", -5*look, 0, -2*follow);
                    Turn("Firebrand grip", 4*follow, -4*chest);
                    Turn("Brand flame", -12*flick, 3*follow, -8*weight);
                    break;
                case "Wyrmling":
                    Torso("Mass pivot", -1.7f*chest, 1.2f*follow, 0, .009f*chest);
                    Turn("Head joint", 4*look, 7.5f*look, -2*follow);
                    Turn("Tail hinge", 0, -7.2f*follow, 2*look);
                    Turn("Tail blade hinge", 1.4f*weight, -5*flick, -2*weight);
                    break;
                case "Executioner":
                    Torso("Torso pivot", 1.6f*chest, -2.3f*follow, 0, .015f*chest);
                    Turn("Hood pivot", 8*look, -6*chest, 2*follow);
                    Turn("Shoulder 1", -1.6f*chest, 2.3f*follow);
                    Turn("Shoulder -1", 7*follow, -3*look, 4*weight);
                    break;
                case "Gaoler":
                    Torso("Iron torso", 1.5f*follow, 2.8f*chest, -1.9f*look, .012f*chest);
                    Turn("Arm -1", 3.3f*follow, -2.2f*weight);
                    Turn("Gate shield grip", -3*weight, -1.3f*chest, 2.5f*flick);
                    break;
                case "Pardoner":
                    Turn("Spine", 2.8f*chest, -3.3f*follow);
                    Turn("Neck and mask", -5.5f*chest, -8.6f*look, 2.8f*weight);
                    Turn("Coat tail 1", 3.4f*follow, 3*look);
                    Turn("Coat tail -1", 4.7f*weight, 2.4f*look);
                    break;
                case "RotMonk":
                    Turn("Spine", -3.3f*chest, 2.2f*follow);
                    Turn("Neck and mask", 6.7f*follow, 6.2f*look, -4*weight);
                    Turn("Shoulder -1", 3.7f*chest, 1.8f*look);
                    break;
                case "RatOgre":
                    Torso("Hunched mass", 2.2f*chest, -2.6f*look, -1.6f*follow, .016f*chest);
                    Turn("Tail", 3.4f*weight, 13*flick);
                    Turn("Root launcher grip", -.8f*follow);
                    break;
                case "PoxBehemoth":
                    Torso("Low marsh mass", -.8f*chest, 1.6f*look, 0, .008f*chest);
                    float sniff = Pulse(phase, .09f, .28f, .5f) + .67f*Pulse(phase, .43f, .61f, .94f);
                    Turn("Snout hinge", -7*sniff, -3*chest);
                    Turn("Swinging censer", 6*look, 3*weight, -8*follow);
                    break;
                case "IceGolem":
                    Torso("Glacier torso", -2.2f*Breath(.54f), 1.7f*chest, 1.4f*follow, .014f*chest);
                    Turn("Glacier arm", 8*follow, -2*look, -4*weight);
                    Turn("Glacier arm.001", -5.7f*chest, 2*weight, 3*follow);
                    break;
                case "RimeStalker":
                    Torso("Long feline body", -chest, -1.4f*look, 0, .006f*chest);
                    Turn("Feline neck", 3.6f*chest, -14*look, 4*follow);
                    Turn("Long plume tail", 3*weight, 18*follow - 5*flick, -3.4f*look);
                    break;
                case "FrostbowSentry":
                    // Both hands travel with the undrawn bow.
                    Torso("Sentry stance", -2*chest, 5.4f*look, 1.9f*follow, .016f*chest, .012f*follow);
                    break;
                case "GlacialWarden":
                    Torso("Armoured core", 1.3f*follow, 2.8f*look, -1.6f*chest, .012f*chest);
                    Turn("Arm.001", -2.3f*chest, -1.5f*look);
                    Turn("Slab grip", 2.1f*weight, 2.4f*follow, 1.3f*weight);
                    break;
                case "AvalancheTroll":
                    Torso("Hunched troll mass", 2*Breath(.54f), -1.6f*chest, 1.1f*follow, .018f*chest);
                    Turn("Long arm", 7.6f*follow, 0, 3*look);
                    Turn("Long arm.001", -2.7f*chest, 1.8f*follow);
                    Turn("Ice axe grip", 2.5f*weight, -1.2f*follow, 2.5f*look);
                    break;
                case "Acolyte":
                    Torso("Linen body", -2.4f*chest, -3.3f*look, 0, .012f*chest);
                    Turn("Acolyte arm.001", -8*follow, 4*look, -4*weight);
                    Turn("Scarf fall", 11*flick, 6*follow, 4*weight);
                    break;
                case "SeraphShard":
                    Turn("Floating eye", -6*chest, 9.6f*look);
                    Turn("Marble wing hinge", -7*weight, 6*follow, 10*chest);
                    Turn("Marble wing hinge.001", -8*follow, -6*weight, -12*follow);
                    break;
                case "Penitent":
                    Torso("Bowed mass", 4.6f*chest, 2.2f*follow, 0, -.012f*chest);
                    Turn("Burden halo", -4.2f*follow, 3*weight, 3.8f*look);
                    Turn("Hanging arm.001", -7*follow, 0, -2*weight);
                    break;
                case "Zealot":
                    Torso("Massive zealot", -1.8f*chest, -3.5f*follow, 0, .012f*chest);
                    Turn("Heavy arm", 6.7f*follow, 0, 2.1f*weight);
                    Turn("Heavy arm.001", -4.5f*chest, 0, -2.4f*look);
                    Turn("Crescent grip", 3.1f*follow, 2.1f*weight);
                    break;
                case "BloodSaint":
                    Torso("Slender saint", -2.4f*chest, 2.6f*look, 0, .018f*chest);
                    Turn("Prayer arm", -5*follow, 3*look, 3.8f*follow);
                    Turn("Prayer arm.001", -4.2f*weight, -3*look, -3.4f*weight);
                    break;
                case "Archon":
                    Torso("Swordsman mass", -1.2f*chest, 1.6f*look, 0, .012f*chest);
                    Turn("Sword arm.001", 1.9f*look);
                    for (int i = 0; i < 3; i++)
                    {
                        float fan = Pulse(phase, .025f+i*.08f, .39f+i*.095f, .88f+i*.06f);
                        Spread(i, (1.8f-i*.4f)*fan, (-5.4f+i*.88f)*fan, (-2.2f+i*.5f)*fan);
                    }
                    break;
                default: Visitor(); break;
            }
        }
    }
}
