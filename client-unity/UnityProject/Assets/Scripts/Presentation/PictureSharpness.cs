using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Roguehalla.Client
{
    /// <summary>Edge smoothing of one quality level: samples for the shapes, SMAA for the edges drawn inside a shader.</summary>
    public static class PictureSharpness
    {
        public static void Apply(UniversalRenderPipelineAsset pipeline, Camera camera, QualityRow row)
        {
            if (pipeline) pipeline.msaaSampleCount = row.Samples;
            if (!camera) return;
            camera.allowMSAA = true;
            var data = camera.GetUniversalAdditionalCameraData();
            data.antialiasing = row.SmoothEdges ? AntialiasingMode.SubpixelMorphologicalAntiAliasing : AntialiasingMode.None;
            data.antialiasingQuality = AntialiasingQuality.High;
        }
    }
}
