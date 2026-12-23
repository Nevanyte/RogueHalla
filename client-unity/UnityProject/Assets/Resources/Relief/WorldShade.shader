// The sun shadow of the assembled scenery (P-WORLD-LIGHT-1). Drawn when the map is built or changes, and as the sun turns.
//   0  height of every piece, seen from straight above; the tallest wins
//   1  the first step along the sun ray
//   2  doubles the distance looked along the ray
//   3  packs ground shadow, shadow height, blocked sky and scenery height into one picture
Shader "RogueHalla/Relief/WorldShade"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off ZTest Always
        HLSLINCLUDE
        #pragma target 3.5
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        TEXTURE2D(_RhShadeFrom); SAMPLER(sampler_RhShadeFrom); float4 _RhShadeTexel;
        TEXTURE2D(_RhShadeHeights); SAMPLER(sampler_RhShadeHeights);
        TEXTURE2D(_RhShadeOpenings); SAMPLER(sampler_RhShadeOpenings);
        float4x4 _RhShadeModel, _RhShadeView;
        float4 _RhShadeMap;   // 1/width, 1/height in tiles, 1/greatest height, 1 for the temple base
        float4 _RhShadeRect;  // the part of the map being drawn, in picture space
        float4 _RhShadeStep;  // ray offset in picture space, height lost over it (0..1), unused
        struct Page { float3 pos : POSITION; };
        struct Sheet { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
        Sheet Lay(Page v)
        {
            Sheet o; o.uv=_RhShadeRect.xy+v.pos.xy*_RhShadeRect.zw;
            o.pos=mul(_RhShadeView,float4(o.uv,0.,1.)); return o;
        }
        float Tall(float2 at) { return SAMPLE_TEXTURE2D_LOD(_RhShadeFrom,sampler_RhShadeFrom,at,0.).r; }
        ENDHLSL
        Pass
        {
            Name "Heights"
            BlendOp Max Blend One One
            HLSLPROGRAM
            #pragma vertex Raise
            #pragma fragment Mark
            #include "StoneShape.hlsl"
            struct Piece { float3 pos : POSITION; float4 color : COLOR; float2 tags : TEXCOORD0; };
            struct Peak { float4 pos : SV_POSITION; float h : TEXCOORD0; float2 owner : TEXCOORD1; };
            Peak Raise(Piece v)
            {
                Peak o;
                float3 w=mul(_RhShadeModel,float4(v.pos,1.)).xyz;
                float h=v.pos.y*length(_RhShadeModel._m01_m11_m21);
                float2 tile=float2(w.x,(.6257795*h-w.y)/.78), shift=0.;
                StoneShape(round(v.color.a*255.),tile,h,shift);
                // Very tall landmarks keep a long shadow without covering a whole fight.
                float reach=h<3. ? h : 3.+(h-3.)*.24;
                o.h=saturate(max(0.,reach)*_RhShadeMap.z);
                o.owner=v.tags.x<0. && _RhShadeMap.w<.5 ? -v.tags : float2(-1.,-1.);
                float2 at=(tile+shift)*_RhShadeMap.xy;
                o.pos=mul(_RhShadeView,float4(at,0.,1.));
                return o;
            }
            float4 Mark(Peak i) : SV_Target
            {
                [branch] if(i.owner.y>.25)
                    clip(.5-SAMPLE_TEXTURE2D_LOD(_RhShadeOpenings,sampler_RhShadeOpenings,i.owner*_RhShadeMap.xy,0.).r);
                return float4(i.h,0.,0.,1.);
            }
            ENDHLSL
        }
        Pass
        {
            Name "First"
            HLSLPROGRAM
            #pragma vertex Lay
            #pragma fragment Start
            float4 Start(Sheet i) : SV_Target
            {
                return max(0.,Tall(i.uv-_RhShadeStep.xy)-_RhShadeStep.z);
            }
            ENDHLSL
        }
        Pass
        {
            Name "Further"
            HLSLPROGRAM
            #pragma vertex Lay
            #pragma fragment Double
            float4 Double(Sheet i) : SV_Target
            {
                return max(Tall(i.uv),Tall(i.uv-_RhShadeStep.xy)-_RhShadeStep.z);
            }
            ENDHLSL
        }
        Pass
        {
            Name "Pack"
            HLSLPROGRAM
            #pragma vertex Lay
            #pragma fragment Pack
            float Stand(float2 at) { return SAMPLE_TEXTURE2D_LOD(_RhShadeHeights,sampler_RhShadeHeights,at,0.).r; }
            float4 Pack(Sheet i) : SV_Target
            {
                float reach=Tall(i.uv), own=Stand(i.uv);
                // The far end of a shadow is softer than its root.
                // A small tent over the threshold hides the steps of the height picture.
                float ground=0., weight=0.;
                [unroll] for(int y=-1;y<=1;y++)
                [unroll] for(int x=-1;x<=1;x++)
                {
                    float w=(2.-abs(x))*(2.-abs(y));
                    ground+=w*smoothstep(.02,.30,Tall(i.uv+1.15*float2(x,y)*_RhShadeTexel.xy)/_RhShadeMap.z);
                    weight+=w;
                }
                ground/=weight;
                // Sky hidden by what stands close by: eight bearings, near and further out.
                float shut=0.;
                [unroll] for(int k=0;k<8;k++)
                {
                    float2 way; sincos(.3927+.7854*k,way.y,way.x);
                    float2 near=way*_RhShadeMap.xy;
                    shut+=.62*saturate(Stand(i.uv+.24*near)/_RhShadeMap.z*1.25)
                        +.38*saturate(Stand(i.uv+.66*near)/_RhShadeMap.z*.62);
                }
                return float4(ground,reach,saturate(shut*.125*1.7),own);
            }
            ENDHLSL
        }
    }
}
