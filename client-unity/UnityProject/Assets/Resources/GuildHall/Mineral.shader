Shader "RogueHalla/Guild Hall/Mineral"
{
    Properties { _Standing ("Foot position", Vector) = (0,0,0,0) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" "RenderType"="Opaque" }
        Pass
        {
            Name "Limestone"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Off ZWrite On ZTest LEqual
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vertex
            #pragma fragment Pigment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
               float4 _Standing;
            CBUFFER_END
            struct Stone { float3 p : POSITION; half4 c : COLOR; };
            struct Sample { float4 clip : SV_POSITION; half3 c : TEXCOORD0; float2 tile : TEXCOORD1; float elevation : TEXCOORD2; };
            Sample Vertex(Stone i)
            {
                Sample o;
                o.clip = TransformObjectToHClip(i.p);
                o.c = i.c.rgb;
                o.tile = i.p.xy;
                o.elevation=(17.+.80228*i.p.y-i.p.z)*22.969;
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
                float2 tile=i.tile;
                float wet=Bloom(tile*1.42);
                float streak=Bloom(float2(tile.x+.4*tile.y,tile.y-.29*tile.x)*float2(3.,29.)+wet);
                float edge=Bloom(tile*6.2-.4*streak);
                float2 side=abs(tile)/float2(13.9,8.8);
                float shade=saturate(dot(side,side)*.45+wet*.055);
                float3 base=i.c;
                float warmth=smoothstep(.015,.133,base.r-base.b);
                base*=lerp(float3(.64,.78,1.03),float3(1.04,.94,.78),warmth);
                base*=1.+.103*wet+.073*streak+.092*edge;
                base*=lerp(1.,float3(.46,.52,.66),shade);
                // Fractional-height layers keep the tiled limestone readable under the wash.
                // Keep the light under the visitor. Cool pools collect beside the walls.
                float2 paper=tile+.23*float2(edge,wet);
                float cloud=Bloom(paper*.49+float2(wet,edge)*.4);
                float plume=Bloom(float2(.42*paper.x+.26*paper.y,2.4*paper.y-.48*paper.x)+.48*wet);
                float d=length((paper+float2(-1.,.1))*float2(.074,.123));
                float trail=cloud*.155+plume*.098+streak*.044;
                float rim=smoothstep(.38,1.19,d+trail);
                float3 cool=float3(.088,.165,.21);
                float3 paperWhite=float3(.66,.54,.36);
                float3 wash=lerp(paperWhite,cool,rim);
                float limestone=smoothstep(.095,.28,max(i.c.r,i.c.b));
                float decoration=smoothstep(.38,.68,(i.c.r-i.c.b)/max(.04,i.c.r));
                float field=limestone*(1.-.84*decoration);
                float shadows=1.-smoothstep(.56,1.,max(side.x,side.y)+.15*cloud);
                float3 ground=lerp(base*float3(.92,1.04,1.21),wash,.54);
                ground*=1.+.11*cloud+.072*plume+.061*streak;
                ground*=lerp(float3(.5,.62,.76),1.,shadows);
                base=lerp(base,ground,field);
                float2 uv=float2(448,288)+tile*float2(32,-32);
                float floorMask=1.-smoothstep(.85,1.62,i.elevation);
                float tide=cloud*.31+plume*.12+edge*.08;
                float coast=length(paper*float2(.073,.125))+tide;
                float3 tea=lerp(float3(.65,.57,.44),float3(.091,.194,.246),smoothstep(.38,1.09,coast));
                float3 moss=lerp(float3(.044,.099,.156),float3(.086,.18,.158),.5+cloud);
                tea=lerp(tea,moss,smoothstep(.77,1.25,coast));
                // Pull the brush obliquely round the outer aisles. Pigment gathers at
                // an uneven tide line, with a quieter reserve in the centre.
                float2 trace=float2(paper.x*.41+.16*paper.y,paper.y-.31*paper.x);
                float stroke=Bloom(trace*float2(.61,6.2)+plume*.37);
                float flow=abs(coast-.80-.21*stroke);
                float tideMark=(1.-smoothstep(.009,.042,flow))*.11;
                float dry=saturate(.6*plume+.8*edge+2.2*streak);
                tea*=1.+.115*plume+.11*wet+.135*stroke+.054*(edge+streak);
                tea*=1.-tideMark*(.48+dry);
                tea+=float3(.027,.031,.035)*dry;
                base=lerp(base,tea,floorMask*.73);
                float plaque=step(49.,uv.x)*step(uv.x,98.)*step(63.,uv.y)*step(uv.y,422.);
                float badge=max(plaque,step(727.,uv.x)*step(uv.x,770.)*step(262.,uv.y)*step(uv.y,311.));
                float house=step(419.,uv.y)*step(uv.y,516.)*step(210.,uv.x)*step(uv.x,683.);
                float raised=smoothstep(5.7,9.,i.elevation);
                float3 fitting=base*float3(1.49,1.27,1.01)+float3(.041,.032,.012);
                fitting=lerp(fitting,i.c*2.24+.035,step(.105,i.c.b-i.c.r));
                base=lerp(base,fitting,raised*max(badge,house));
                float2 foot=tile-_Standing.xy;
                float s=length((foot+float2(.09,.045))*float2(1.17,2.52))+.06*edge+.095*streak;
                float contact=1.-smoothstep(.14,.95,s);
                float bleed=1.-smoothstep(.54,1.15,s);
                base*=lerp(1.,float3(.32,.28,.39),contact*.74+bleed*.26);
                return half4(base,1);
            }
            ENDHLSL
        }
    }
}
