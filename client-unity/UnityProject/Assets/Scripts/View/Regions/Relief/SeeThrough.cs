using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Stone that opens over a fighter, drawn as glass: three sheets of the Stone shader for one renderer, in this order.
    /// The solid pixels; the depth of the nearest see-through surface; the colour of that surface, mixed with what is behind it.</summary>
    public static class SeeThrough
    {
        static readonly int Sheet = Shader.PropertyToID("_Sheet"), Mask = Shader.PropertyToID("_SheetMask"),
            Source = Shader.PropertyToID("_LipSource"), Target = Shader.PropertyToID("_LipTarget");

        /// <summary>The solid material itself and its two glass sheets. The caller owns and destroys the last two.</summary>
        public static Material[] Sheets(Material solid)
        {
            // A copy made with new Material(solid) kept the batcher's old values: make it from the shader.
            var sheets = new[] { solid, new Material(solid.shader) { name = solid.name + ", depth" }, new Material(solid.shader) { name = solid.name + ", glass" } };
            Match(sheets);
            return sheets;
        }

        /// <summary>Call after the solid material got another texture or number.</summary>
        public static void Match(Material[] sheets)
        {
            for (int i = 1; i < sheets.Length; i++)
            {
                sheets[i].CopyPropertiesFromMaterial(sheets[0]);
                sheets[i].renderQueue = sheets[0].renderQueue + i;
                sheets[i].SetFloat(Sheet, i);
                if (i == 1) { sheets[i].SetFloat(Mask, 0); continue; }
                sheets[i].SetFloat(Source, (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                sheets[i].SetFloat(Target, (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            }
        }
    }
}
