// The champion's own model, near and level. Two passes of the same geometry share the pose:
//  _Ink 0  the live portrait: the game's brush cloth, with a warm key light and an edge light in the region's colour;
//  _Ink 1  the values for the ink painting: r how much light, g the drawn line, b the local colour's own brightness.
Shader "RogueHalla/Splash/Portrait"
{
    Properties
    {
        _Ink ("Ink values", Float) = 0
        _Edge ("Edge light", Color) = (1,1,1,1)
        _Loose ("How freely each vertex hangs", 2D) = "black" {}
        _Body ("This is the body", Float) = 0
        _Wind ("Wind across the picture, time, strength", Vector) = (-1,0,0,0)
        _Glow ("Flames and eyes", Float) = 1
        _Key ("Direction of the key light", Vector) = (-.5,.7,-.5,0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Off ZWrite On ZTest LEqual
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vertex
            #pragma fragment Brush
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_Loose);
            CBUFFER_START(UnityPerMaterial)
                float4 _Edge, _Key, _Wind;
                float _Ink, _Body, _Glow;
            CBUFFER_END
            struct Input { float3 p : POSITION; float3 n : NORMAL; float4 paint : COLOR; float4 type : TEXCOORD0; uint id : SV_VertexID; };
            struct Screen
            {
                float4 clip : SV_POSITION;
                float3 normal : TEXCOORD0;
                float3 colour : TEXCOORD1;
                float4 type : TEXCOORD2;
                float3 ink : TEXCOORD3;
                float3 at : TEXCOORD4;
            };
            Screen Vertex(Input i)
            {
                Screen o;
                o.at=TransformObjectToWorld(i.p);
                o.normal=TransformObjectToWorldNormal(i.n);
                if (_Wind.w>0.)
                {
                    // Waves run down hair and cloth, away from where they are sewn on. A flame licks upward.
                    float loose=_Body>.5 ? _Wind.w*LOAD_TEXTURE2D_LOD(_Loose,uint2(i.id%256u,i.id/256u),0).r : 0.;
                    float2 wind=_Wind.xy; float t=_Wind.z, s=dot(o.at.xy,wind);
                    float a=s*7.5+o.at.y*2.-t*4.2, b=s*13.+o.at.z*5.-t*6.7;
                    float wave=.030*sin(a)+.013*sin(b), slope=.030*7.5*cos(a)+.013*13.*cos(b);
                    float3 across=float3(-wind.y,wind.x,.55);
                    o.at+=across*wave*loose;
                    o.normal=normalize(o.normal-float3(wind,0.)*dot(o.normal,across)*slope*loose*1.6);
                    float lick=i.type.w*saturate((i.p.y-1.17)*5.);
                    o.at+=lick*float3(.022*sin(t*7.+i.p.y*24.),.030*sin(t*9.1+i.p.x*30.),0.);
                }
                o.clip=TransformWorldToHClip(o.at);
                o.colour=i.paint.rgb; o.type=i.type;
                o.ink=i.p*float3(52.,35.,58.);
                return o;
            }
            float4 Brush(Screen i, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
            {
                float3 n=normalize(i.normal)*IS_FRONT_VFACE(face,1.,-1.);
                float3 view=normalize(GetCameraPositionWS()-i.at);
                float turn=saturate(dot(n,view));
                float3 p=i.ink;
                float wide=sin(.31*p.y+.34*p.x+sin(.21*p.z));
                float fleck=sin(p.x+.23*p.z+wide)*cos(.49*p.y-.19*p.x);
                float nib=sin(2.04*p.x+1.77*p.z+.85*wide);
                float wash=.05*wide+.04*fleck+.015*nib;
                float skin=i.type.x;
                float lum=dot(i.colour,float3(.2126,.7152,.0722));
                float3 key=normalize(_Key.xyz);
                float light=dot(n,key)+wash;
                float line_=1.-smoothstep(.16,.42,turn+.05*wide+.04*fleck);
                if (_Ink>.5)
                {
                    // For the painter: light, drawn line, local brightness. Faces, bone and white hair catch the light; above .95 it glows.
                    float lit=saturate(.5+.5*light), bright=sqrt(lum);
                    lit=lerp(lit,.70+.25*lit,max(.9*skin,.65*smoothstep(.62,.80,bright)));
                    return float4(lit,line_*(1.-.6*skin),max(min(bright*1.15,.92),smoothstep(.3,.7,i.type.z)),1.);
                }
                float strip=smoothstep(.10,.17,light);
                float3 shadow=lerp(float3(.36,.36,.60),float3(.80,.52,.48),skin);
                float3 tone=lerp(shadow,float3(1.16,1.09,1.0),.66*strip+.34*saturate(light+.2));
                tone+=float3(.20,.17,.11)*smoothstep(.74,.79,light);
                float3 colour=i.colour*tone*(1.+wash*(1.-.5*skin));
                float3 half_=normalize(key+view);
                colour+=float3(1.,.88,.65)*pow(saturate(dot(n,half_)),26.)*i.type.y*.8;
                float3 dry=lerp(float3(.014,.009,.025),float3(.126,.039,.062),skin);
                colour=lerp(colour,dry,line_*saturate(.42+.4*smoothstep(.12,.5,lum)));
                colour=lerp(colour,i.colour*1.15*_Glow,saturate(i.type.z));
                // The painting's own light falls on the edge that faces away from the key.
                float back=saturate(dot(n,normalize(float3(-key.x,.35,.25))));
                float rim=smoothstep(.58,.30,turn+.03*fleck)*smoothstep(.35,.62,back);
                colour+=_Edge.rgb*rim*_Edge.a;
                return float4(colour,1.);
            }
            ENDHLSL
        }
    }
}
