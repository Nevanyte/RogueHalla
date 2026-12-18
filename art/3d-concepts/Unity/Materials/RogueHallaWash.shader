Shader "RogueHalla/Landmark Wash"
{
    Properties
    {
        [NoScaleOffset] _Paper("Pigment grain (linear data)", 2D) = "gray" {}
        _Pigment("Wash strength", Range(0,1)) = 1
        _GrainScale("Strokes per tile", Float) = 1
        _Motion("Wind and glints", Range(0,1)) = 1
        [Toggle] _FlipTags("FBX or Blender UV convention", Float) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Name "LandmarkWash"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Off
            ZWrite On
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_Paper);
            SAMPLER(sampler_Paper);
            CBUFFER_START(UnityPerMaterial)
                float _Pigment;
                float _GrainScale;
                float _Motion;
                float _FlipTags;
            CBUFFER_END

            struct InVertex
            {
                float3 position : POSITION;
                half4 paint : COLOR;
                float2 pen : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Stroke
            {
                float4 position : SV_POSITION;
                half3 color : COLOR;
                float3 paper : TEXCOORD0;
                half tag : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Stroke Vert(InVertex v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Stroke o;
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float scale = max(.01, _GrainScale);
                float t = _Time.y;
                float3 p = TransformObjectToWorld(v.position);
                // Keep the paint attached to the undisturbed surface during wind.
                // Positions are relative to the object pivot to avoid sliding during clips.
                o.paper = (p - TransformObjectToWorld(float3(0,0,0))) * scale;
                float tag = lerp(v.pen.y, 1 - v.pen.y, step(.5, _FlipTags));
                float weight = v.pen.x * _Motion / scale;
                if (tag > .05 && tag < .275)
                {
                    float wind = sin(t * 1.25 + dot(p.xz,float2(.50,.31))) + .41 * sin(p.y * 2.75 - t * 1.86);
                    p.x += .142 * weight * wind;
                    p.z += .092 * weight * cos(t * 1.69 + p.y * 2);
                    p.y += .045 * weight * sin(p.x * 1.273 + t * 1.75);
                }
                if (tag > .80 && tag < .904)
                {
                    p.x += weight * .08 * sin(t * 4.6 + p.z);
                    p.y += weight * .10 * cos(t * 3.11 + p.x * 1.81);
                }
                o.position = TransformWorldToHClip(p);
                o.color = v.paint.rgb;
                o.tag = tag;
                return o;
            }

            half4 Frag(Stroke i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 p = i.paper;
                float t = _Time.y * _Motion;
                float2 st = float2(p.x + .53*p.z + .18*p.y, .75*p.z - .84*p.y + .131*p.x);
                half4 a = SAMPLE_TEXTURE2D(_Paper, sampler_Paper, st * .065);
                half4 b = SAMPLE_TEXTURE2D(_Paper, sampler_Paper, float2(st.x - st.y*.26, st.y + st.x*.11)*.184 + a.xy*.04);
                half4 c = SAMPLE_TEXTURE2D(_Paper, sampler_Paper, st*.327 + float2(.1,.65));
                half stroke = (.41 * (a.r-.5) + .26 * (b.g-.5) + .15 * (dot(float2(b.b,c.a),float2(.59,.41))-.5));
                half dry = smoothstep(.626,.697,a.b*.46 + b.r*.3 + c.b*.24);
                // The FBX contains linear RGB. The color ramps were authored in display space.
                half3 v = pow(saturate(i.color), 1.0/2.2);
                half value = dot(v,half3(.245,.635,.12));
                half pale = smoothstep(.33,.97,value);
                half3 col = v + (1 - smoothstep(.11,.62,value)) * half3(.014,.033,.056);
                col += lerp(half3(.56,.73,.85), half3(.94,.74,.53), pale) * stroke * .66;
                col += half3(.94,.866,.68) * (.067*dry + .026*smoothstep(.54,.565,a.g));
                col = lerp(col,half3(.898,.944,.92),.032 + .079*smoothstep(.49,.83,a.r)*(1-pale));

                if (i.tag > .28 && i.tag < .5)
                {
                    float speed = i.tag < .38 ? .18 : 1.0;
                    float2 w = p.xz*.11;
                    half4 ripple = SAMPLE_TEXTURE2D(_Paper, sampler_Paper, w*float2(.44,.71) + a.xy*.031 + float2(t*.014*speed,0));
                    half shine = smoothstep(.566,.643,ripple.b*.54 + a.g*.36 + b.a*.1);
                    half band = smoothstep(.66,.97,sin(31*w.y + 7*ripple.r + t*.75*speed));
                    col += half3(.13,.165,.14)*(shine + .36*band)*(.46 + .66*ripple.g);
                    col = lerp(col,half3(.18,.543,.581),.103*(1-band)*speed);
                }
                else if (i.tag > .904)
                {
                    half4 lava = SAMPLE_TEXTURE2D(_Paper, sampler_Paper, float2(p.x*.131, p.z*.043 - t*.026) + float2(a.g*.028,b.b*.014));
                    col = half3(1,.309,.098)*.22 + v*.78;
                    col += half3(.08,.22,.164)*smoothstep(.28,.73,lava.g) + half3(.07,.06,.02)*sin(p.z*2 + a.r*5 - t*1.61);
                    col += half3(.05,.19,.22)*smoothstep(.63,.72,lava.b);
                }
                else if (i.tag > .77)
                {
                    col += .076 * half3(.93,.81,.54) * (.76 + .23*sin(t*1.94 + p.y*1.6));
                }
                col = saturate(lerp(v,col,_Pigment));
                #if !defined(UNITY_COLORSPACE_GAMMA)
                    col = pow(col,2.2);
                #endif
                return half4(col,1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}

