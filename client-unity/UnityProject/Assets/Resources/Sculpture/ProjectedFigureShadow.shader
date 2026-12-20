Shader "RogueHalla/Sculpture/ProjectedFigureShadow"
{
    Properties { _InkPage("Pose page", 2D) = "black" {} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Name "Projected ink"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Off ZWrite Off ZTest LEqual
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_RhShadowMask); SAMPLER(sampler_RhShadowMask);
            float4 _RhMapInfo, _RhSwitch;
            TEXTURE2D(_InkPage); SAMPLER(sampler_InkPage);
            float4 _InkPage_TexelSize;
            struct Input { float3 pos : POSITION; float2 uv : TEXCOORD0; half4 shade : COLOR; };
            struct Vary { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float2 tile : TEXCOORD1; half4 shade : COLOR; };
            Vary Vert(Input i)
            {
                Vary o;
                // Landscape does not write depth. Stone does, in its reserved
                // layer (52 +/- 10.8 minus height). Place this floor ink behind
                // stone and figures so it cannot stain roofs or raised faces.
                float3 w=TransformObjectToWorld(i.pos);
                w.z=70.;
                o.pos=TransformWorldToHClip(w);
                o.uv = i.uv;
                o.tile = float2(w.x, -w.y / .78);
                o.shade = i.shade;
                return o;
            }
            half Density(float2 at) { return SAMPLE_TEXTURE2D(_InkPage,sampler_InkPage,at).r; }
            half4 Frag(Vary i) : SV_Target
            {
                // Four tiny oblique feather samples. Padding keeps other poses out of the footprint.
                float2 a = _InkPage_TexelSize.xy * float2(.91, .48);
                float2 b = _InkPage_TexelSize.xy * float2(-.48, .91);
                half ink = Density(i.uv) * .32h + .17h * (Density(i.uv+a) + Density(i.uv-a) +
                                                         Density(i.uv+b) + Density(i.uv-b));
                // Existing wall/roof sun coverage already shades this ground.
                // Suppress a second sun shadow in that region.
                float visibility=1.;
                [branch] if (_RhSwitch.y>.5 && min(_RhMapInfo.x,_RhMapInfo.y)>0.)
                {
                    float2 tile=i.tile;
                    float2 uv=tile/_RhMapInfo.xy;
                    [branch] if (min(uv.x,uv.y)<0. || max(uv.x,uv.y)>=1.) visibility=0.;
                    else visibility=1.-saturate(SAMPLE_TEXTURE2D_LOD(_RhShadowMask,sampler_RhShadowMask,uv,0.).r);
                }
                return half4(i.shade.rgb,i.shade.a*ink*visibility);
            }
            ENDHLSL
        }
    }
}
