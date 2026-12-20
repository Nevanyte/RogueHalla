// Raised, tapered pigment strokes for existing SurfaceFx events.
// Damped pressure and gravity use elapsed time from each original contact.
Shader "Roguehalla/SurfaceStroke"
{
    Properties { [HideInInspector] _RhGroundMotion ("Surface response", Range(0,1)) = 1 }
    SubShader
    {
        Tags {"Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline"}
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite Off
        Pass
        {
            Tags { "LightMode"="Universal2D" }
            HLSLPROGRAM
            #pragma target 3.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
            #pragma vertex Vert
            #pragma fragment Frag
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/ShapeLightShared.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/LightingUtility.hlsl"
            #if USE_SHAPE_LIGHT_TYPE_0
            SHAPE_LIGHT(0)
            #endif
            #if USE_SHAPE_LIGHT_TYPE_1
            SHAPE_LIGHT(1)
            #endif
            #if USE_SHAPE_LIGHT_TYPE_2
            SHAPE_LIGHT(2)
            #endif
            #if USE_SHAPE_LIGHT_TYPE_3
            SHAPE_LIGHT(3)
            #endif
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/CombinedShapeLightShared.hlsl"
            #include "Assets/Resources/Regions/RhSun.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _RhGroundMotion;
            CBUFFER_END
            struct Attributes
            {
                float3 positionOS : POSITION;
                float4 color : COLOR;
                float3 shape : TEXCOORD0;
                float4 life : TEXCOORD1;
                float endScale : TEXCOORD2;
                float4 motion : TEXCOORD3;
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                half2 lightingUV : TEXCOORD0;
                float2 world : TEXCOORD1;
                float4 info : TEXCOORD2;
            };
            // The seed is stationary. A positive lifetime carries a ballistic fragment,
            // a negative lifetime lets a flattened blade or bank settle under damping.
            // The plate under the heel has no displacement channel.
            float4 Transfer(float4 motion, float age, out float coat)
            {
                // Dry grains lose most of their energy on the first landing.
                // A single small rebound gives way to friction on the surface.
                if (motion.w > 2.)
                {
                    float flight = max(.001, motion.w - 2.);
                    float t = saturate(age / flight);
                    float land = max(0., age - flight);
                    float hop = saturate(land / (.38 * flight));
                    float roll = saturate(land / (.72 * flight));
                    float lift = 4.*t*(1.-t) + .1444*4.*hop*(1.-hop);
                    float reach = .79*t + .21*roll*(2.-roll);
                    coat = (1.-smoothstep(.012,.19,land))*_RhGroundMotion;
                    return float4(motion.xy*reach, motion.z*lift, 0.);
                }
                // Clay sticks to the lifting sole, then slumps where it lands.
                if (motion.w > 1.)
                {
                    float t = saturate(max(0., age - .055) / max(.001, motion.w - 1.));
                    float tack = smoothstep(0., .055, max(0., age));
                    float lift = 4.*t*(1.-t) + .17*tack*(1.-t);
                    float settle = max(0., age - .055 - (motion.w - 1.));
                    coat = (1.-smoothstep(0.,.17,settle))*_RhGroundMotion;
                    return float4(motion.xy*t, motion.z*lift, 0.);
                }
                // A wet crest spreads fastest on release. Its cross section
                // lifts once and falls back into the pigment behind the foot.
                if (motion.w < -5.)
                {
                    float flow = saturate(max(0., age) / max(.001, -motion.w - 5.));
                    float front = flow * (2. - flow);
                    float swell = 4. * front * (1. - front);
                    coat = (1. - smoothstep(.33, 1., flow)) * _RhGroundMotion;
                    return float4(motion.xy * front, motion.z * swell, 0.);
                }
                // Grass uses a shorter, visibly oscillating angular recovery.
                // The root remains fixed. Other negative durations retain the
                // original mud slump and positive durations retain ballistic flight.
                if (motion.w < -3.)
                {
                    float grassS = saturate(max(0., age) / max(.001, -motion.w - 3.));
                    float grassSpring = 1. - exp2(-3.8 * grassS) * cos(10.5 * grassS);
                    coat = (1. - smoothstep(.68, 1., grassS)) * _RhGroundMotion;
                    return float4(motion.xy * grassSpring, motion.z * grassSpring, 0.);
                }
                float duration = abs(motion.w);
                float s = saturate(max(0.,age) / max(.001, duration));
                float spring = 1. - exp2(-7.*s)*cos(6.2831853*s);
                float free = step(0., motion.w);
                float phase = lerp(spring, s, free);
                float lift = lerp(spring, 4.*s*(1.-s), free);
                coat = (1.-smoothstep(lerp(.35,.68,free),1.,s))*_RhGroundMotion;
                return float4(motion.xy*phase, motion.z*lift, 0);
            }
            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                float age = _RhFxNow - v.life.x;
                float t = saturate(age / max(v.life.y, .001));
                float e = 1 - (1-t)*(1-t);
                float scale = lerp(v.life.w, v.endScale, e);
                // Rotate tile-space east/south/height into the client's projected world.
                const float run = .78, rise = .6257795;
                float3 q = v.shape;
                float coat = 1.;
                if (v.motion.w != 0.) q += Transfer(v.motion, age, coat).xyz;
                float3 p = v.positionOS + scale * float3(q.x, -run*q.y + rise*q.z, -rise*q.y - run*q.z);
                o.positionCS = TransformObjectToHClip(p);
                o.world = TransformObjectToWorld(p).xy;
                o.lightingUV = half2(ComputeScreenPos(o.positionCS / o.positionCS.w).xy);
                o.color = v.color; o.color.a *= coat;
                o.info = float4(age, v.life.y, v.life.z, v.motion.w);
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float age=i.info.x, life=i.info.y, fadeS=max(i.info.z,.001);
                clip(age); clip(life-age);
                float ramp = i.info.w > 0. ? .025 : .085;
                float fade=saturate(age/ramp)*(1-smoothstep(0,1,saturate((age-(life-fadeS))/fadeS)));
                // Stationary grain keeps an ink wash attached to the floor through camera motion.
                float2 cell = floor(i.world * float2(37, 51));
                float3 seed = frac(float3(cell.x, cell.y, cell.x) * float3(.1031,.103,.0973));
                seed += dot(seed, seed.yzx + 19.19);
                float pigment = frac((seed.x + seed.y) * seed.z);
                float alpha=i.color.a*fade*(.77+.27*pigment); clip(alpha-.004);
                float sunStr; float3 shMul;
                float3 col=i.color.rgb*RhSunMul(i.world,.55,sunStr,shMul);
                SurfaceData2D surfaceData; InputData2D inputData;
                InitializeSurfaceData(col,alpha,half4(1,1,1,1),half3(0,0,1),surfaceData);
                InitializeInputData(float2(0,0),i.lightingUV,inputData);
                return CombinedShapeLightShared(surfaceData,inputData);
            }
            ENDHLSL
        }
    }
}
