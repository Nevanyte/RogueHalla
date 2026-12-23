// Ink marks on the canvas: ribbons and splashes cut from one sheet (tools/art/splash/paint.py).
// Red of the sheet is the ink, green its thickness.
// Everything moves with _Loop, the share of one slow loop that has passed, and with nothing else: each motion goes round a whole number of
// times, so the end joins the beginning and any moment can be drawn at any time.
// texcoord0: sheet position, 1 for a mark that moves. texcoord1: thin colour, thick colour, hardness, drift.
// texcoord2: arm from the point it turns about, degrees it is turned, degrees it sways. texcoord3: squash of its circle, half to keep, and
// how far this corner folds in at a beat of the wings.
Shader "RogueHalla/Splash/Brush"
{
    Properties
    {
        [PerRendererData] _MainTex ("Ink", 2D) = "black" {}
        _Unit ("Canvas units in one unit of the mark", Float) = 1
        _Size ("Height of the picture in canvas units", Float) = 1000
        _Loop ("Share of the loop, 0 to 1", Float) = 0
        _Drift ("How far loose flecks move, in shares of the picture", Float) = 0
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
            float _Loop, _Drift, _Unit, _Size;
            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float4 uv : TEXCOORD0; float4 ink : TEXCOORD1; float4 arm : TEXCOORD2; float4 lay : TEXCOORD3; };
            struct v2f { float4 pos : SV_POSITION; float2 alpha : TEXCOORD2; float3 uv : TEXCOORD0; nointerpolation float3 ink : TEXCOORD1; };
            v2f vert(appdata v)
            {
                v2f o; float turn=6.2831853*_Loop;
                float2 lie=float2(v.arm.x,v.arm.y*v.lay.x);
                float beats=2.+floor(3.*frac(v.ink.w*7.));
                v.arm.xy-=v.lay.zw*(.27-.27*cos(turn*beats+v.ink.w*40.));
                float s,q; sincos(radians(v.arm.z+v.arm.w*sin(turn+v.arm.w)),s,q);
                float2 now=float2(q*v.arm.x-s*v.arm.y,(s*v.arm.x+q*v.arm.y)*v.lay.x);
                v.vertex.xy+=_Unit*(now-lie);
                // One slow swell passes through all the paint, so strokes that lie on each other move together.
                float2 p=v.vertex.xy/_Size;
                float2 swell=.0060*float2(sin(6.1*p.y+turn)+.6*sin(4.3*p.x-turn+1.),sin(5.3*p.x+turn+2.)+.6*sin(7.7*p.y-turn));
                float t=v.ink.w*17.;
                swell+=_Drift*(v.ink.w>0. ? 1. : 0.)*float2(sin(turn+t),.7*cos(turn+t*.83)+.3*sin(2.*turn+t*2.1));
                v.vertex.xy+=_Size*v.uv.z*swell;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.uv=v.uv.xyz; o.ink=v.ink.xyz; o.alpha=float2(v.color.a,v.lay.y==0. ? 1. : v.lay.y*now.y);
                return o;
            }
            // Bright and dark hairs along a stroke, moved on by a share of the loop.
            float Run(float2 uv, float on) { return Cloud(float2(uv.x*9.-on*2.6,uv.y*150.))*.6+Cloud(float2(uv.x*4.-on*1.6,uv.y*34.))*.4-.5; }
            float4 frag(v2f i) : SV_Target
            {
                float4 t=tex2D(_MainTex,i.uv.xy);
                // The colour runs slowly down the stroke, hair by hair. Two runs take turns, each back at its start while it cannot be seen.
                float2 on=frac(_Loop+float2(0.,.5)), seen=sin(3.14159265*on);
                float run=i.uv.z*(Run(i.uv.xy,on.x)*seen.x+Run(i.uv.xy+float2(.37,.0),on.y)*seen.y);
                float thick=smoothstep(.5-i.ink.z,.5+i.ink.z,t.g+.55*run);
                float3 colour=lerp(_Pal[(int)(i.ink.x+.5)].rgb,_Pal[(int)(i.ink.y+.5)].rgb,thick);
                float a=t.r*i.alpha.x*saturate(i.alpha.y/max(1e-4,fwidth(i.alpha.y))+.5);
                return float4(colour*a,a);
            }
            ENDCG
        }
    }
}
