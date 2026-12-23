Shader "RogueHalla/Sculpture/Figure"
{
    Properties
    {
        _Mineral ("Mineral pigment", Float) = 0
        _Preparation ("Observed build-up", Vector) = (0,0,0,0)
        _Floor ("Foot line", Float) = 0
        _Emblem ("Regional ink strength", Vector) = (0,0,0,0)
        _SealStroke ("Defeat brush, progress and turn", Vector) = (0,0,0,0)
        _Coverage ("Coverage", Range(0,1)) = 1
        _Response ("Ink, light, tint and death", Vector) = (0,0,0,0)
        _Tint ("Wish tint", Color) = (1,1,1,1)
        _ChampionContour ("Champion contour", Vector) = (0,0,0,0)
        _Dye ("Cloth wash", Vector) = (0,0,0,0)
        _DyeBlend ("Clothes and gilding", Vector) = (0,0,0,0)
        _Line ("Thread at the edge", Vector) = (0,0,0,0)
        _GoldLow ("Dark bronze", Vector) = (0,0,0,0)
        _GoldMid ("Ochre", Vector) = (0,0,0,0)
        _GoldBright ("Gold leaf", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Name "Sculpture"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Off ZWrite On ZTest LEqual Blend One Zero
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vertex
            #pragma fragment Brush
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4 _RhInkClock;
            #include "../Relief/SculptedLight.hlsl"
            TEXTURE2D(_RhShadowMask); SAMPLER(sampler_RhShadowMask);
            CBUFFER_START(UnityPerMaterial)
                float4 _Response, _Tint, _Emblem, _SealStroke, _ChampionContour, _Preparation;
                float4 _Dye, _DyeBlend, _Line, _GoldLow, _GoldMid, _GoldBright;
                float _Floor, _Mineral, _Coverage;
            CBUFFER_END
            struct Input
            {
                float3 p : POSITION;
                float3 n : NORMAL;
                float4 paint : COLOR;
                float4 type : TEXCOORD0;
                float2 fit : TEXCOORD1;
            };
            struct Screen
            {
                float4 clip : SV_POSITION;
                float3 normal : TEXCOORD0;
                float3 colour : TEXCOORD1;
                float4 type : TEXCOORD2;
                float3 ink : TEXCOORD3;
                float2 edging : TEXCOORD4;
                float3 lightPoint : TEXCOORD5;
            };
            Screen Vertex(Input i)
            {
                Screen o;
                float3 w=TransformObjectToWorld(i.p);
                // Actors pitch in the opposite direction to scenery. Recover S and H
                // before adding the camera-dependent drawing offset to world Z.
                float dy=w.y-_Floor;
                o.lightPoint=float3(w.x,-_Floor/.78-.78*dy-.6257795*w.z,
                    max(0.,.6257795*dy-.78*w.z));
                // This orthographic layer sits behind all zero-depth sprites. True mesh
                // depth is retained between surfaces. The frontmost actor is lowest on screen.
                w.z+=17.+clamp((_Floor-GetCameraPositionWS().y)*.80228,-10.,10.);
                o.clip=TransformWorldToHClip(w);
                o.normal=TransformObjectToWorldNormal(i.n);
                o.colour=i.paint.rgb; o.type=i.type;
                uint flags=(uint)round(i.fit.x);
                o.edging=float2(i.fit.y, (flags&16u)!=0u ? 1. : 0.);
                if (flags!=0u)
                {
                    float amount=((flags&1u)!=0u ? _DyeBlend.x : 0.)+((flags&2u)!=0u ? _DyeBlend.y : 0.);
                    float shade=clamp(dot(o.colour,float3(.2126,.7152,.0722))/.24,.28,1.7);
                    if (amount>0.) o.colour=saturate(lerp(o.colour,_Dye.rgb*shade,amount));
                    float gold=((flags&4u)!=0u ? _DyeBlend.z : 0.)+((flags&8u)!=0u ? _DyeBlend.w : 0.);
                    if (gold>0.)
                    {
                        float v=saturate(pow(max(0.,dot(o.colour,float3(.2126,.7152,.0722))),.48)*1.15);
                        float3 leaf=v<.55 ? lerp(_GoldLow.rgb,_GoldMid.rgb,v/.55)
                                            : lerp(_GoldMid.rgb,_GoldBright.rgb,(v-.55)/.45);
                        o.colour=lerp(o.colour,leaf,saturate(gold));
                    }
                }
                o.ink=i.p*float3(52.,35.,58.);
                return o;
            }
            float4 Brush(Screen i, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
            {
                // Coverage fades without allowing every internal triangle to show through.
                if (_Coverage<.9999)
                {
                    float v=frac(52.982*frac(dot(floor(i.clip.xy),float2(.06711056,.00583715))));
                    clip(_Coverage-v-.0001);
                }
                float3 n=normalize(i.normal)*IS_FRONT_VFACE(face,1.,-1.);
                float3 p=i.ink;
                float wide=sin(.31*p.y+.34*p.x+sin(.21*p.z));
                float fleck=sin(p.x+.23*p.z+wide)*cos(.49*p.y-.19*p.x);
                float nib=sin(2.04*p.x+1.77*p.z+.85*wide);
                float wash=.065*wide+.054*fleck+.018*nib;
                if (_Response.w>0.)
                {
                    // Pigment tears along a broad stroke, then breaks into short dry edges.
                    float remaining=.5+.215*wide+.177*fleck+.094*nib;
                    clip(remaining-_Response.w);
                    wash+=.24*(1.-smoothstep(.0,.085,remaining-_Response.w));
                }
                float skin=i.type.x*(1.-_Mineral);
                float lum=dot(i.colour,float3(.2126,.7152,.0722));
                float light=dot(n,normalize(float3(-.48,.71,-.56)))+wash;
                float strip=smoothstep(.19,.245,light);
                float3 shadow=lerp(float3(.35,.37,.57),float3(.79,.53,.47),skin);
                float3 tone=lerp(shadow,float3(1.1,1.045,1.015),.62*strip+.38*saturate(light+.18));
                tone+=float3(.14,.13,.085)*smoothstep(.78,.82,light);
                float3 colour=i.colour*tone*(1.+wash*(1.-.52*skin));
                float enamel=_Mineral>.5?.12:i.type.y;
                colour+=float3(1.,.88,.65)*pow(saturate(dot(n,normalize(float3(-.31,.48,-.84)))),15.)*enamel*.62;
                float rim=1.-smoothstep(.105,.58,abs(n.z)+.05*wide+.055*fleck);
                float3 dry=lerp(float3(.014,.009,.025),float3(.126,.039,.062),skin);
                float body=saturate(.36+.46*smoothstep(.15,.55,lum));
                colour=lerp(colour,dry,rim*body);
                colour+=float3(.7,.83,1.)*saturate(n.y-.57)*.085;
                if (_Mineral>.5)
                {
                    colour+=i.type.rgb*(1.22+.16*wide+.081*fleck);
                    float pigment=saturate(i.type.w*_Preparation.w);
                    colour+=_Preparation.rgb*pigment*(.89+.23*wide+.16*fleck+.12*nib);
                }
                else colour=lerp(colour,i.colour*1.12,saturate(i.type.z));
                if (_Emblem.w>.5)
                {
                    float relief=smoothstep(.09,.57,lum);
                    colour=lerp(.20*colour,colour*_Emblem.rgb,relief);
                    if (_Emblem.w>1.5)
                    {
                        // A garnet vein separates the seal from violet paving.
                        float garnet=smoothstep(.03,.18,lum)*(.91+.09*wide);
                        colour+=float3(.69,.042,.096)*garnet;
                        float vein=smoothstep(.099,.156,lum+.011*fleck+.009*wide);
                        colour+=float3(.34,.120,.105)*vein;
                    }
                    if (abs(_SealStroke.w)>.5)
                    {
                        // Wrap a wet, split brush around the existing ring. Pull the
                        // inner calligraphy through as the outer rim closes.
                        float2 uv=i.ink.xz/float2(52.,58.);
                        float2 axis=_SealStroke.xy;
                        float crossDir=dot(uv,float2(-axis.y,axis.x))*_SealStroke.w;
                        float sweep=frac(atan2(crossDir,dot(uv,axis)+.00001)*.15915494+1.);
                        float radius=length(uv);
                        float rimStart=.045+.79*sweep;
                        float centreStart=.80-.43*radius+.035*wide;
                        float delay=lerp(centreStart,rimStart,smoothstep(.38,.61,radius));
                        delay=clamp(delay+.021*fleck+.013*nib,.008,.93);
                        float fresh=_SealStroke.z-delay;
                        clip(fresh);
                        float glint=1.-smoothstep(.0,.057,fresh);
                        colour+=glint*(.44*colour+float3(.17,.10,.042))*(.5+.5*relief);
                    }
                }
                // Keep the painted hem inside the silhouette. Status and impact always take precedence.
                if (_Line.w>0. && i.edging.x>.5)
                {
                    float edge=1.-smoothstep(.08,.26+.4*_Line.w,abs(n.z)+.084*wide+.048*fleck);
                    float broken=saturate(.79+.25*wide+.14*nib+.18*i.edging.y);
                    colour=lerp(colour,_Line.rgb,edge*broken);
                }
                // Break the light along the upper planes on basalt and retain
                // deep blue-black ink against snow. Leave gold trim and hits intact.
                if (_ChampionContour.w>0. && _Line.w<=0. && _Response.x<.5)
                {
                    float contour=1.-smoothstep(.10,.48,abs(n.z)+.042*wide+.022*fleck);
                    float dryEdge=saturate(.85+.18*wide+.13*fleck);
                    float ridge=smoothstep(-.13,.14,n.y-.29*n.x+.21*wide+.09*nib);
                    float floorLight=saturate(_ChampionContour.w-1.);
                    float bodyLight=dot(colour,float3(.2126,.7152,.0722));
                    float glint=(1.-floorLight)*ridge*smoothstep(.24,.44,contour);
                    float deep=lerp(.52,.75,floorLight)*(1.-smoothstep(.22,.43,bodyLight));
                    float3 shade=colour*float3(.18,.22,.36);
                    float3 edge=lerp(lerp(colour,shade,deep),max(colour,_ChampionContour.rgb),glint*.79);
                    float quiet=1.-saturate(_Response.y+_Response.z);
                    colour=lerp(colour,edge,contour*dryEdge*quiet);
                }
                [branch] if (_Emblem.w<.5 && _Response.x<.5 && _Line.w<=0.)
                {
                    float3 sn=SculptedNormal(float3(n.xy,-n.z));
                    float hidden=0.;
                    [branch] if (_RhSwitch.y>.5 && min(_RhMapInfo.x,_RhMapInfo.y)>0.)
                    {
                        // With the scenery picture, compare this point's height with the shadow's.
                        // The flat picture only knows the ground, so follow the sun ray down to it.
                        float2 foot=i.lightPoint.xy+(1.-_RhShade.x)*float2(.85,.577)*i.lightPoint.z;
                        float4 cast=SAMPLE_TEXTURE2D_LOD(_RhShadowMask,sampler_RhShadowMask,
                            saturate(foot/_RhMapInfo.xy),0.);
                        hidden=lerp(cast.r,smoothstep(.02,.34,cast.g*_RhShade.y-i.lightPoint.z),_RhShade.x);
                    }
                    // A fighter keeps most of the painted colour in any shade (P-WORLD-LIGHT-1: at least .72).
                    colour*=lerp(1.,SculptedDayAt(i.lightPoint.xy,sn,hidden,0.),.49);
                    [branch] if (_RhLG.y>.5)
                    {
                        float3 ld,ls;
                        SculptedLights(i.lightPoint,sn,.073,.88,ld,ls);
                        colour=SculptedApply(colour,ld,ls);
                    }
                }
                colour=lerp(colour,_Tint.rgb,min(_Response.z,.86)*.66);
                colour+=_Response.y*float3(.55,.34,.135)*(.26+rim);
                if (_Response.x>.5)
                {
                    float negative=1.-smoothstep(.32,.47,light+.33*lum);
                    colour=lerp(float3(.004,.004,.004),1.,negative);
                }
                return float4(colour,1.);
            }
            ENDHLSL
        }
    }
}
