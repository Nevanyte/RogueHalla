using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Roguehalla.Client
{
    /// <summary>Edge smoothing of one quality level: samples for the shapes, SMAA for the edges drawn inside a shader.
    /// Stub of P-WORLD-SHARP-1: does nothing.</summary>
    public static class PictureSharpness
    {
        public static void Apply(UniversalRenderPipelineAsset pipeline, Camera camera, QualityRow row) { }
    }
}
