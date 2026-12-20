Shader "RogueHalla/Guild Hall/Lacquer"
{
    Properties
    {
        _Hour ("Hall light", Float) = 0
        _House ("Chosen house", Float) = -1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" "RenderType"="Opaque" }
        Pass
        {
            Name "Lacquer"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Off ZWrite On ZTest LEqual
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vertex
            #pragma fragment Pigment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
               float _Hour, _House;
            CBUFFER_END
            struct Stone { float3 p : POSITION; half4 c : COLOR; };
            struct Sample
            {
                float4 clip : SV_POSITION;
                half4 c : TEXCOORD0;
                float2 tile : TEXCOORD1;
            };
            Sample Vertex(Stone i)
            {
                Sample o;
                float2 room=float2(448,288)+i.p.xy*float2(32,-32);
                float3 positionOS=i.p;
                // The tags are constant on each face, assigned to material groups at export.
                if (i.c.a < .25)
                {
                    float end=smoothstep(6.,52.,room.y);
                    positionOS.x+=end*end*(.050*sin(_Hour*1.84+room.y*.044+room.x*.013)+.018*sin(_Hour*2.94));
                }
                o.clip = TransformObjectToHClip(positionOS);
                o.c = i.c;
                o.tile = room;
                return o;
            }
            float Hash(float2 p)
            {
                float3 n=frac(p.xyx*float3(.1031,.103,.0973));
                n+=dot(n,n.yzx+33.33);
                return frac((n.x+n.y)*n.z);
            }
            float Bloom(float2 p)
            {
                float2 st=floor(p), f=frac(p);
                float a=lerp(Hash(st),Hash(st+float2(1,0)),f.x);
                float b=lerp(Hash(st+float2(0,1)),Hash(st+1),f.x);
                return lerp(a,b,f.y)-.5;
            }
            half4 Pigment(Sample i) : SV_Target
            {
                float2 p=i.tile;
                float pool=Bloom(p*.094);
                float fibre=Bloom(float2(p.x*.132,p.y*.81-.16*p.x)+pool);
                float wet=Bloom(p*.043+.16*fibre);
                float3 ink=i.c.rgb*(1.+pool*.18+fibre*.15+wet*.19);
                if (i.c.a < .25)
                {
                    ink*=1.+.072*sin(.10*p.x+.06*p.y+_Hour*1.25);
                }
                else if (i.c.a < .5)
                {
                    float fire=sin(_Hour*3.5+p.x*.06)+.48*sin(_Hour*6.4+p.y*.17);
                    float flame=smoothstep(.37,.81,ink.r);
                    ink+=flame*(.78+.21*fire)*float3(.32,.14,.026);
                    ink*=1.+.099*fire;
                }
                else if (i.c.a < .7)
                {
                    clip(fibre*.45+wet*.43+.13);
                    ink*=float3(1.07,1.09,1.07);
                }
                else if (i.c.a < .9)
                {
                    float chosen=1.-step(36.,abs(p.x-248.-100.*_House));
                    ink*=1.+chosen*.62;
                    ink+=chosen*float3(.12,.055,.017);
                }
                return half4(ink,1);
            }
            ENDHLSL
        }
    }
}
