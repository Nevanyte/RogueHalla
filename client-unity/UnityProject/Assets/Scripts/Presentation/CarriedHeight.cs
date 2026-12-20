using Roguehalla.Net;

namespace Roguehalla.Client
{
    /// <summary>Presentation height of the observed carried weapon. Hold this value through
    /// turning and attacks so the name stays still while the arm or the blade moves.</summary>
    internal static class CarriedHeight
    {
        internal static float Fit(string key, WeaponId? held, float body)
        {
            if (held != WeaponId.Sword && held != WeaponId.Wand && held != WeaponId.Axe) return body;
            switch (key)
            {
                case "Eldra": return held == WeaponId.Sword ? 1.91f : held == WeaponId.Wand ? 1.92f : 2.00f;
                case "Varr": return held == WeaponId.Sword ? 1.88f : held == WeaponId.Wand ? 2.05f : 2.03f;
                case "Moss": return held == WeaponId.Sword ? 1.52f : held == WeaponId.Wand ? 1.72f : 1.81f;
                case "Torven": return held == WeaponId.Sword ? 2.27f : held == WeaponId.Wand ? 2.20f : 2.42f;
                case "Solvi": return held == WeaponId.Sword ? 2.14f : held == WeaponId.Wand ? 2.14f : 2.19f;
                default: return body;
            }
        }
    }
}
