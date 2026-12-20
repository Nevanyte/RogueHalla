Shader "RogueHalla/Wardrobe/Thread"
{
    Properties
    {
        _Floor ("Foot line", Float) = 0
        _Weight ("Trail weight", Float) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Off ZWrite Off ZTest LEqual Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Paint
            #pragma fragment Ink
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Floor, _Weight;
            CBUFFER_END
            struct Vertex { float3 p : POSITION; float4 pigment : COLOR; };
            struct Pixel { float4 clip : SV_POSITION; float4 pigment : COLOR; float2 paper : TEXCOORD0; };
            Pixel Paint(Vertex v)
            {
                Pixel o;
                float3 w=TransformObjectToWorld(v.p);
                w.z+=18.1+clamp((_Floor-GetCameraPositionWS().y)*.80228,-10.,10.);
                o.clip=TransformWorldToHClip(w);
                o.paper=w.xy;
                o.pigment=float4(v.pigment.rgb,v.pigment.a*_Weight);
                return o;
            }
            float4 Ink(Pixel p):SV_Target
            {
                // Break the line with stationary paper grain. No screen-space flicker while walking.
                float2 xy = p.paper;
                float fold = sin(dot(xy,float2(16.,23.))+.39*sin(xy.x*11.));
                float tooth = sin(dot(xy,float2(32.,-31.))+fold)*cos(xy.y*39.+.67*fold);
                float body = smoothstep(-.91,-.23,fold*.59+tooth*.68);
                float dry = saturate(.83+.23*tooth+.19*fold);
                return float4(p.pigment.rgb*(1.+.09*fold), p.pigment.a*dry*(.23+.77*body));
            }
            ENDHLSL
        }
    }
}
