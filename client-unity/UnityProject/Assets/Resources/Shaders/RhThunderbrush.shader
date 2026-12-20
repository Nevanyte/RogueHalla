// Colour is linear at upload. Grain travels with the brush hair, never with the camera.
Shader "Roguehalla/Thunderbrush"
{
    Properties
    {
        [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest("Depth", Float) = 4
        [Enum(UnityEngine.Rendering.CompareFunction)] _HeroTest("Figure mask", Float) = 8
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite Off
        ZTest [_ZTest]
        Stencil { Ref 4 ReadMask 4 Comp [_HeroTest] }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        struct In { float4 pos : POSITION; float4 brush : TEXCOORD0; half4 col : COLOR; };
        struct Out { float4 pos : SV_POSITION; float4 brush : TEXCOORD0; half4 col : COLOR; };

        Out Vert(In i)
        {
            Out o;
            o.pos = TransformObjectToHClip(i.pos.xyz);
            o.brush = i.brush;
            o.col = i.col;
            return o;
        }

        float grain(float2 ij)
        {
            float3 p = frac(ij.xyx * float3(.1031, .1030, .0973));
            p += dot(p, p.yzx + 33.33);
            return frac((p.x + p.y) * p.z);
        }

        float wash(float2 p)
        {
            float2 cell = floor(p);
            float2 q = frac(p);
            q = q * q * (3.0 - 2.0 * q);
            return lerp(lerp(grain(cell), grain(cell + float2(1, 0)), q.x),
                        lerp(grain(cell + float2(0, 1)), grain(cell + 1), q.x), q.y);
        }

        half4 Frag(Out v) : SV_Target
        {
            // x follows the stroke and y crosses it. Negative pressure is a soft underpainting.
            float2 uv = v.brush.xy;
            float fibre = abs(uv.y);
            float width = max(.001, fwidth(uv.y));
            float wet = v.brush.z;
            half4 c = v.col;
            if (wet == 0)
            {
                float puddle = wash(uv * float2(7, 11)) * .62 + wash(uv * float2(19, 27)) * .38;
                c.rgb *= .65 + .56 * puddle;
                c.rgb += float3(.035, .018, .006) * puddle;
            }
            else if (wet < 0)
            {
                c.a *= (1-fibre) * (1-fibre);
            }
            else if (wet > 0)
            {
                float2 p = uv * float2(6, 13) + v.brush.w;
                p.y += .33 * wash(p * .46);
                float salt = grain(floor(p * float2(5.5, 2.1)));
                float hair = wash(p * float2(.51, 1));
                float pool = wash(p * float2(1.3, .38));
                // Filter the broken edge down to a coherent silhouette at game distance.
                float detail = saturate(1 - width * 3);
                float broken = (hair * .84 + salt * .28) * detail;
                float edge = 1.065 - wet * (.05 + broken * .65);
                float aa = min(.26, width * .55);
                c.a *= 1 - smoothstep(edge - aa, edge + aa, fibre);
                float gaps = smoothstep(.6, .94, hair) * smoothstep(.25, 1, fibre) * detail;
                c.a *= 1 - gaps * wet * .94;
                c.rgb *= 1 + wet * ((salt - .54) * .33 * detail + (pool - .5) * .71);
                c.rgb += float3(.044, .019, .006) * pool * wet;
            }
            return c;
        }
        ENDHLSL

        Pass
        {
            Tags { "LightMode"="Universal2D" }
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            ENDHLSL
        }
    }
}
