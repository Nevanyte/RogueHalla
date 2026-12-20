namespace Roguehalla.Client
{
    /// <summary>Conservative projected crown envelopes of pinned native art, in world units.</summary>
    // Includes runtime carry poses. Recheck after body, costume or motion changes.
    internal static class SculptedReadoutCrown
    {
        internal static bool TryGet(string key, out float crown)
        {
            switch (key)
            {
                case "Eldra": crown = 1.550f; return true;
                case "Varr": crown = 1.520f; return true;
                case "Moss": crown = 1.321f; return true;
                case "Torven": crown = 1.950f; return true;
                case "Solvi": crown = 1.908f; return true;
                case "EmberImp": crown = 0.798f; return true;
                case "CinderHound": crown = 1.386f; return true;
                case "MagmaBrute": crown = 1.330f; return true;
                case "FlameCaller": crown = 1.703f; return true;
                case "Wyrmling": crown = 1.700f; return true;
                case "AshDrake": crown = 1.890f; return true;
                case "Bailiff": crown = 1.537f; return true;
                case "ChainWarden": crown = 1.371f; return true;
                case "Inquisitor": crown = 1.396f; return true;
                case "Pardoner": crown = 1.207f; return true;
                case "Executioner": crown = 1.414f; return true;
                case "Gaoler": crown = 1.660f; return true;
                case "PlagueRat": crown = 1.423f; return true;
                case "Bloatfly": crown = 1.198f; return true;
                case "RotMonk": crown = 1.252f; return true;
                case "MiasmaWitch": crown = 1.352f; return true;
                case "RatOgre": crown = 1.427f; return true;
                case "PoxBehemoth": crown = 1.804f; return true;
                case "FrostWisp": crown = 0.779f; return true;
                case "IceGolem": crown = 1.347f; return true;
                case "RimeStalker": crown = 1.331f; return true;
                case "FrostbowSentry": crown = 1.635f; return true;
                case "GlacialWarden": crown = 1.740f; return true;
                case "AvalancheTroll": crown = 1.891f; return true;
                case "Acolyte": crown = 1.385f; return true;
                case "SeraphShard": crown = 0.995f; return true;
                case "Penitent": crown = 1.247f; return true;
                case "Zealot": crown = 2.111f; return true;
                case "BloodSaint": crown = 1.759f; return true;
                case "Archon": crown = 1.754f; return true;
                case "TrainingDummy": crown = 1.165f; return true;
                case "TrainingDummy_Shield": crown = 1.165f; return true;
                case "Zombie": crown = 1.156f; return true;
                default: crown = 0f; return false;
            }
        }
    }
}
