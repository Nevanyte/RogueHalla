Shader "RogueHalla/SpellArt/Glaze"
{
    Properties
    {
        _Poses("Joint palette", 2D) = "black" {}
        _SpellPose("Pose, ribbon and highlight", Vector) = (0,0,0,0)
        _Paint("Light, emission and coverage", Vector) = (1,0,1,0)
        _Placement("Ground and layer", Vector) = (0,0,0,0)
        _Hatch("Shell hinge", Vector) = (0,0,0,0)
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
            #include "../Regions/RhSun.hlsl"
            #include "../Regions/RhLocalLights.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _SpellPose, _Paint, _Placement, _Hatch;
            CBUFFER_END
            TEXTURE2D(_Poses);
            SAMPLER(sampler_Poses);

            struct Part
            {
                float3 p:POSITION;
                float3 n:NORMAL;
                float4 colour:COLOR;
                float2 hinge:TEXCOORD0;
                float2 track:TEXCOORD1;
            };
            struct Mark
            {
                float4 pos:SV_POSITION;
                float3 normal:TEXCOORD0;
                float4 pigment:TEXCOORD1;
                float3 paper:TEXCOORD2;
                float2 world:TEXCOORD3;
            };
            Mark Draw(Part v)
            {
                // Vertical interpolation advances an authored joint in place. Horizontal centres never blend joints.
                float2 t = float2(v.track.x, _SpellPose.x);
                float2 width = float2(v.track.y, 0);
                float4 x = SAMPLE_TEXTURE2D_LOD(_Poses, sampler_Poses, t, 0);
                float4 y = SAMPLE_TEXTURE2D_LOD(_Poses, sampler_Poses, t + width, 0);
                float4 z = SAMPLE_TEXTURE2D_LOD(_Poses, sampler_Poses, t + width * 2, 0);
                float4 rest = float4(v.p,1);
                float3 p = float3(dot(x, rest), dot(y, rest), dot(z, rest));
                float3 n = float3(dot(x.xyz, v.n), dot(y.xyz, v.n), dot(z.xyz, v.n));
                if (_Hatch.x > 0 && dot(v.hinge,v.hinge)>.5)
                {
                    float r = dot(p.xz,v.hinge) - .155;
                    float l = p.y - .257;
                    float nr = dot(n.xz,v.hinge);
                    float s = _Hatch.x, dc = _Hatch.y - 1;
                    p.xz += v.hinge * (dc*r+s*l);
                    p.y += dc*l-s*r;
                    n.xz += v.hinge * (dc*nr+s*n.y);
                    n.y += dc*n.y-s*nr;
                }
                float3 w = TransformObjectToWorld(p);
                float baseZ = clamp((_Placement.x-GetCameraPositionWS().y)*.80228,-10.,10.);
                w.z += _Placement.y>1.5 ? 29.5+.44*baseZ : _Placement.y>.5 ? 3.1 : 18.+baseZ;
                Mark g;
                g.pos=TransformWorldToHClip(w);
                g.normal=TransformObjectToWorldNormal(n);
                g.pigment=v.colour;
                g.paper=v.p*float3(27.,31.,22.);
                g.world=w.xy;
                return g;
            }
            float4 Paint(Mark g, FRONT_FACE_TYPE front:FRONT_FACE_SEMANTIC):SV_Target
            {
                float3 n=normalize(g.normal)*IS_FRONT_VFACE(front,1.,-1.);
                float3 paper=g.paper;
                float grain=sin(paper.x+.32*paper.y+sin(paper.z))*.067+sin(2.4*paper.y-.71*paper.z)*.034;
                float dotLight=dot(n,normalize(float3(-.53,.59,-.63)))+grain;
                float side=smoothstep(.39,.85,1.-abs(n.z)+grain);
                float3 c=g.pigment.rgb*(lerp(float3(.21,.22,.37),float3(1.04,.98,.94),smoothstep(.21,.39,dotLight))+grain);
                float warm=smoothstep(.83,.94,dotLight);
                c+=float3(.002,.004,.012)+float3(.085,.063,.031)*warm;
                float radiance=_Paint.y*.47+g.pigment.a*.68+_SpellPose.z;
                c+=lerp(g.pigment.rgb,float3(1.,.86,.54),.035)*radiance*(.96+grain);
                [branch] if (_RhLI.x>.5 && _RhMapInfo.z>.01)
                {
                    float2 tile=float2(g.world.x,-g.world.y/_RhMapInfo.z);
                    float3 local,gleam;
                    RhLocalLights(tile,normalize(float3(n.x,-n.y,-n.z)),.18,14.,.78,0.,0.,local,gleam);
                    c+=RhHeadroom(c)*(.48*g.pigment.rgb*local+.46*gleam);
                }
                // Allow the gilt pin lights, keep the ink contour unbleached on pale ground.
                c=c/(1.+.94*max(0.,c-.55));
                c=lerp(c,float3(.004,.005,.019),side*.86);
                float alpha=lerp(1.,.87+grain,_SpellPose.y)*_Paint.z;
                return float4(max(.001,c*_Paint.x),alpha);
            }
            ENDHLSL
        }
    }
}
