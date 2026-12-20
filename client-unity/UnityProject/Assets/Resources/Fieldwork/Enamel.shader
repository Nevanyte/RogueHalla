Shader "RogueHalla/Fieldwork/Enamel"
{
    Properties
    {
        _Paint("Glaze, emission, coverage and shadow", Vector) = (1,0,1,0)
        _Placement("Ground, layer, tint and fracture", Vector) = (0,0,0,0)
        _Hatch("Open shell, sine and cosine", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" "DisableBatching"="True" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Off ZWrite On ZTest LEqual Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Draw
            #pragma fragment Paint
            #pragma target 3.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Paint;
                float4 _Placement;
                float4 _Hatch;
            CBUFFER_END
            struct Paper
            {
                float3 vertex:POSITION;
                float2 wing:TEXCOORD0;
                float3 normal:NORMAL;
                float4 tint:COLOR;
            };
            struct Glaze
            {
                float4 pos:SV_POSITION;
                float3 normal:TEXCOORD0;
                float4 tint:TEXCOORD1;
                float3 p:TEXCOORD2;
            };
            Glaze Draw(Paper p)
            {
                Glaze g;
                float3 local=p.vertex;
                if (_Hatch.x>0. && dot(p.wing,p.wing)>.5)
                {
                    // Hinge each fractured face and its ink contour as one solid plate.
                    float radial=dot(local.xz,p.wing)-.160;
                    float lift=local.y-.312;
                    float nr=dot(p.normal.xz,p.wing);
                    float sn=_Hatch.x;
                    float dc=_Hatch.y-1.;
                    local.xz+=p.wing*(dc*radial+sn*lift);
                    local.y+=dc*lift-sn*radial;
                    p.normal.xz+=p.wing*(dc*nr+sn*p.normal.y);
                    p.normal.y+=dc*p.normal.y-sn*nr;
                }
                float3 w=TransformObjectToWorld(local);
                float layer=_Placement.y;
                float anchor=clamp((_Placement.x-GetCameraPositionWS().y)*.80228,-10.,10.);
                // Reserve the actor plane for physical forms. Ink shadows sit on
                // the ground, missiles in front of bodies, under the fog layer.
                w.z+=layer>2.5?34.5+.24*anchor:layer>1.5?29.5+.44*anchor:layer>.5?3.1:18.+anchor;
                g.pos=TransformWorldToHClip(w);
                g.normal=TransformObjectToWorldNormal(p.normal);
                if(p.tint.a>.97)
                {
                    float2 n=g.normal.xy;
                    float width=clamp(.017*GetScaledScreenParams().y/unity_OrthoParams.y,.91,2.6);
                    float brush=.95+.14*sin(37.*p.vertex.x+21.*p.vertex.y+19.*p.vertex.z);
                    g.pos.xy+=2.*g.pos.w*width*brush*n*rsqrt(dot(n,n)+.026)/GetScaledScreenParams().xy;
                    g.pos.z=TransformWorldToHClip(w+float3(0,0,.075)).z;
                }
                g.tint=p.tint;
                // Spanning strokes visually join ice ridges across adjoining cells.
                g.p=layer<-.5?float3(w.x*.48,p.vertex.y*.65,w.y*.21):p.vertex;
                return g;
            }
            float4 Paint(Glaze i, FRONT_FACE_TYPE front:FRONT_FACE_SEMANTIC):SV_Target
            {
                if (_Paint.w>.5)
                {
                    float r=length(i.p.xz*float2(1.7,2.65));
                    return float4(.012,.011,.04,_Paint.z*(.47-.36*smoothstep(.44,1.09,r)));
                }
                if(_Paint.z<.9999)
                {
                    float fleck=frac(52.982*frac(dot(floor(i.pos.xy),float2(.06711056,.00583715))));
                    clip(_Paint.z-fleck-.0001);
                }
                if(i.tint.a>.97)return float4(.019,.014,.044,.98);
                float3 n=normalize(i.normal)*IS_FRONT_VFACE(front,1.,-1.);
                float3 p=i.p*float3(31.,39.,29.);
                float bloom=sin(p.z+.52*p.x-.7*p.y+.33*cos(1.7*p.y));
                float split=sin(1.73*p.x+.75*p.y+1.33*p.z+.65*bloom);
                float paper=sin(.48*p.x-.89*p.z+1.35*sin(.29*p.x));
                float ink=(.066*bloom+.054*split+.05*paper)*(_Placement.y<-.5?.64:1.);
                float d=dot(n,normalize(float3(-.54,.68,-.58)));
                float lit=smoothstep(.16,.31,d+ink);
                float3 wash=lerp(float3(.42,.41,.6),float3(1.21,1.12,.97),lit);
                float side=smoothstep(.75,.965,1.-abs(n.z)-ink*.23);
                float3 c=i.tint.rgb*(wash+ink)+float3(.012,.014,.027);
                c+=smoothstep(.86,.93,d+ink)*float3(.077,.063,.045);
                c=lerp(c,float3(.018,.011,.043),side*.42);
                float intensity=_Paint.y+i.tint.a*.23;
                float3 highlight=lerp(i.tint.rgb,float3(1.,.84,.57),.23);
                c+=highlight*intensity*(.96+.12*bloom)+float3(.08,.054,.035)*intensity;
                c=c/(1.+.24*max(0.,c-.5));
                if(_Placement.y<-.5)
                {
                    float vein=smoothstep(.93,1.,cos(.51*p.x-.84*p.y+.72*p.z+.5*paper));
                    c+=vein*float3(.064,.132,.17);
                    c=lerp(c*float3(.48,.51,.67),c,smoothstep(.04,.38,i.p.y+.039*paper));
                }
                float3 grey=dot(c,float3(.22,.67,.11))*float3(.7,.75,.88);
                c=lerp(c,grey,_Placement.z);
                float fault=smoothstep(.85,.98,split+.24*paper);
                c+=_Placement.w*fault*float3(.39,.86,1.);
                return float4(max(.001,c*_Paint.x),1.);
            }
            ENDHLSL
        }
    }
}
