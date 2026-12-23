using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Stone that opens over a fighter, drawn as glass: three sheets of the Stone shader for one renderer.
    /// Stub of P-WORLD-SHARP-1: only the solid sheet.</summary>
    public static class SeeThrough
    {
        /// <summary>The solid material itself and its two glass sheets. The caller owns and destroys the last two.</summary>
        public static Material[] Sheets(Material solid) => new[] { solid };

        /// <summary>Call after the solid material got another texture or number.</summary>
        public static void Match(Material[] sheets) { }
    }
}
