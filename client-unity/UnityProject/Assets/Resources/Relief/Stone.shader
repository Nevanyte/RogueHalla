Shader "RogueHalla/Relief/Stone"
{
    Properties
    {
        [HideInInspector] _LipSource("Source contribution", Float) = 1
        [HideInInspector] _LipTarget("Ground contribution", Float) = 0
        [HideInInspector] _PracticeCourt("Practice wash", Float) = 0
        [HideInInspector][NoScaleOffset] _RhLiquidFlow("Room currents", 2D) = "black" {}
        [HideInInspector] _RhLiquidInvSize("Room and crater", Vector) = (0,0,0,0)
        [NoScaleOffset] _Paint("Regional pigments", 2DArray) = "" {}
        _Openings("Breaches", 2D) = "black" {}
        _People("Actor cutaways", 2D) = "black" {}
        [HideInInspector] _CourtCells("Practice wall rank", 2D) = "black" {}
        _Footing("Wall and floor ownership", 2D) = "black" {}
        _Coverage("Roof coverage", Range(0,1)) = 1
        [HideInInspector] _TempleBase("Temple base", Float) = 0
        // 0 solid stone only. Stone that opens over a fighter is drawn after all of it: 1 its nearest surface into the depth, 2 its colour as glass.
        [HideInInspector] _Sheet("Solid, depth, glass", Float) = 0
        [HideInInspector] _SheetMask("Colour written", Float) = 15
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent"
               "Queue"="Transparent" "DisableBatching"="True" }
        Pass
        {
            Name "Relief"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Off ZWrite On ZTest LEqual ColorMask [_SheetMask] Blend [_LipSource] [_LipTarget], One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 3.5
            #pragma require 2darray
            #pragma vertex Vert
            #pragma fragment Paint
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            TEXTURE2D_ARRAY(_Paint); SAMPLER(sampler_Paint);
            TEXTURE2D(_People); SAMPLER(sampler_People);
            TEXTURE2D(_Footing); SAMPLER(sampler_Footing);
            TEXTURE2D(_Openings); SAMPLER(sampler_Openings);
            float4 _RhInkClock;

            TEXTURE2D(_CourtCells);
            TEXTURE2D(_RhShadowMask); SAMPLER(sampler_RhShadowMask);
            CBUFFER_START(UnityPerMaterial)
                float _PracticeCourt;
                float4 _MapSize;
                float _Coverage;
                float _TempleBase, _Sheet;
                float4 _RhLiquidInvSize;
            CBUFFER_END
            #include "LiquidPigment.hlsl"
            #include "SculptedLight.hlsl"
            #include "StoneShape.hlsl"

            struct Paper
            {
                float3 pos : POSITION;
                float3 normal : NORMAL;
                float4 color : COLOR;
                float2 tags : TEXCOORD0;
            };
            struct Wash
            {
                float4 pos : SV_POSITION;
                float3 pigment : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float3 model : TEXCOORD2;
                float4 labels : TEXCOORD3;
                float2 page : TEXCOORD4;
            };
            Wash Vert(Paper v)
            {
                Wash o;
                float4x4 objectToWorld=GetObjectToWorldMatrix();
                float3 w=TransformObjectToWorld(v.pos);
                float h=v.pos.y*length(objectToWorld._m01_m11_m21);
                float family=round(v.color.a*255.);
                bool wall=v.tags.x<0.;
                bool partition=v.tags.x>1.5;
                float tag=(wall || _TempleBase>.5) ? 0. : v.tags.y;
                float t=_RhInkClock.x*step(.5,_RhInkClock.y);
                float2 tile=float2(w.x, (.6257795*h-w.y)/.78);
                // Shared with the sun shadow, so the two never disagree.
                float2 shift=0.;
                float lifted=h;
                StoneShape(family,tile,h,shift);
                w.x+=shift.x;
                w.y+=(h-lifted)*.6257795;
                o.model=float3(tile.x,h,tile.y);
                // Positive y selects an exact tile, zero is a surviving return,
                // and negative y keeps the architectural cut and paving behaviour.
                float2 owner=wall ? -v.tags : float2(partition ? -1. : 0.,-1.);
                o.labels=float4(family,tag,owner);
                // Each step has its own local coordinates in the two brush bytes.
                // A common centre keeps the inlay registered through every rotation.
                [branch] if(_TempleBase>.5)
                {
                    float2 local=3.*(v.tags-.5);
                    float2 mid=round(v.pos.xz-local);
                    float3 center=TransformObjectToWorld(float3(mid.x,0.,mid.y));
                    // Probe the whole north edge. A single unbroken contour keeps the
                    // cut from crawling along the rim when the player strafes.
                    float2 probe=float2(center.x,-center.y/.78-2.735);
                    float a=SAMPLE_TEXTURE2D_LOD(_People,sampler_People,(probe-float2(1.,0.))*_MapSize.xy,0.).r;
                    float b=SAMPLE_TEXTURE2D_LOD(_People,sampler_People,probe*_MapSize.xy,0.).r;
                    float c=SAMPLE_TEXTURE2D_LOD(_People,sampler_People,(probe+float2(1.,0.))*_MapSize.xy,0.).r;
                    o.labels.xyz=float3(local,max(a,max(b,c)));
                }
                // The wash, glazing and ink stops below use the painter's sRGB values.
                o.pigment=LinearToSRGB(v.color.rgb);
                o.normal=TransformObjectToWorldNormal(v.normal);
                float brush=wall ? 0. : v.tags.x-(partition ? 2. : 0.);
                if(tag>.05 && tag<.275)
                {
                    // Still undergrowth at rest. Only upper leaves and frayed cloth move.
                    float breeze=sin(t*1.25+dot(tile,float2(.5,.31)))+.41*sin(h*2.75-t*1.86);
                    w.xy+=brush*float2(.112*breeze,.045*cos(t*1.69+h*2.));
                }
                if(tag>.80 && tag<.904)
                    w.xy+=brush*float2(.033*sin(t*4.6+tile.y),.064*cos(t*3.11+tile.x*1.81));
                o.page=float2(w.x,-w.y/.78)*_MapSize.xy;
                // Keep real depth within the scenery but reserve a nearer layer for
                // figures. A high cornice must never cut the head off a combatant.
                w.z=52.+.6*(clamp((-tile.y*.78-GetCameraPositionWS().y)*.80228,-18.,18.)-.78*h);
                o.pos=TransformWorldToHClip(w);
                return o;
            }

            // Keep the ground contact fixed. The dry-brush breaks run across cells
            // and around turned faces, so a group reads as one weathered outcrop.
            float3 MineralWash(float3 color,float kind,float3 p,float stroke,float tooth,float sun)
            {
                float2 uv=p.xz+float2(.39,-.64)*p.y;
                float bend=sin(dot(uv,float2(.64,.83))+.64*sin(uv.y*.67));
                float stain=sin(.95*uv.x-.41*uv.y+1.14*bend)+.37*cos(.86*uv.y+.40*uv.x);
                float pool=smoothstep(-.46,.62,stain+stroke*2.8+.17*tooth);
                float drag=abs(sin(dot(uv,float2(1.15,.92))+.94*bend-.57*p.y+1.8*stroke));
                float split=(1.-smoothstep(.017,.122,drag))*(.31+.69*tooth);
                float crest=smoothstep(.32,.88,p.y+.17*sun+stroke);
                float wash=saturate(.28+.52*pool+.19*crest);
                float3 edge, low, high;
                if(kind<5.5)
                {
                    // Blue-black basalt with broken rust and copper threads.
                    low=float3(.090,.112,.176); high=float3(.315,.305,.400);
                    edge=float3(.83,.391,.208);
                }
                else if(kind<6.5)
                {
                    // Wet slate, smoky jade and softened lichen.
                    low=float3(.090,.170,.226); high=float3(.36,.452,.348);
                    edge=float3(.667,.672,.302);
                }
                else if(kind<7.5)
                {
                    // Deep blue fractures under an opaque, snow-lit upper plane.
                    low=float3(.086,.189,.311); high=float3(.669,.841,.877);
                    edge=float3(.817,.971,1.);
                }
                else if(kind>8.5)
                {
                    // Violet slate of the Sentenced, with a cold edge.
                    low=float3(.082,.070,.142); high=float3(.330,.292,.452);
                    edge=float3(.630,.560,.850);
                }
                else
                {
                    // Warm ochre on the sun side of the terraces.
                    low=float3(.425,.239,.211); high=float3(.845,.613,.342);
                    edge=float3(1.,.876,.480);
                }
                float3 dye=lerp(low,high,wash);
                float glaze=kind<5.5?.47:kind<6.5?.53:.39;
                color=lerp(color,dye,glaze);
                color*=.94+.095*pool+.035*tooth;
                float bleed=smoothstep(.40,.84,sun+stroke)*smoothstep(.48,.90,crest);
                return lerp(color,edge,(.045*bleed+split*(.056+.41*pool))*(.18+.82*crest));
            }

            // The top of a wall projects north of its foot. Reveal only the part
            // over observed floor immediately behind a visible actor. The cell
            // beneath the wall, gate thresholds and the contact line stay solid.
            float ShowFooting(Wash i,float clear,float2 owner)
            {
                if(i.model.y<.02) return 1.;
                if(_TempleBase>.5)
                {
                    if(i.labels.z<.76) return 1.;
                    owner=i.model.xz;
                }
                else if(clear<.02 || (i.labels.w<0. && i.labels.z>=0.)) return 1.;
                // How much floor lies under this point: worked out between the middles of the tiles, so no tile edge shows.
                float2 spot=i.page*_MapSize.zw-.5+.16*sin(i.page.yx*_MapSize.wz*2.3+float2(.4,1.9)), low=floor(spot), part=smoothstep(0.,1.,spot-low);
                float4 rock=step(.25,float4(
                    SAMPLE_TEXTURE2D_LOD(_Footing,sampler_Footing,(low+.5)*_MapSize.xy,0.).r,
                    SAMPLE_TEXTURE2D_LOD(_Footing,sampler_Footing,(low+float2(1.5,.5))*_MapSize.xy,0.).r,
                    SAMPLE_TEXTURE2D_LOD(_Footing,sampler_Footing,(low+float2(.5,1.5))*_MapSize.xy,0.).r,
                    SAMPLE_TEXTURE2D_LOD(_Footing,sampler_Footing,(low+1.5)*_MapSize.xy,0.).r));
                float under=lerp(lerp(rock.x,rock.y,part.x),lerp(rock.z,rock.w,part.x),part.y);
                if(_TempleBase>.5 && under>.5) return 1.;
                float solid=SAMPLE_TEXTURE2D_LOD(_Footing,sampler_Footing,owner*_MapSize.xy,0.).r;
                if(solid<.75) return 1.;
                if(_TempleBase>.5) clip(-1.);
                // NoteActor offsets the existing clearing by .86 tiles towards the head.
                float2 feet=i.page-float2(0.,.86*_MapSize.y);
                float at=SAMPLE_TEXTURE2D_LOD(_People,sampler_People,feet,0.).r;
                float see=.91*smoothstep(.04,1.,at)*smoothstep(.04,.76,clear)*(1.-smoothstep(.12,.92,under))*smoothstep(.02,.12,i.model.y);
                return 1.-see;
            }

            // Broken, low-value washes on the recessed natural returns. The
            // ground toe, top pigment and all other material families remain.
            float3 BrokenFaceWash(float3 c,float kind,float3 p,float3 n,float stroke,float tooth)
            {
                float ny=.6257795*n.y+.78*n.z;
                float nz=-.78*n.y+.6257795*n.z;
                float face=(1.-smoothstep(.30,.83,abs(ny)))*(.65+.35*abs(nz));
                float toe=smoothstep(.015,.17,p.y);
                float bend=sin(.73*p.x+.61*p.z+.62*sin(.41*p.z-.53*p.x));
                float level=p.y+.135*bend+.073*sin(1.54*p.x-.84*p.z);
                float stain=sin(1.24*p.x-.78*p.z+1.7*bend)
                           +.48*sin(2.07*p.z+.65*p.x)+2.1*stroke;
                float stainMask=smoothstep(-.52,.46,stain);
                float ledge=1.-smoothstep(.027,.118,abs(level-.44));
                float ledge2=1.-smoothstep(.034,.136,abs(level-.78));
                float dry=smoothstep(.43,.76,stainMask+.13*tooth);
                float ink=(.19*ledge+.13*ledge2)*(1.-.62*dry);
                float lift=.075*dry*smoothstep(.17,.32,level);
                float3 shade=kind<6.5?float3(.85,.89,.87):float3(.83,.88,.96);
                float3 dyed=c*lerp(float3(1.,1.,1.),shade,ink*3.1);
                dyed*=1.+lift;
                // The ledge turns back under the upper plane. A dark pool and a short
                // dragged edge cross tile seams without repeating at each vertex.
                float3 rock=lerp(c,dyed,face*toe);
                float roof=smoothstep(.23,.84,p.y)*(.57+.43*abs(ny));
                float wisp=.80*stain+.58*bend+.34*level;
                float band=abs(wisp-.095+stroke*1.56);
                float fold=1.-smoothstep(.026,.125,band);
                float broken=saturate(.24+.51*tooth+stroke*3.2);
                float shine=smoothstep(.046,.105,band)*(1.-smoothstep(.105,.205,band));
                float3 pool=kind<6.5?float3(.070,.14,.16):float3(.14,.32,.53);
                float3 lip=kind<6.5?float3(.62,.68,.40):float3(.82,.96,.99);
                float layer=saturate(.16+.36*stain+.22*dry);
                rock=lerp(rock,pool,roof*(.21*layer+.53*fold*broken));
                return lerp(rock,lip,roof*.42*shine*broken);
            }

            float3 SunInlay(float3 c,float2 uv,float paper,float tooth)
            {
                float d=length(uv)+.22*paper;
                float2 p=abs(uv);
                float axis=max(p.x,p.y);
                float diag=(p.x+p.y)*.707107;
                float rim=max(axis,.82*diag);
                float ray=min(min(p.x,p.y),.707107*abs(p.y-p.x));
                float rays=1.-smoothstep(.042,.096,ray+.22*(d-.79)+.21*paper);
                rays*=smoothstep(.59,.70,d)*(1.-smoothstep(.87,1.12,d+.40*paper));
                float ring=1.-smoothstep(.026,.075,abs(d-.505));
                float nick=1.-smoothstep(.013,.051,abs(d-.376+.17*paper));
                float bevel=1.-smoothstep(.014,.064,abs(rim-1.18+.32*paper));
                float shade=1.-smoothstep(.045,.132,abs(d-.535));
                float wash=(.63+.32*tooth+.86*paper);
                c=lerp(c,float3(.26,.205,.245),.47*shade+.28*bevel);
                c=lerp(c,float3(.185,.393,.379),(.46*nick+.21*bevel)*wash);
                float3 gold=lerp(float3(.65,.425,.17),float3(.94,.76,.39),.39+.48*tooth+paper);
                return lerp(c,gold,saturate((ring+.89*rays)*wash));
            }

            float4 Paint(Wash i) : SV_Target
            {
                float clear=SAMPLE_TEXTURE2D_LOD(_People,sampler_People,i.page,0.).r;
                float height=i.model.y;
                // Bias into this face to select the right cell on an exact seam.
                float2 side=float2(i.normal.x,.6257795*i.normal.z-.78*i.normal.y);
                float2 tile=i.model.xz-.004*side;
                float2 owner=i.labels.zw;
                float joined=step(.25,owner.y);
                float2 cell=lerp(tile,owner,joined);
                float gone=SAMPLE_TEXTURE2D_LOD(_Openings,sampler_Openings,cell*_MapSize.xy,0.).r;
                float cut=lerp(step(.069,height),joined,step(0.,owner.y));
                clip(.5-gone*cut);
                float fade=ShowFooting(i,clear,cell);
                // Only whole cover groups dissolve. Keep the paving and stone edges continuous.
                fade*=_Coverage;
                // Glass, never a dot pattern: solid pixels here, then the nearest see-through surface, then its colour.
                clip(_Sheet<.5 ? fade-.995 : min(.995-fade,fade-.02)-.00001);
                [branch] if(_Sheet>.5 && _Sheet<1.5) return 0.;
                if(_Sheet<.5) fade=1.;
                float kind=i.labels.x, tag=i.labels.y;
                if(_TempleBase>.5) { kind=0.; tag=0.; }
                float3 p=i.model;
                float3 normal=i.normal*rsqrt(max(.000001,dot(i.normal,i.normal)));
                float2 mark=float2(p.x+.53*p.z+.18*p.y, .75*p.z-.84*p.y+.131*p.x);
                float4 rice=SAMPLE_TEXTURE2D_ARRAY(_Paint,sampler_Paint,mark*.163,12.);
                float4 dry=SAMPLE_TEXTURE2D_ARRAY(_Paint,sampler_Paint,mark*.083+rice.rg*.028,3.);
                float stroke=clamp(.23*(rice.r-.779)+.12*(dry.a-.4)+.08*(rice.a-.8),-.125,.094);
                float tooth=smoothstep(.51,.62,dry.a+.055*rice.g);
                float3 paper=float3(.929,.877,.778);
                float3 ink=float3(.118,.113,.197);
                float sun=dot(normal,normalize(float3(-.554,.737,.396)));
                float crest=smoothstep(.34,.44,sun+stroke);
                float3 color=i.pigment;
                float value=dot(color,float3(.22,.68,.10));
                if(kind>.5)
                {
                    float3 glaze=lerp(float3(.60,.63,.78),float3(1.067,1.023,.97),
                        .59*saturate(sun+.38)+.41*crest);
                    color=color*glaze+float3(.016,.027,.042);
                    color+=float3(.083,.069,.055)*smoothstep(.764,.82,sun+.16*stroke);
                    float rim=1.-smoothstep(.16,.44,abs(normal.z)+.34*stroke);
                    color=lerp(color,ink,rim*(kind>1.5?.15:.09));
                }
                color+=stroke*lerp(float3(.61,.77,.87),paper,value)+.027*tooth*paper;
                float brightness=dot(color,float3(.22,.68,.10));
                float3 weak=lerp(ink, float3(.937,.911,.85),saturate(brightness));
                float air=(kind>.5 && kind<1.5)?.23:.142;
                color=lerp(color,weak,air);
                color*=lerp(float3(.812,.842,.89),1.,smoothstep(-.1,.98,height));
                [branch] if(kind>4.5)
                    color=MineralWash(color,kind,p,stroke,tooth,sun);
                [branch] if(abs(kind-6.)<.25 || abs(kind-7.)<.25)
                    color=BrokenFaceWash(color,kind,p,normal,stroke,tooth);
                [branch] if(_TempleBase>.5 && height>.51)
                    color=SunInlay(color,i.labels.xy,stroke,tooth);
                float tick=_RhInkClock.x*step(.5,_RhInkClock.y);
                if(tag>.904)
                {
                    float heat=sin(p.z*2.+rice.r*5.-tick*1.61);
                    color=lerp(color,float3(1.,.327,.108),.18);
                    color+=float3(.112,.146,.058)*(.52+.38*heat+.25*tooth);
                }
                else if(tag>.77)
                    color+=float3(.139,.095,.044)*(.68+.27*sin(tick*2.14+p.y*1.6));
                else if(tag>.28 && tag<.5)
                    color+=float3(.066,.102,.132)*smoothstep(.68,.97,sin(p.x+7.*rice.r+tick*.41));
                [branch] if(_PracticeCourt>.5 && joined>.5)
                {
                    float slot=SAMPLE_TEXTURE2D_LOD(_CourtCells,sampler_Openings,cell*_MapSize.xy,0.).g*255.;
                    float crown=saturate(normal.y);
                    float chalk=saturate(dot(color,float3(.23,.69,.08))+.21*stroke);
                    float3 soot=float3(.143,.172,.224);
                    float3 stone=lerp(soot,float3(.494,.577,.602),smoothstep(.16,.79,chalk));
                    float seam=abs(p.y-.62+stroke*.73);
                    float edge=(1.-smoothstep(.017,.067,seam))*(.38+.62*tooth);
                    float lip=smoothstep(.87,1.,crown)*smoothstep(.53,.81,stroke+chalk);
                    color=lerp(stone,color,.14)+lip*float3(.118,.11,.075);
                    color=lerp(color,float3(.865,.602,.317),edge*.78);
                    // Faded lacquer and a narrow brass stitch turn over each stone.
                    if(slot<1.5 && min(cell.x,cell.y)>1. && cell.x<47. && cell.y<31.)
                    {
                        float randomTilt=sin(.61*cell.x+.84*floor(cell.y*.1));
                        float diagonal=(p.x-cell.x)*(.037+.085*randomTilt);
                        float dist=abs(frac(p.z*.1)*10.-5.5+diagonal+.07*stroke);
                        float knot=.953+randomTilt*.185;
                        float strap=1.-smoothstep(.092,.161,abs(dist-knot)+stroke*.2);
                        float thread=1.-smoothstep(.007,.048,abs(dist-knot+.036));
                        float3 red=lerp(float3(.249,.164,.196),float3(.713,.311,.222),chalk);
                        red+=float3(.295,.323,.147)*thread*(.68+.32*tooth);
                        color=lerp(color,red,strap*.85);
                        float cap=1.-smoothstep(.02,.15,abs(dist-1.36));
                        color=lerp(color,color*float3(.53,.662,.755),cap*.82);
                    }
                    if(slot>1.5)
                    {
                        float u=p.x+.29*p.y*(1.-crown);
                        float split=abs(frac(u*3.+stroke*.32)-.5);
                        float sliver=smoothstep(.415,.51,split);
                        float fibre=sin(57.*u+1.85*sin(p.z*2.1+u*11.)+.74*dry.a);
                        float pale=saturate(chalk*.81+stroke+.088*fibre);
                        float3 timber=lerp(float3(.173,.129,.144),float3(.678,.478,.317),pale);
                        float band=abs(frac((p.z-.27)*.5)-.5);
                        float3 brace=lerp(float3(.13,.162,.196),float3(.32,.35,.34),pale);
                        brace+=float3(.284,.169,.047)*(1.-smoothstep(.002,.011,abs(band-.051)));
                        color=lerp(timber*(1.-.38*sliver),brace,1.-smoothstep(.062,.077,band));
                    }
                }
                float3 softened=lerp(ink,paper,.22+.63*dot(color,float3(.22,.68,.1)));
                color=lerp(color,softened,.61*smoothstep(.01,.96,clear)*smoothstep(.2,1.15,height));
                float peak=max(max(color.r,color.g),color.b);
                float bleach=max(0.,peak-.832);
                color*=min(1.,(.832+.151*(1.-exp(-6.3*bleach)))/max(.001,peak));
                // Preserve the emissive river pigment when the fall meets the level map.
                [branch] if (tag<=.974)
                {
                    float3 sn=SculptedNormal(normal);
                    // The picture holds how high the shadow reaches here. Stone above that is in the sun.
                    float hidden=0.;
                    [branch] if(_RhShade.x>.5 && _RhSwitch.y>.5)
                    {
                        float reach=SAMPLE_TEXTURE2D_LOD(_RhShadowMask,sampler_RhShadowMask,
                            tile*_MapSize.xy,0.).g*_RhShade.y;
                        hidden=smoothstep(.04,.30,reach-height+.5*stroke);
                    }
                    float3 day=SculptedDayAt(tile,sn,hidden,.42*saturate(1.-height/.62));
                    color*=day;
                    float3 ld,ls;
                    float gloss=abs(kind-7.)<.25 ? .215 : .059;
                    SculptedLights(float3(tile,height),sn,gloss,.86,ld,ls);
                    color=SculptedApply(color,.76*SculptedDusk(day)*ld,.81*ls);
                }
                // The church's signs and the ember show their paint as light: no beat, and the same with lamps and shadows off.
                [branch] if(tag>.5 && tag<.775)
                    color=lerp(color,i.pigment*(.97+.5*stroke),saturate((tag-.5)*4.));
                color=saturate(color);
                #if !defined(UNITY_COLORSPACE_GAMMA)
                    color=pow(color,2.2);
                #endif
                [branch] if(tag>.974)
                {
                    // Carry the ground painting up each of the three outlets.
                    // The crust opens into liquid as the slope approaches the pool.
                    float2 delta=fwidth(i.model.xz-float2(0.,.6257795/.78)*height);
                    float level=log2(max(.06,max(delta.x,delta.y)*51.2));
                    float pool=smoothstep(.48,5.72,height+.14*(dry.a-.47)+.12*stroke);
                    // Keep the thin overlay and main sheet together. The parent turn
                    // supplies the outlet direction even on rotated and mirrored maps.
                    float3 axis=SculptedNormal(TransformObjectToWorldDir(float3(0.,0.,1.)));
                    // The three authored courses descend along local +Z. A fixed
                    // bearing prevents a new velocity at every faceted normal.
                    // Release into the broad crater's public current near the rim.
                    float course=1.-smoothstep(5.4,6.13,height);
                    float2 fallNormal=axis.xy*course;
                    float3 crust=LavaPigment(i.model.xz,level+.8,pool,max(0.,height),fallNormal.xy);
                    // Retain a faint painted crest in the lake without changing materials.
                    color=crust+pool*pool*color*float3(.026,.009,.004);
                    // Give the last half tile back to the public ground at an irregular edge.
                    // The two hotter layers share one material and a common projected address.
                    float depth=max(0.,height);
                    float lip=smoothstep(.025,.52,depth*(1.+.37*stroke+.18*(dry.a-.45)));
                    clip(lip-.008);
                    return float4(color,lip*fade);
                }
                return float4(color,fade);
            }
            ENDHLSL
        }
    }
}
