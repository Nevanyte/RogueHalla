// Ink marks on the canvas: ribbons and splashes cut from one sheet (tools/art/splash/paint.py).
// Red of the sheet is the ink, green its thickness, blue the order in which a name is written.
// texcoord0: sheet position, moment the mark arrives here, 1 for a name. texcoord1: thin colour, thick colour, hardness, drift.
Shader "RogueHalla/Splash/Brush"
{
    Properties
    {
        [PerRendererData] _MainTex ("Ink", 2D) = "black" {}
        _Clock ("Seconds since the pick", Float) = 99
        _Wipe ("Wiped away", Float) = 0
        _Drift ("How far loose flecks move", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "CanUseSpriteAtlas"="False" }
        Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "Bristle.cginc"
            sampler2D _MainTex;
            float4 _Pal[6];
            float _Clock, _Wipe, _Drift;
            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float4 uv : TEXCOORD0; float4 ink : TEXCOORD1; };
            struct v2f { float4 pos : SV_POSITION; float alpha : TEXCOORD3; float4 uv : TEXCOORD0; nointerpolation float4 ink : TEXCOORD1; float4 screen : TEXCOORD2; };
            v2f vert(appdata v)
            {
                v2f o;
                float t=_Clock*.21+v.ink.w*17.;
                v.vertex.xy+=_Drift*(v.ink.w>0. ? 1. : 0.)*float2(sin(t),cos(t*.83)+.4*sin(t*2.1));
                o.pos=UnityObjectToClipPos(v.vertex); o.screen=ComputeScreenPos(o.pos);
                o.uv=v.uv; o.ink=v.ink; o.alpha=v.color.a;
                return o;
            }
            float4 frag(v2f i) : SV_Target
            {
                float4 t=tex2D(_MainTex,i.uv.xy);
                float order=i.uv.z+i.uv.w*t.b*.45;
                // Loaded hairs run ahead of dry ones, so the front of a growing stroke is ragged.
                float shown=smoothstep(0.,.03,_Clock-order-.05*(1.-t.g));
                float thick=smoothstep(.5-i.ink.z,.5+i.ink.z,t.g);
                float3 colour=lerp(_Pal[(int)(i.ink.x+.5)].rgb,_Pal[(int)(i.ink.y+.5)].rgb,thick);
                float a=t.r*shown*i.alpha*Wiped(i.screen.xy/i.screen.w,_Wipe);
                return float4(colour*a,a);
            }
            ENDCG
        }
    }
}
