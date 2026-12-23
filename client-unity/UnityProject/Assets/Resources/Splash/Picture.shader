// One drawn picture on the canvas (the wash, the ink painting, the live champion), brushed on along a direction and wiped off.
// Its colours are already multiplied by their cover.
Shader "RogueHalla/Splash/Picture"
{
    Properties
    {
        [PerRendererData] _MainTex ("Picture", 2D) = "black" {}
        _Show ("Brushed on, 0 to 1", Float) = 1
        _Way ("Direction of the brush", Vector) = (1,0,0,0)
        _Wipe ("Wiped away", Float) = 0
        _Soak ("Still wet and black, 1 to 0", Float) = 0
        _Wet ("Wet colour", Color) = (0,0,0,1)
        _Paper ("Bare paper round the figure", Color) = (1,1,1,0)
        _Bleed ("Cycles of colour creeping outward; negative for none", Float) = -1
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
            float4 _MainTex_TexelSize, _Way, _Wet, _Paper;
            float _Show, _Wipe, _Soak, _Reach, _Bleed;
            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float alpha : TEXCOORD2; float2 uv : TEXCOORD0; float4 screen : TEXCOORD1; };
            v2f vert(appdata v)
            {
                v2f o; o.pos=UnityObjectToClipPos(v.vertex); o.screen=ComputeScreenPos(o.pos); o.uv=v.uv; o.alpha=v.color.a; return o;
            }
            float4 frag(v2f i) : SV_Target
            {
                float4 c;
                if (_Bleed>=0.)
                {
                    // Two copies grow in turn, each strongest half way, so the paint creeps outward without an end.
                    float2 one=frac(float2(_Bleed,_Bleed+.5)), full=1.-abs(2.*one-1.);
                    float2 bend=.05*(float2(Cloud(i.uv*4.+_Bleed*1.7),Cloud(i.uv*4.+20.-_Bleed*1.3))-.5);
                    c=tex2D(_MainTex,.5+(i.uv-.5)/(.88+.24*one.x)+bend)*full.x+tex2D(_MainTex,.5+(i.uv-.5)*float2(-1,1)/(.88+.24*one.y)+bend)*full.y;
                }
                else c=tex2D(_MainTex,i.uv);
                float2 p=i.uv*float2(_MainTex_TexelSize.z*_MainTex_TexelSize.y,1.);
                if (_Soak>0.)
                {
                    float wet=smoothstep(_Soak*1.3-.3,_Soak*1.3,.75*Cloud(p*9.)+.25*Hairs(p,float2(.2,.98),60.));
                    c.rgb=lerp(_Wet.rgb*c.a,c.rgb,wet);
                }
                if (_Reach>0. && c.a<.995)
                {
                    // The painter leaves a little paper bare between the figure and what is behind it.
                    float2 r=_Reach*float2(_MainTex_TexelSize.x*_MainTex_TexelSize.w,1.)*(.35+1.1*Hairs(p,float2(.5,.866),46.));
                    float near=0.;
                    for (int k=0;k<12;k++)
                    {
                        float s,q; sincos(k*.5236,s,q);
                        near=max(near,tex2D(_MainTex,i.uv+r*float2(q,s)*((k&1)==0 ? 1. : .6)).a);
                    }
                    float bare=near*_Paper.a*(1.-c.a)*smoothstep(.30,.42,Hairs(p,float2(.5,.866),21.));
                    c+=float4(_Paper.rgb*bare,bare);
                }
                float along=dot(i.uv-.5,_Way.xy)+.5;
                float shown=_Show>=1. ? 1. : smoothstep(0.,.05,_Show*1.6-along-.5*Hairs(p,_Way.xy,60.));
                return c*(shown*i.alpha*Wiped(i.screen.xy/i.screen.w,_Wipe));
            }
            ENDCG
        }
    }
}
