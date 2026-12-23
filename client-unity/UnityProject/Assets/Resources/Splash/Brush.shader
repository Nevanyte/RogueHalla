// Ink marks on the canvas: ribbons and splashes cut from one sheet (tools/art/splash/paint.py).
// Red of the sheet is the ink, green its thickness.
// Everything moves with _Loop, the share of one slow loop that has passed, and with nothing else: each motion goes round a whole number of
// times, so the end joins the beginning and any moment can be drawn at any time.
// texcoord0: sheet position, how the mark moves (0 not at all, 1 it swells in place, 2 it travels and comes again, 3 paint runs along it,
// 4 a limb of an animal that runs across the picture, 5 a print that is left and dries, 6 a crack that light runs along, 7 the glow beside it,
// 8 a ring that widens), and how many times in a loop. texcoord1: thin colour, thick colour, hardness, drift or the share of a round it begins with.
// texcoord2: arm from the point it turns about, degrees it is turned, degrees it sways plus 1000 for each full turn in a loop.
// texcoord3: squash of its circle, half to keep, then by the kind of motion: how far this corner folds in at a beat of the wings; how far
// the mark travels; or how many brush loads lie on the stroke at once and how bare it runs between them (2 more for loose ribbons).
// For a crack and its glow: where this corner lies along the crack, and how much of it is open at rest (below zero: light runs to its root).
// For a limb: texcoord2 is the arm from its joint, the width it crosses and its strides in a loop; texcoord3 the beat of the stride it moves
// on, how far it swings, and how far it is lifted.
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
            struct v2f { float4 pos : SV_POSITION; float3 alpha : TEXCOORD2; float3 uv : TEXCOORD0; nointerpolation float3 ink : TEXCOORD1; nointerpolation float4 flow : TEXCOORD3; };
            v2f vert(appdata v)
            {
                v2f o; float turn=6.2831853*_Loop;
                float2 lie=float2(v.arm.x,v.arm.y*v.lay.x);
                float3 kind=step(float3(.5,1.5,2.5),v.uv.z); bool travels=kind.y>kind.z, limb=v.uv.z>3.5&&v.uv.z<4.5, print=v.uv.z>4.5&&v.uv.z<5.5, crack=v.uv.z>5.5&&v.uv.z<7.5, widens=v.uv.z>7.5, runs=kind.z>0.&&v.uv.z<3.5;
                float seen=1.; float2 gone=0.;
                if (travels)
                {
                    // It is thrown, drifts with the ink and dries; it goes back while it cannot be seen.
                    float p=frac(v.uv.w*_Loop+v.ink.w); seen=smoothstep(0.,.22,p)*smoothstep(1.,.7,p);
                    v.arm.xy*=.45+.55*seen; gone=v.lay.zw*(p-.5);
                }
                else if (print) { float p=frac(v.uv.w*_Loop+v.ink.w); seen=smoothstep(0.,.012,p)*smoothstep(.26,.03,p); }
                else if (widens) { float p=frac(v.uv.w*_Loop+v.ink.w); seen=smoothstep(0.,.18,p)*smoothstep(.95,.4,p); v.arm.xy*=lerp(.2,1.,1.-(1.-p)*(1.-p)); }
                else if (limb)
                {
                    float beat=turn*v.arm.w+v.lay.y; gone=float2(v.arm.z*(frac(v.uv.w*_Loop+v.ink.w)-.5),v.lay.w*sin(beat));
                    v.arm.zw=float2(degrees(v.lay.z*sin(beat)),0.); v.lay.y=0.;
                }
                else if (!runs&&!crack)
                {
                    float beats=1.+floor(3.*frac(v.ink.w*7.));
                    v.arm.xy-=v.lay.zw*(.27-.27*cos(turn*beats+v.ink.w*40.));
                }
                float turns=round(v.arm.w*.001), sway=v.arm.w-1000.*turns;
                float s,q; sincos(radians(v.arm.z+sway*sin(turn+sway)+360.*frac(turns*_Loop)),s,q);
                float2 now=float2(q*v.arm.x-s*v.arm.y,(s*v.arm.x+q*v.arm.y)*v.lay.x);
                v.vertex.xy+=_Unit*(now-lie);
                // One slow swell passes through all the paint, so strokes that lie on each other move together.
                float2 p=v.vertex.xy/_Size;
                float2 swell=.0060*float2(sin(6.1*p.y+turn)+.6*sin(4.3*p.x-turn+1.),sin(5.3*p.x+turn+2.)+.6*sin(7.7*p.y-turn));
                // Running paint waves like a ribbon in water, more the further it is from where it began.
                if (runs) swell+=.017*v.uv.x*sin(6.2831853*(1.3*v.uv.x-2.*_Loop)+5.*v.ink.w)*float2(.35,1.);
                float t=v.ink.w*17.;
                if (kind.y<.5) swell+=_Drift*(v.ink.w>0. ? 1. : 0.)*float2(sin(turn+t),.7*cos(turn+t*.83)+.3*sin(2.*turn+t*2.1));
                v.vertex.xy+=_Size*(limb||print||crack||widens ? gone : kind.x*swell+gone);
                o.pos=UnityObjectToClipPos(v.vertex);
                o.uv=float3(v.uv.xy,runs ? 3. : limb||print||widens ? 0. : v.uv.z); o.ink=v.ink.xyz; o.alpha=float3(v.color.a*seen,v.lay.y==0. ? 1. : v.lay.y*now.y,v.lay.z);
                o.flow=runs ? float4(v.uv.w,v.ink.w,v.lay.zw) : crack ? float4(frac(v.uv.w*_Loop+v.ink.w),abs(v.lay.w),v.lay.w<0. ? 1. : 0.,0.) : 0.;
                return o;
            }
            // Bright and dark hairs along a stroke, moved on by a share of the loop.
            float Run(float2 uv, float on) { return Cloud(float2(uv.x*9.-on*2.6,uv.y*150.))*.6+Cloud(float2(uv.x*4.-on*1.6,uv.y*34.))*.4-.5; }
            // One brush load, 0 at its wet head and 1 where its tail ends: it narrows and dries out to nothing.
            float2 Load(float x, float row, float across, float2 dx, float2 dy)
            {
                float y=(across-.5)*(1.+.7*x)+.5;
                float2 at=float2((1.+x*2046.)/2048.,1.-(row+clamp(y,.01,.99))*.125);
                return tex2Dgrad(_MainTex,at,dx,dy).rg*float2(saturate(min(y,1.-y)*40.),1.);
            }
            // Paint running along a stroke. Loads follow each other at even distances; each wet head goes over the dry end of the one before.
            float4 Running(v2f i)
            {
                float2 dx=ddx(i.uv.xy), dy=ddy(i.uv.xy);
                float rounds=abs(i.flow.x), loads=i.flow.z; bool loose=i.flow.w>1.5; float bare=loose ? i.flow.w-2. : i.flow.w;
                float along=i.flow.x>0. ? i.uv.x : 1.-i.uv.x, sheet=(1.-i.uv.y)*8., row=floor(sheet), across=sheet-row;
                float on=rounds*_Loop+i.flow.y-loads*along, behind=frac(on);
                dx.x*=loads*.7; dy.x*=loads*.7;
                // A loose load is one ribbon with open air behind it: it runs out to a point and fades there as thin paint, all hairs together.
                float2 young, old=0.;
                if (loose)
                {
                    bool line_=row>2.5; float x=saturate(behind/(line_ ? .62 : .88)), tip=sqrt(smoothstep(0.,line_ ? .10 : .04,x))*(1.-(line_ ? .5 : .72)*x);
                    young=Load(line_ ? .56+.44*x : .02+.55*x,row,(across-.5)/max(.05,tip)+.5,dx,dy)*float2(smoothstep(1.,line_ ? .8 : .45,x),1.);
                    // On an open path it dries up before the path ends; a closed ring has a whole number of loads and no end.
                    if (frac(loads)>.01) young.r*=smoothstep(1.,.86,along);
                }
                else { young=Load(behind/1.2,row,across,dx,dy); old=Load((behind+1.)/1.2,row,across,dx,dy); }
                float wet=smoothstep(.30,.0,behind)*young.r;
                float2 paint=float2(max(young.r,old.r),lerp(old.g,young.g,young.r)+.22*wet-.10);
                // The stroke's own shape stays: beyond its edges and past its dry end there is no paint.
                float2 shape=loose ? 1. : tex2D(_MainTex,i.uv.xy).rg;
                return float4(shape.r*lerp(1.,paint.r,bare),lerp(shape.g,paint.g,loose ? 1. : .75),0.,0.);
            }
            // Light goes along a crack and dies away behind it. The crack opens to its full length for it and draws back afterwards.
            float4 Lightning(v2f i)
            {
                float p=i.flow.x, s=i.alpha.z, x=1.8*p-(i.flow.z>0. ? 1.-s : s), lit=smoothstep(0.,.16,x)*smoothstep(.78,.14,x);
                float open=lerp(i.flow.y,1.,smoothstep(0.,.34,p)*smoothstep(1.,.55,p)), a=smoothstep(open+.03,open-.13,s);
                float3 colour=lerp(_Pal[(int)(i.ink.x+.5)].rgb,_Pal[(int)(i.ink.y+.5)].rgb,.35+.65*lit);
                if (i.uv.z>6.5)
                {
                    // The glow falls on whatever is beside the crack: it adds light and covers little.
                    float far=saturate(1.-dot(i.uv.xy,i.uv.xy)); a*=far*far*(.10+.90*lit)*i.alpha.x;
                    return float4(colour*a,a*.2);
                }
                float2 dx=ddx(i.uv.xy), dy=ddy(i.uv.xy); float sheet=(1.-i.uv.y)*8., row=floor(sheet), wide=.5+.5*lit;
                float y=(sheet-row-.5)/wide+.5; dx.y/=wide; dy.y/=wide;
                a*=tex2Dgrad(_MainTex,float2(i.uv.x,1.-(row+clamp(y,.01,.99))*.125),dx,dy).r*saturate(min(y,1.-y)*40.)*(.75+.25*lit)*i.alpha.x;
                return float4(colour*a,a);
            }
            float4 frag(v2f i) : SV_Target
            {
                if (i.uv.z>5.5) return Lightning(i);
                float4 t; float run=0.;
                UNITY_BRANCH if (i.uv.z>2.5) t=Running(i);
                else
                {
                t=tex2D(_MainTex,i.uv.xy);
                // The colour runs slowly down the stroke, hair by hair. Two runs take turns, each back at its start while it cannot be seen.
                float2 on=frac(_Loop+float2(0.,.5)), seen=sin(3.14159265*on);
                run=saturate(i.uv.z)*(Run(i.uv.xy,on.x)*seen.x+Run(i.uv.xy+float2(.37,.0),on.y)*seen.y);
                }
                float thick=smoothstep(.5-i.ink.z,.5+i.ink.z,t.g+.55*run);
                float3 colour=lerp(_Pal[(int)(i.ink.x+.5)].rgb,_Pal[(int)(i.ink.y+.5)].rgb,thick);
                // Where running paint thins out it takes the stroke's strong colour: a pale one half covering the dark would look muddy.
                if (i.uv.z>2.5) colour=lerp(_Pal[(int)(i.ink.y+.5)].rgb,colour,smoothstep(.2,.95,t.r));
                float a=t.r*i.alpha.x*saturate(i.alpha.y/max(1e-4,fwidth(i.alpha.y))+.5);
                return float4(colour*a,a);
            }
            ENDCG
        }
    }
}
