Shader "RogueHalla/Relief/GreatTree"
{
    // The giant tree of the Plague bog. Wood is one closed surface, every leaf mass is a pile of brush dabs whose
    // soft edges are painted here. The first pass keeps only the nearest surface, so the faded tree is one clean veil.
    Properties
    {
        [NoScaleOffset] _Paint("Regional pigments", 2DArray) = "" {}
        _Coverage("How solid the crown is in the clearing", Range(0,1)) = 1
        _Eye("Clearing: tile x, tile y, inner and outer radius", Vector) = (0,0,0,0)
        _Around("How solid it is outside the clearing", Range(0,1)) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent"
               "Queue"="Transparent" "DisableBatching"="True" }
        HLSLINCLUDE
        #pragma target 3.5
        #pragma require 2darray
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
        TEXTURE2D_ARRAY(_Paint); SAMPLER(sampler_Paint);
        TEXTURE2D(_RhShadowMask); SAMPLER(sampler_RhShadowMask);
        float4 _RhInkClock;
        CBUFFER_START(UnityPerMaterial)
            float4 _MapSize;
            float4 _Eye;
            float _Coverage;
            float _Around;
        CBUFFER_END
        #include "SculptedLight.hlsl"
        struct Paper { float3 pos : POSITION; float3 normal : NORMAL; float4 color : COLOR; float2 dab : TEXCOORD0; };
        struct Wash
        {
            float4 pos : SV_POSITION;
            float3 pigment : TEXCOORD0;
            float3 normal : TEXCOORD1;
            float3 model : TEXCOORD2;
            float2 dab : TEXCOORD3;
            float3 page : TEXCOORD4;
        };
        Wash Vert(Paper v)
        {
            Wash o;
            float3 w=TransformObjectToWorld(v.pos);
            float h=v.pos.y;
            float t=_RhInkClock.x*step(.5,_RhInkClock.y);
            float2 tile=float2(w.x,(.6257795*h-w.y)/.78);
            o.model=float3(tile.x,h,tile.y);
            float bough=step(1.5,v.color.a*255.);
            // Slow life: whole tufts lean with the wind, the ends of leaves a little more. The wood never moves.
            float gust=sin(t*.55+dot(tile,float2(.23,.17)))+.5*sin(t*.83+dot(tile,float2(-.41,.52))+.3*h);
            float tip=v.dab.y*step(.001,v.dab.x);
            float hang=bough*step(.75,v.dab.x);
            float4 lash=0.;
            if(hang>.5)
            {
                // Hanging moss turns to the eye. It swings later and slower than the leaves, most at its loose end.
                float side=(frac(v.dab.x*4.)-.5)*4.*v.normal.x*1.087;
                lash=float4(side,v.normal.y*19.,v.normal.z*8.,1.);
                float late=t*.41-1.3*v.dab.y+dot(tile,float2(.19,.13));
                w.x+=side+.13*pow(v.dab.y,1.5)*(sin(late)+.35*sin(late*1.7+lash.y));
                tip=0.;
            }
            w.xy+=bough*(.028*gust*float2(1.,.3)+tip*.022*float2(sin(t*1.2+h+tile.x*1.7),cos(t*1.05+tile.y*1.9)));
            o.pigment=LinearToSRGB(v.color.rgb);
            o.normal=hang>.5 ? lash.xyz : TransformObjectToWorldNormal(v.normal);
            o.dab=v.dab;
            o.page=float3(w.x,-w.y/.78,bough);
            // The same depth as Stone.shader, so the marsh and the tree cut each other correctly.
            w.z=52.+.6*(clamp((-tile.y*.78-GetCameraPositionWS().y)*.80228,-18.,18.)-.78*h);
            o.pos=TransformWorldToHClip(w);
            return o;
        }
        float Veil(Wash i)
        {
            // The foot of the trunk and the roots stay solid: they are the wall.
            float up=smoothstep(1.7,3.3,i.model.y);
            // Round on screen, and wide enough that no ring shows as it walks along.
            float open=lerp(_Coverage,_Around,smoothstep(_Eye.z,_Eye.w,length((i.page.xy-_Eye.xy)*float2(1.,.78))));
            return lerp(1.,open,up);
        }
        // The picture plane in tiles. Leaves, moss and broken faces take their dabs from it, so a dab has one size
        // everywhere, about that of a leaf. Only bark has strokes that run along the wood.
        float2 Page(float3 p) { return float2(p.x,.78*p.z-.6257795*p.y); }
        float Threads(float x,float y,float ph)
        {
            return saturate(.5+.17*sin(x*15.+3.*ph)+.19*sin(x*37.+7.*ph+1.2*sin(y*1.1+ph))+.17*sin(x*67.+5.*ph+.8*sin(y*2.3)));
        }
        // How much paint this point carries. A dab has no hard edge: it thins out over what lies behind it.
        // kind: 0 brush dab, 1 leaf, 2 mist, 3 hanging moss.
        float Brush(Wash i,out float kind,out float across)
        {
            kind=-1.; across=0.;
            if(i.dab.x<.001) return 1.;
            kind=min(3.,floor(i.dab.x*4.));
            across=frac(i.dab.x*4.)*2.-1.;
            across=clamp(across/.92,-1.,1.);
            if(i.page.z<.5) kind=0.;
            float b=(i.dab.y-.5)/.48;
            float hair=SAMPLE_TEXTURE2D_ARRAY_BIAS(_Paint,sampler_Paint,i.page.z<.5 ? .23*(i.model.xz*.61+i.model.y*float2(.37,-.43)) : Page(i.model)*.47,3.,i.page.z*3.6).a-.42;
            if(i.page.z<.5) { float a=abs(i.dab.x*8.-1.)/.92; return smoothstep(0.,.12,1.-a-b*b*.8-.42*hair); }
            if(kind<.5) return smoothstep(.0,.95,1.-length(float2(across,b))+.40*hair);
            if(kind>2.5)
            {
                // Threads: a full mat at the top that thins to single loose ends, each of its own length.
                float d=saturate((i.dab.y-.02)/.96),y=d*i.normal.z,ph=i.normal.y;
                float x=i.normal.x+.09*sin(y*1.7+ph)+.04*sin(y*4.1+2.*ph);
                float thread=Threads(x,y,ph);
                float rim=smoothstep(.0,.42,lerp(1.,.42,d)-abs(across)+.34*(thread-.5));
                return rim*smoothstep(d-.30,d+.22,lerp(.30,1.12,thread)*(1.-.34*across*across))*smoothstep(0.,.10,d-.13*across*across+.06*(thread-.5));
            }
            if(kind>1.5) { float m=1.-saturate(length(float2(across,b))); return .16*m*m*(3.-2.*m)*(1.+.5*hair); }
            // Round leaf: widest above the middle, blunt at the tip.
            float wide=sqrt(saturate(1.-b*b))*(1.-.22*b);
            return smoothstep(.0,.42,wide-abs(across));
        }
        float4 Nearest(Wash i) : SV_Target
        {
            float kind,across; float ink=Brush(i,kind,across);
            clip(kind>1.5 && kind<2.5 ? -1. : ink-.55);
            return 0;
        }
        float4 Paint(Wash i) : SV_Target
        {
            float kind,across; float paint=Brush(i,kind,across);
            clip(paint-.01);
            float veil=Veil(i);
            float3 p=i.model;
            if(kind>2.5) p.x+=i.normal.x;
            float3 normal=kind>2.5 ? normalize(float3(-.25,-.1,.9)) : normalize(i.normal);
            float2 mark=float2(p.x+.53*p.z+.18*p.y,.75*p.z-.84*p.y+.131*p.x);
            float4 rice=SAMPLE_TEXTURE2D_ARRAY(_Paint,sampler_Paint,mark*.163,12.);
            float4 dry=SAMPLE_TEXTURE2D_ARRAY(_Paint,sampler_Paint,mark*.083+rice.rg*.028,3.);
            float stroke=clamp(.23*(rice.r-.779)+.12*(dry.a-.4)+.08*(rice.a-.8),-.125,.094);
            float3 color=i.pigment,own=color;
            float leaf=i.page.z;
            float2 small=Page(p);
            float4 dabs=SAMPLE_TEXTURE2D_ARRAY_BIAS(_Paint,sampler_Paint,float2(small.x+.31*small.y,small.y-.27*small.x)*.71,12.,2.6);
            float fleck=clamp(.34*(dabs.r-.779)+.16*(dabs.a-.8),-.06,.05);
            // Moss and everything that lies open to the sky takes small dabs too.
            bool growth=leaf<.5 && i.dab.x<.001 && i.dab.y>.1 && i.dab.y<.5;
            float flat=leaf>.5 || growth ? 1. : max(smoothstep(.70,.95,SculptedNormal(normal).y),smoothstep(.0,.06,color.g-color.r));
            stroke=lerp(stroke,fleck,flat);
            if(leaf<.5)
            {
                // Bark: broken ink lines run up the wood and gather where it turns away.
                float3 ink=float3(.085,.060,.060);
                float grain=SAMPLE_TEXTURE2D_ARRAY(_Paint,sampler_Paint,float2(.21*(p.x+p.z)+.05*rice.g,.045*p.y-.045*p.z),3.).a;
                float turn=1.-saturate(abs(dot(normal,float3(0.,0.,-1.))));
                color=lerp(color,ink,(growth ? .15 : .55)*smoothstep(.62,.98,turn+1.2*stroke));
                color=lerp(color,ink,.34*(1.-flat)*(1.-smoothstep(.22,.40,grain)));
                color*=1.+.22*(1.-flat)*(grain-.45);
                // Boughs stand in the crown's own shade, dark between the clouds.
                color*=1.+.22*smoothstep(.25,.85,SculptedNormal(normal).y);
                own=color;
                color*=lerp(1.,float3(.46,.44,.45),smoothstep(4.5,11.,p.y)*(growth ? .3 : 1.));
                if(i.dab.x>.001) color=lerp(i.pigment*lerp(1.,.46,smoothstep(4.5,11.,p.y)),color,.35);
                // The lowest edge of the roots sinks into the mud instead of ending in a line.
                bool drift=i.dab.x<.001 && i.dab.y>.5;
                veil*=drift ? smoothstep(-.02,.05,p.y+.3*stroke) : smoothstep(.02,.34,p.y+1.6*stroke);
            }
            else
            {
                // Watercolour: wet blooms inside a tuft, a leaf slightly cupped, blue-green where the form turns under.
                color*=1.+1.1*fleck;
                if(kind>.5 && kind<1.5) color*=1.+.07*across-.05*(1.-abs(across));
                if(kind>2.5) color*=.72+.50*Threads(i.normal.x+.09*sin(i.dab.y*i.normal.z*1.7+i.normal.y),i.dab.y*i.normal.z,i.normal.y);
                // A hanging leaf turned from the light still shows some sky.
                float3 form=SculptedNormal(normal);
                normal=normalize(normal+float3(0.,.35,-.35));
                float facing=dot(form,float3(0.,.6257795,.78));
                // The sun stands upper left on the screen, whichever way the map turned the tree.
                float sun=smoothstep(-.10,.86,dot(form,float3(-.66,.72,-.20))+.5*stroke);
                color*=lerp(float3(.52,.63,.66),float3(.96,.92,.82),sun);
                // Through the glass single leaves give way to the wash of their tuft.
                if(kind<2.5) color=lerp(color,float3(.17,.30,.28)*(.22+1.30*dot(i.pigment,float3(.3,.59,.11)))*(.82+.30*smoothstep(-.2,.9,facing)),.80*smoothstep(0.,.6,1.-veil));
            }
            color+=stroke*.6*lerp(float3(.61,.77,.87),float3(.93,.88,.78),color.g);
            float3 sn=SculptedNormal(normal);
            if(leaf>.5) sn=normalize(sn+float3(0.,0.,.5));
            float hidden=0.;
            [branch] if(_RhShade.x>.5 && _RhSwitch.y>.5 && leaf<.5)
            {
                float reach=SAMPLE_TEXTURE2D_LOD(_RhShadowMask,sampler_RhShadowMask,p.xz*_MapSize.xy,0.).g*_RhShade.y;
                hidden=.6*smoothstep(.04,.5,reach-p.y+.5*stroke)*(1.-smoothstep(5.,7.5,p.y));
            }
            float3 day=SculptedDayAt(p.xz,sn,hidden,.42*saturate(1.-p.y/.62));
            color*=day;
            float3 ld,ls;
            SculptedLights(float3(p.xz,p.y),sn,.05,.86,ld,ls);
            color=saturate(SculptedApply(color,.76*SculptedDusk(day)*ld,.81*ls));
            // The bog's light is green. It may darken the bark but not turn it green.
            float3 grey=float3(.299,.587,.114);
            if(leaf<.5) color=lerp(color,own*dot(color,grey)/max(.02,dot(own,grey)),.8);
            #if !defined(UNITY_COLORSPACE_GAMMA)
                color=pow(color,2.2);
            #endif
            if(kind>1.5 && kind<2.5) return float4(color,veil*paint);
            // Through the glass a soft edge would count twice, so it draws in as the crown opens.
            return float4(color,veil*(paint>.55 ? 1. : paint/.55*lerp(.22,1.,smoothstep(.55,1.,veil))));
        }
        ENDHLSL
        Pass
        {
            Name "Nearest"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Off ZWrite On ZTest LEqual ColorMask 0
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Nearest
            ENDHLSL
        }
        Pass
        {
            Name "Veil"
            Tags { "LightMode"="Universal2D" }
            Cull Off ZWrite Off ZTest LEqual Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Paint
            ENDHLSL
        }
    }
}
