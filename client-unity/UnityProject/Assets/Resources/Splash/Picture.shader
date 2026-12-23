// One drawn picture on the canvas: the wash, the ink echo or the champion. Its colours are already multiplied by their cover.
Shader "RogueHalla/Splash/Picture"
{
    Properties
    {
        [PerRendererData] _MainTex ("Picture", 2D) = "black" {}
        _Loop ("Share of the loop, 0 to 1", Float) = 0
        _Bleed ("1 for a wash whose colour creeps outward", Float) = 0
        _Stir ("How far the slow swell moves the paint", Float) = 0
        _Flame ("A flame that licks: its foot in the picture, its height, 0 for none", Vector) = (0,0,0,0)
        _Paper ("Bare paper round the figure", Color) = (1,1,1,0)
        _Reach ("Width of the bare paper", Float) = 0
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
            float4 _MainTex_TexelSize, _Paper, _Flame;
            float _Loop, _Reach, _Bleed, _Stir;
            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float alpha : TEXCOORD1; float2 uv : TEXCOORD0; };
            v2f vert(appdata v)
            {
                v2f o; o.pos=UnityObjectToClipPos(v.vertex); o.uv=v.uv; o.alpha=v.color.a; return o;
            }
            float4 frag(v2f i) : SV_Target
            {
                float2 at=i.uv, round_; float turn=6.2831853*_Loop; sincos(turn,round_.y,round_.x);
                if (_Stir>0.) at+=_Stir*(float2(Cloud(i.uv*4.+.7*round_),Cloud(i.uv*4.+20.-.7*round_.yx))-.5);
                if (_Flame.z>0.)
                {
                    float2 from=(i.uv-_Flame.xy)/float2(_Flame.z*_MainTex_TexelSize.x*_MainTex_TexelSize.w,_Flame.z);
                    float lick=smoothstep(.05,1.,from.y)*smoothstep(1.6,1.2,from.y)*smoothstep(.9,.5,abs(from.x));
                    at+=_Flame.z*lick*float2(.10*sin(2.*turn-from.y*4.)*_MainTex_TexelSize.x*_MainTex_TexelSize.w,.07*sin(3.*turn+from.x*2.));
                }
                float4 c;
                if (_Bleed>0.)
                {
                    // Two copies grow in turn, each strongest half way, so the paint creeps outward without an end.
                    float2 one=frac(float2(_Loop,_Loop+.5)), full=1.-abs(2.*one-1.);
                    at-=.5;
                    c=tex2D(_MainTex,.5+at/(.88+.24*one.x))*full.x+tex2D(_MainTex,.5+at*float2(-1,1)/(.88+.24*one.y))*full.y;
                }
                else c=tex2D(_MainTex,at);
                if (_Reach>0. && c.a<.995)
                {
                    // The painter leaves a little paper bare between the figure and what is behind it.
                    float2 p=i.uv*float2(_MainTex_TexelSize.z*_MainTex_TexelSize.y,1.);
                    float2 r=_Reach*float2(_MainTex_TexelSize.x*_MainTex_TexelSize.w,1.)*(.35+1.1*Hairs(p,float2(.5,.866),46.));
                    float near=0.;
                    for (int k=0;k<12;k++)
                    {
                        float s,q; sincos(k*.5236,s,q);
                        near=max(near,tex2D(_MainTex,at+r*float2(q,s)*((k&1)==0 ? 1. : .6)).a);
                    }
                    float bare=near*_Paper.a*(1.-c.a)*smoothstep(.30,.42,Hairs(p,float2(.5,.866),21.));
                    c+=float4(_Paper.rgb*bare,bare);
                }
                return c*i.alpha;
            }
            ENDCG
        }
    }
}
