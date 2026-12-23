Shader "RogueHalla/Relief/Landscape"
{
    Properties
    {
        [HideInInspector] _PracticeCourt("Practice wash", Float) = 0
        [HideInInspector][NoScaleOffset] _RhLiquidFlow("Room currents", 2D) = "black" {}
        [HideInInspector] _RhLiquidInvSize("Room and crater", Vector) = (0,0,0,0)
        [NoScaleOffset] _Paint("Regional washes", 2DArray) = "" {}
        _RegA("Four regions", 2D) = "black" {}
        _RegB("Sanctuary and arena", 2D) = "black" {}
        _Openings("Breaches", 2D) = "black" {}
        _Contact("Stone and root shadow", 2D) = "black" {}
        _Cell("Room surface", 2D) = "black" {}
        _Reeds("Sedge and water", 2D) = "black" {}
        _TerrainA("Lava ice bog ember", 2D) = "black" {}
        _TerrainB("Light and crevasse", 2D) = "black" {}
        [NoScaleOffset] _Gains("Cell and soft pigment", 2DArray) = "" {}
        [NoScaleOffset] _Drift("Wind and plough", 2D) = "black" {}
        [HideInInspector] _WindWay("Sand and snow wind", Vector) = (0,1,0,1)
        [HideInInspector] _Windy("Loose ground", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Regional paper"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Off ZWrite Off ZTest LEqual Blend One Zero
            HLSLPROGRAM
            #pragma target 3.5
            #pragma require 2darray
            #pragma vertex Vertex
            #pragma fragment Wash
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D_ARRAY(_Paint); SAMPLER(sampler_Paint);
            TEXTURE2D(_RegA); SAMPLER(sampler_RegA);
            TEXTURE2D(_RegB); TEXTURE2D(_Contact); TEXTURE2D(_Openings);
            TEXTURE2D(_Cell); SAMPLER(sampler_Cell);
            TEXTURE2D(_TerrainA); TEXTURE2D(_TerrainB); TEXTURE2D(_Reeds);
            // The Web build stops at 16 textures and this shader uses all of them: share a slice or a channel before adding one.
            TEXTURE2D_ARRAY(_Gains); TEXTURE2D(_Drift);
            TEXTURE2D(_RhShadowMask); SAMPLER(sampler_RhShadowMask);
            float4 _RhInkClock, _RhSwitch;

            CBUFFER_START(UnityPerMaterial)
                float _PracticeCourt, _Windy;
                float4 _WindWay;
                float4 _World, _Arena;
                float4 _RhLiquidInvSize;
            CBUFFER_END
            #include "LiquidPigment.hlsl"
            #include "WaterWash.hlsl"
            #define RH_SCULPT_SWITCH_DECLARED
            #define RH_GROUND_HAS_REGION_WEIGHTS
            #include "SculptedLight.hlsl"
            struct Varying { float4 pos:SV_POSITION; float2 tile:TEXCOORD0; };
            Varying Vertex(float4 p:POSITION, float2 t:TEXCOORD0)
            {
                Varying o;
                o.pos = TransformObjectToHClip(p.xyz);
                o.tile = t;
                return o;
            }

            float4 Ink(float layer, float2 p, float level)
            {
                return SAMPLE_TEXTURE2D_ARRAY_LOD(_Paint, sampler_Paint, p, layer, max(0.,level));
            }

            float2 Turn(float2 p, float2 cs)
            {
                return float2(dot(p,float2(cs.x,-cs.y)),dot(p,cs.yx));
            }

            float4 Layer(float slot,float2 uv,float level,float2 weave)
            {
                float4 left=Ink(slot,uv,level);
                float4 right=Ink(slot,Turn(uv,float2(.758,-.652))*.713+float2(.17,.35),level-.48);
                float blend=smoothstep(-.75,.8,weave.x*.61+weave.y*.49);
                return lerp(left,right,blend);
            }

            float3 Temper(float3 colour, float3 pool, float strength)
            {
                // Leave edge pigment visible but contain paper-white highlights behind the actors.
                float bright = max(colour.r, max(colour.g,colour.b));
                return lerp(pool,colour,strength / (1.+.26*bright));
            }

            // A field of earth and indigo, brushed at two angles on the same
            // paper as the regional grounds. Contact stays at the public wall feet.
            float3 PracticePaper(float2 q, float2 uv, float level, float4 grain, float4 ribbon)
            {
                float2 turn=Turn(q,float2(.93358,-.35837));
                float2 sweep=Turn(q,float2(.8241,.5665));
                float4 fibre=Ink(12.,turn*float2(.126,.176),level+.24);
                float tooth=.14*(grain.r-.77)+.74*(fibre.r-.77);
                float2 pull=float2(ribbon.a-.44,tooth);
                // Use the paper and broad strokes already under the court.
                float cloudy=.511+.36*(ribbon.a-.433)+.081*(fibre.r-.77);
                float4 drag=Ink(3.,sweep*float2(.072,.21)+.057*pull.yx,level+.18);
                float4 edgeInk=Ink(4.,turn*float2(.112,.058)+.03*pull,level-.18);
                float2 margin=min(q,1./_World.xy-q);
                float rim=1.-smoothstep(.82,5.7,min(margin.x,margin.y)+pull.x*1.42);
                float2 local=abs(frac((q-float2(.5,.5))/float2(12.,10.))-.5)*float2(12.,10.);
                float2 delta=max(0.,local-float2(.47,1.44));
                float2 wave=turn.yx+float2(-.49,1.16)*sin(turn.xy*.42+cloudy*.67);
                float wind=abs(wave.x-1.4*sin(turn.x*.27+cloudy*.43)-1.2);
                float gleam=1.-smoothstep(.08,1.39,wind+.64*pull.x+.26*tooth);
                float ink=saturate(.49*cloudy+.47*drag.a+.21*tooth+.16*edgeInk.a);
                float contact=SAMPLE_TEXTURE2D_LOD(_Contact,sampler_RegA,uv+.36*pull*_World.xy,0).r;
                float edge=1.-smoothstep(.05,1.62,length(delta)+pull.x*.48+tooth*.38+(.48-ink)*.81);
                float fade=smoothstep(.4,.67,ink+.14*sin(.32*q.y-.51*q.x));
                float swath=.5+.5*sin(.38*q.y-.21*q.x+.84*cos(.31*q.x)+.41*ink);
                float3 clay=lerp(float3(.294,.234,.194),float3(.391,.329,.24),.55*ink+.45*swath);
                float3 shadow=lerp(float3(.104,.126,.166),float3(.14,.202,.215),fade);
                float wet=saturate(.69*rim+.58*edge+.27*contact+.192*fade+.084*(swath-.5));
                float3 coat=lerp(clay,shadow,wet);
                coat+=float3(.091,.067,.047)*gleam*(.26+.69*fade);
                float split=smoothstep(.48,.63,drag.a+.15*tooth);
                float skipInk=1.-smoothstep(.018,.138,abs(wind-.58+.13*pull.x));
                coat+=float3(.068,.057,.041)*split*skipInk;
                // Ragged curling ends gather by stone. Keep the centre quiet.
                float gap=abs(length(delta)-.93+.36*pull.y+.16*sin(3.5*q.y+2.3*q.x));
                float dry=(1.-smoothstep(.008,.159,gap))*smoothstep(.387,.586,ink+tooth*.29);
                float fan=smoothstep(.32,.66,edge+pull.x*.34+.22*tooth);
                float sand=saturate(.32+drag.a*.23-.25*tooth+.31*edgeInk.r);
                float cloud=smoothstep(.418,.61,sand+.144*sin(sweep.x*.76+ink*1.85)-.057*fade);
                coat=lerp(coat,float3(.067,.156,.184),fan*(.115+.135*cloud));
                coat+=float3(.052,.038,.021)*(cloud-.42)*(1.-.6*wet);
                coat*=1.+clamp(.24*tooth+.089*(drag.a-.51)-.194*dry,-.21,.08);
                return coat;
            }

            // The existing wave normal drives a broad reflection of the same sun
            // used for diffuse lighting. The sun is distant and the camera is
            // orthographic, so the light, view and half vectors are constant.
            float3 WaterSunReflection(float3 n, float4 a, float2 b, float total)
            {
                float3 lightDir=SunWay();
                const float3 viewDir=float3(0.,.6257795,.78);
                float3 halfDir=normalize(lightDir+viewDir);
                // The ground wash filters fine slopes. Recover a little relief
                // for the reflected image, without raising the diffuse colour.
                n=normalize(float3(1.57*n.xy,n.z));
                float nl=dot(n,lightDir);
                float nv=dot(n,viewDir);
                float nh=saturate(dot(n,halfDir));
                // Broad GGX distribution with water's low normal-incidence
                // reflectance. N dot L is already included in the returned term.
                float den=max(.036,1.-.964*nh*nh);
                float response=.0204*.036/(3.141593*den*den);
                response*=2.15/(4.*max(.24,nv));
                response*=smoothstep(0.,.22,nl)*smoothstep(0.,.20,nv);
                float3 sun=(_RhSunCol[1].rgb*a.r+_RhSunCol[2].rgb*a.g+
                    _RhSunCol[3].rgb*a.b+_RhSunCol[4].rgb*a.a+
                    _RhSunCol[5].rgb*b.x+_RhSunCol[6].rgb*b.y)/max(.001,total);
                return min(float3(.075,.075,.075),sun*response);
            }

            // Depth of a lava bed below the ground, in tiles.
            // Deepest bed in tiles. The lava line may move south by at most CARVED*.802, a third of a tile, so a lava tile still shows lava at its middle.
            #define CARVED .41

            float4 Wash(Varying v):SV_Target
            {
                float2 t=v.tile, at=t*_World.xy;
                float2 pixel=fwidth(t);
                float level=log2(max(.06, max(pixel.x,pixel.y)*51.2));
                float4 cell=floor(255.*SAMPLE_TEXTURE2D_LOD(_Cell,sampler_Cell,at,0.)+.5);
                float4 grain=Ink(12.,t*.152,level+.53);
                float2 longAxis=Turn(t,float2(.835,.55));
                float4 ribbon=Ink(3.,longAxis*.055,level-.65);
                float2 outside=max(-t,t-1./_World.xy);
                [branch] if(max(outside.x,outside.y)>0.)
                {
                    float margin=max(outside.x,outside.y);
                    // The outer edge carries paper colour, independent of standing water.
                    float bleed=saturate(.217+.92*(ribbon.a-.43)+.31*(grain.r-.77));
                    float fibre=.511+.33*(ribbon.a-.433)+.049*(grain.r-.77);
                    float soft=margin+.54*(ribbon.a-.43)+.18*sin(.86*t.x+.51*t.y);
                    float3 edgeInk=lerp(float3(.042,.056,.091),float3(.125,.115,.137),.68*bleed+.23*grain.r);
                    float3 outWash=lerp(edgeInk,float3(.022,.025,.05),smoothstep(.2,6.6,soft));
                    float tide=smoothstep(.545,.665,.43*grain.r+.34*fibre+.23*ribbon.a);
                    outWash+=float3(.039,.039,.061)*tide*exp(-.25*margin);
                    return float4(max(.001,outWash*(.85+.28*ribbon.a)*_World.z),1.);
                }
                float2 broken=float2(ribbon.a-.42,grain.a-.87);
                float bristle=(grain.r-.77)*.42;
                float2 shift=broken*.9 + float2(bristle,-bristle)*.38;
                float2 edge=at+shift*_World.xy;
                float4 a=SAMPLE_TEXTURE2D_LOD(_RegA,sampler_RegA,edge,0);
                float4 b=SAMPLE_TEXTURE2D_LOD(_RegB,sampler_RegA,edge,0);
                // Ink can interleave at a regional border. It cannot displace a hazard.
                float4 surface=SAMPLE_TEXTURE2D_LOD(_TerrainA,sampler_RegA,at,0);
                float2 sanct=SAMPLE_TEXTURE2D_LOD(_TerrainB,sampler_RegA,at,0).rg;
                float2 air=float2(sin(t.x*.27-t.y*.13+1.3*sin(t.y*.24)),
                    cos(t.y*.38+t.x*.25+1.6*sin(t.x*.22)));
                float2 base=t+shift*.22+air*.5;
                float2 weave=air+float2(.66*sin(t.x*.54+t.y*.17),.73*cos(longAxis.y*.43))+.23*shift;
                // Keep the paper drift inside a quarter-tile bilinear ramp.
                // Cross the dry-brush grain with a wider warp so the edge
                // does not repeat the square outline of the underlying cells.
                float2 washDrift=.81*shift+.105*weave.yx+float2(-.07,.06)*air;
                float2 bankAt=at+clamp(washDrift,-.181,.181)*_World.xy;
                float4 reeds=SAMPLE_TEXTURE2D_LOD(_Reeds,sampler_RegA,bankAt,0);
                float3 dry=0.;
                float3 wakeSlope=0.;
                float wakeFront=0.;
                float2 waveTilt=0.;
                float wetSurface=0.;
                float clayGloss=0.;
                float total=max(.001,dot(a,float4(1.,1.,1.,1.))+b.r+b.g);
                float3 stone=Ink(10.,t*float2(.2222,.16),level+1.05).rgb;
                // Loose ground (WindGround.cs): slope, what was laid down, what was carried off.
                float4 drift=float4(0.,0.,0.,0.);
                float2 combed=0.;
                [branch] if(_Windy>.5)
                {
                    drift=SAMPLE_TEXTURE2D_LOD(_Drift,sampler_RegA,at+.12*shift*_World.xy,0);
                    drift.xy=(drift.xy*255.-128.)*(.8/127.);
                }

                [branch] if(a.r>.001)
                {
                    float4 p=Layer(0.,Turn(base,float2(.9511,.309))*float2(.1,.0909),level,weave);
                    float3 iron=Temper(p.rgb,float3(.082,.073,.117),.52);
                    iron+=float3(.065,.028,.011)*smoothstep(.48,.79,ribbon.a);
                    iron=lerp(iron,float3(.205,.182,.205)*(.86+.42*ribbon.a+.5*bristle),.80*drift.z);
                    dry+=a.r*iron;
                }
                [branch] if(a.g>.001)
                {
                    float4 p=Ink(2.,t*.25,level+1.32);
                    float3 heath=Layer(3.,Turn(base,float2(.9563,-.2924))*.111,level+.14,weave).rgb;
                    float paving=smoothstep(.41,.62,ribbon.a+.105*bristle+.076*weave.x);
                    if(abs(cell.a-2.)<.5) paving=lerp(.74,1.,paving);
                    float3 dusk=Temper(lerp(heath,p.rgb,paving),float3(.109,.091,.158),.59);
                    dusk=lerp(dusk,dusk*float3(.46,.45,.60)+float3(.008,.003,.012),.85*drift.w);
                    dry+=a.g*dusk;
                }
                [branch] if(a.b>.001)
                {
                    float2 p=Turn(base,float2(.96,.28))*.11765;
                    float3 leaf=Layer(4.,p,level+.2,weave).rgb;
                    float3 marsh=Temper(leaf,float3(.048,.116,.136),.47);
                    marsh=lerp(marsh,float3(.16,.114,.072),saturate(.29-.32*reeds.g+.08*bristle));
                    // Warm, damp silt lies between the sage leaves. The public
                    // grass plane controls the glaze; no new surface is painted.
                    float grassCover=smoothstep(.13,.88,lerp(reeds.g,reeds.a,.78)+.04*bristle);
                    float silt=saturate(.51+1.28*(ribbon.a-.433)+.32*(grain.r-.77)+.12*weave.y);
                    float3 clay=lerp(float3(.052,.063,.075),float3(.157,.099,.058),silt);
                    float flecks=smoothstep(.342,.57,ribbon.a+.067*weave.x+.17*bristle);
                    marsh=lerp(marsh,clay,(.39+.23*flecks)*(1.-grassCover));
                    float3 pond=MarshBed(t,grain,ribbon,air,0.);
                    // Fray only the shallow-water transition. The painted mask
                    // and the centre of each pool stay in their original places.
                    float bank=4.*reeds.r*(1.-reeds.r);
                    float bankBrush=clamp(.62*(ribbon.a-.433)+.22*(grain.r-.77)+.04*air.x,-.10,.10);
                    float innerBank=bank*bankBrush;
                    float poolCover=lerp(reeds.r,reeds.b,.80);
                    float softEdge=4.*reeds.b*(1.-reeds.b);
                    // Bleed only where the exact shallow-water mask is already
                    // transitioning. Leave walls, other regions and hazards fixed.
                    float openBank=saturate(1.-(cell.r+cell.g+abs(cell.b-3.)));
                    // Carry a little colour back into narrow inlets where the
                    // filtered bank meets the dry mask. Use the same brush grain.
                    bankBrush=clamp(bankBrush+.04+.016*weave.y+.22*bristle,-.10,.10);
                    float edgeBias=clamp(.37*(reeds.r-poolCover)+1.*bankBrush,-.128,.128);
                    poolCover+=edgeBias*softEdge*openBank;
                    float flow=smoothstep(.15,.84,poolCover+.067*bristle+innerBank+
                        softEdge*clamp(.10*weave.x+.06*weave.y,-.12,.12));
                    // Darken the porous strip and return a little jade from
                    // the damp earth. No extra surface height or wake samples.
                    float damp=saturate(1.24*reeds.r+.31*softEdge);
                    marsh*=lerp(1.,float3(.62,.81,.91),damp*(1.-.55*grassCover));
                    clayGloss=a.b*(1.-grassCover)*(1.-flow)*smoothstep(.39,.70,silt);
                    [branch] if(flow>.001)
                    {
                        float4 current=LiquidCurrent(t);
                        float wetMask=smoothstep(.012,.091,current.z);
                        [branch] if(wetMask>.001)
                        {
                            float front;
                            float3 wake=WakeSample(t,front);
                            wetSurface=saturate(a.b*flow*wetMask);
                            wakeSlope=wake*wetSurface;
                            wakeFront=front*wetSurface;
                            float3 wave=WaterWash(t,pond,0.,current,wake,bristle,waveTilt);
                            float lift=smoothstep(-.012,.086,.56*waveTilt.x-.75*waveTilt.y+.51*wake.z);
                            float rim=softEdge*(.23+.77*flecks)*lift*_RhInkClock.z;
                            wave+=float3(.057,.164,.125)*rim;
                            waveTilt*=wetSurface;
                            pond=lerp(pond,wave,wetMask);
                        }
                    }
                    float3 shallows=Temper(pond,float3(.032,.161,.194),.64);
                    shallows*=lerp(1.,float3(.84,1.06,.75),.38*bank+.46*softEdge);
                    dry+=a.b*lerp(marsh,shallows,flow);
                }
                [branch] if(a.a>.001)
                {
                    float2 uv=Turn(base,float2(.9877,-.1564))*float2(.08333,.1);
                    float3 snow=Layer(6.,uv,level,weave).rgb;
                    float3 cold=Temper(snow,float3(.457,.592,.688),.49);
                    // Fresh snow lies bright behind the rocks. In front of them the wind has packed a grey crust:
                    // never the blue of real ice, which is slippery.
                    float2 blow=float2(dot(t,_WindWay.zw),dot(t,float2(-_WindWay.w,_WindWay.z)));
                    float streak=Ink(3.,blow*float2(.021,.155)+.03*air,level-1.1).a-.43;
                    float fresh=saturate(drift.z+.9*streak*drift.z), old=saturate(drift.w*(1.1+1.6*streak));
                    cold=lerp(cold,float3(.415,.452,.488)*(.9+.4*ribbon.a+.4*bristle),.72*old);
                    cold=lerp(cold,float3(.735,.835,.925)*(.96+.16*bristle),.86*fresh);
                    combed+=a.a*_WindWay.wz*float2(-1.,1.)*(.55*streak);
                    dry+=a.a*cold;
                }
                [branch] if(b.r>.001)
                {
                    float3 sand=Layer(8.,base*.08333,level-.23,weave).rgb;
                    float3 dune=Temper(sand,float3(.681,.42,.211),.68);
                    // Wind-laid sand is pale and clean; the ground it left behind is dark, hard and red.
                    float2 blown=float2(dot(t,_WindWay.xy),dot(t,float2(-_WindWay.y,_WindWay.x)));
                    dune=lerp(dune,float3(.480,.275,.150)*(.88+.45*ribbon.a+.5*bristle),.72*drift.w*(1.-drift.z));
                    dune=lerp(dune,float3(.800,.555,.315)*(.97+.12*bristle),.60*drift.z);
                    float comb=blown.x*10.6+1.5*sin(blown.y*.83+.7*sin(blown.x*.37))+2.2*air.x+5.*(ribbon.a-.43);
                    float seen=(1.-smoothstep(.10,.26,max(pixel.x,pixel.y)))*(1.-b.a)*b.r;
                    combed+=_WindWay.xy*cos(comb)*(.045+.085*drift.z)*seen;
                    float3 pearl=Ink(6.,base*.066,level-.41).rgb;
                    float3 marble=lerp(float3(.715,.636,.463),float3(.878,.819,.672),.46*pearl.r+.48*pearl.g);
                    marble=lerp(marble,stone,.14);
                    float2 p=t*.5;
                    float2 cut=min(frac(p),1.-frac(p));
                    float joint=smoothstep(.001,.011,min(cut.x,cut.y)+.021*bristle);
                    float rays=saturate(.5+.5*weave.x+.35*(ribbon.a-.4));
                    marble=lerp(marble,marble*float3(.817,.931,1.09),rays*.72);
                    marble*=.94+.06*joint;
                    dry+=b.r*lerp(dune,marble,b.a);
                }
                [branch] if(b.g>.001)
                {
                    float2 p=t-_Arena.xy;
                    float3 dust=Layer(11.,base*.1,level,weave).rgb;
                    float wear=length(p)*4.55+.095*bristle+.12*ribbon.a;
                    float furrow=pow(saturate(.5+.5*cos(wear*6.283185)),4.)*.032;
                    float3 pit=Temper(dust,float3(.711,.508,.312),.52)*(1.-furrow);
                    float lime=smoothstep(_Arena.z-2.7,_Arena.z-.65,max(abs(p.x),abs(p.y))+.29*bristle);
                    dry+=b.g*lerp(pit,Temper(stone,float3(.59,.47,.314),.64),lime);
                }
                [branch] if(_PracticeCourt>.5) dry=PracticePaper(t,at,level,grain,ribbon);
                else if(total < .01 || _World.w<.5)
                    dry=Temper(stone*float3(.58,.6,.68),float3(.183,.164,.179),.61);
                else dry/=total;

                // Slice 0 is read at the middle of its tile, so it keeps hard edges. Slice 1 blends.
                float4 gain=SAMPLE_TEXTURE2D_ARRAY_LOD(_Gains,sampler_RegA,(floor(t)+.5)*_World.xy,0,0.);
                float3 soft=SAMPLE_TEXTURE2D_ARRAY_LOD(_Gains,sampler_RegA,edge,1,0.).rgb;
                float3 tint=lerp(1.,gain.rgb*(255./128.),gain.a*lerp(.26,.78,b.g));
                dry*=min(255./128.,tint*soft*(255./128.));
                dry*=1.+clamp(bristle*.22+(ribbon.a-.43)*.113,-.11,.09);

                float feather=saturate(.52+2.1*bristle+.24*(ribbon.a-.38));
                float2 ripple=shift*.27;
                float3 col=dry;
                // The bed and stones receive shadows. Hot fissures emit some light of their own.
                float3 incandescent=0.;
                float heat=0.;
                float tooth=clamp(.064*bristle+.071*(ribbon.a-.4)+.045*(feather-.5)+.024*air.y,-.066,.066);
                float coast=max(max(max(surface.r,surface.g),max(surface.b,surface.a)),max(sanct.r,sanct.g));
                [branch] if(coast>.016)
                {
                    // Paint across a border with one continuous stroke.
                    float2 margin=at+_World.xy*float2(tooth, .57*tooth+.065*bristle);
                    surface=SAMPLE_TEXTURE2D_LOD(_TerrainA,sampler_RegA,margin,0);
                    sanct=SAMPLE_TEXTURE2D_LOD(_TerrainB,sampler_RegA,margin,0).rg;
                    // The outline is drawn once, in GroundEdges.cs. The middle of a cell always shows its own kind.
                    float4 wA=smoothstep(.12,.68,surface+tooth);
                    float2 wB=smoothstep(.12,.68,sanct+tooth);
                    if(wA.r>.001)
                    {
                        // The flow has cut its bed. Looking north into the trench, the camera sees the far
                        // bank first and the lava lying below it.
                        // The bank stands in broken columns of unequal height, so the lava line steps along it.
                        float post=t.x*1.75+1.15*sin(t.y*.83+t.x*.61)+.8*sin(t.x*1.37)+1.3*ribbon.a;
                        float column=frac(sin(floor(post)*12.9898)*4375.85453);
                        float split=frac(post);
                        float seam=smoothstep(0.,.13,split)*(1.-smoothstep(.86,1.,split));
                        float sink=CARVED*saturate(.42+.72*column+.4*bristle);
                        float deep=SAMPLE_TEXTURE2D_LOD(_TerrainA,sampler_RegA,at-float2(0.,sink*.802)*_World.xy,0).r;
                        float molten=smoothstep(.30,.52,deep+tooth);
                        float3 river=LavaPigment(t-float2(0.,sink*.802),level+.8,0.,0.);
                        // How far down the bank this point is: 0 at the lip, 1 at the lava.
                        float drop=saturate((surface.r-.26)/max(.05,surface.r-deep+.24));
                        float bedding=.5+.5*sin(9.*drop+4.*ribbon.a+7.*bristle+1.3*sin(t.x*1.7));
                        float3 bank=lerp(float3(.098,.074,.088),float3(.036,.024,.036),drop)*(.60+.70*column)*(.82+.24*bedding+.5*bristle)*lerp(.42,1.,seam);
                        bank+=float3(.62,.150,.022)*drop*drop*(.42+.30*ribbon.a)*_RhInkClock.z;
                        river=lerp(bank,river,molten);
                        // A lip of broken crust catches the sun.
                        float lip=smoothstep(.16,.30,surface.r+tooth)*(1.-smoothstep(.32,.46,surface.r+tooth))*smoothstep(.42,.78,column+.5*tooth);
                        col=lerp(col,river,wA.r);
                        col+=float3(.13,.075,.045)*lip*(.2+.8*saturate(feather));
                        incandescent=river;
                        float cover=max(max(wA.a,wA.b),max(wA.g,max(wB.r,wB.g)));
                        heat=saturate(wA.r*(1.-cover))*(.55+.43*smoothstep(.03,.71,river.r))*lerp(.16,1.,molten);
                    }
                    if(wA.a>.001)
                    {
                        float3 ash=Ink(0.,Turn(t,float2(.9511,.309))*.091,level).rgb;
                        // Scorched ground: hottest beside the lava, broken into soot and rust further out.
                        float rust=saturate(.10+.42*smoothstep(.0,.36,surface.r)+.34*surface.a*smoothstep(.36,.56,ribbon.a+.12*bristle)+.27*bristle+.30*(ribbon.a-.42));
                        float3 cinder=lerp(ash*float3(1.13,.65,.51),float3(.278,.054,.023),rust);
                        float ember=pow(feather,6.)*smoothstep(.35,.53,ribbon.a);
                        col=lerp(col,cinder+float3(.37,.079,.01)*ember,wA.a);
                    }
                    if(wA.b>.001)
                    {
                        float3 wet=MarshBed(t,grain,ribbon,air,1.);
                        float4 current=LiquidCurrent(t);
                        float bogFront;
                        float3 wake=WakeSample(t,bogFront);
                        float bloom=smoothstep(.33,.57,surface.b+.044*bristle);
                        // The painted bog includes sage growth. Only its visible
                        // water receives a moving reflection and wake normal.
                        float wetBloom=_PracticeCourt>.5 ? 1. : bloom;
                        wetSurface=lerp(wetSurface,wetBloom,wA.b);
                        wakeSlope=lerp(wakeSlope,wake*wetBloom,wA.b);
                        wakeFront=lerp(wakeFront,bogFront*wetBloom,wA.b);
                        float2 bogTilt;
                        wet.rgb=WaterWash(t,wet.rgb,1.,current,wake,bristle,bogTilt);
                        waveTilt=lerp(waveTilt,bogTilt*wetBloom,wA.b);
                        float3 pool=Temper(wet.rgb,float3(.064,.152,.133),.70);
                        float3 bog=lerp(float3(.227,.294,.053)*(.9+.24*feather),pool*float3(.72,1.,.71),bloom);
                        col=lerp(col,bog,wA.b);
                    }
                    if(wA.g>.001)
                    {
                        float4 ice=Ink(7.,(t+ripple)*.1282,level+.35);
                        float3 blue=Temper(ice.rgb,float3(.046,.29,.537),.78);
                        blue+=float3(.193,.201,.24)*(1.-smoothstep(.34,.64,surface.g+.11*bristle));
                        col=lerp(col,blue,wA.g);
                    }
                    if(wB.r>.001)
                    {
                        float3 blue=Ink(9.,Turn(t+ripple,float2(.9816,-.1908))*.1429,level+.47).rgb;
                        float3 light=lerp(float3(.954,.715,.25)*(.95+.13*feather),Temper(blue,float3(.073,.457,.43),.76),
                            smoothstep(.26,.62,sanct.r+.17*bristle));
                        col=lerp(col,light,wB.r);
                    }
                    if(wB.g>.001)
                    {
                        float3 pit=lerp(float3(.093,.336,.516),float3(.008,.034,.099),
                            smoothstep(.29,.65,sanct.g+.086*bristle));
                        col=lerp(col,pit,wB.g);
                    }
                }
                // A second, narrower sky reflection follows the pressure gradient.
                // Use the same normal later for lamp light. No extra wake texture fetch.
                [branch] if(wetSurface>.001 && _RhWakeRect.w>0.)
                {
                    float face=dot(wakeSlope.xy,float2(-.71,-.704));
                    float shoulder=smoothstep(.054,.36,face+.34*wakeSlope.z);
                    float raised=length(wakeSlope.xy);
                    float foam=smoothstep(.19,.60,raised+.28*wakeSlope.z);
                    float3 sky=lerp(float3(.32,.79,.92),float3(.63,.74,.31),surface.b);
                    col*=1.-.43*smoothstep(.055,.34,-face);
                    col+=sky*(.22*shoulder+.19*foam)*(.84+.3*feather);
                    // Let the pressure front move with the wave.
                    // Catch the near face in broken white and let the trough
                    // carry darker pigment under it. The painted bank, moss
                    // and adjacent hot rock stay outside the response.
                    float tip=clamp(.48+1.15*bristle+.41*(ribbon.a-.43),.1,.93);
                    float relief=saturate(.26+.68*feather+.37*tip);
                    float rise=wakeFront*(.78+.39*tip)+.25*face;
                    float fringe=smoothstep(.112,.28,rise)*(1.-.83*smoothstep(.32,.65,rise));
                    float eddy=smoothstep(.13,.62,wakeFront-.42*wakeSlope.z);
                    float wetInk=saturate(wetSurface)*(1.-saturate(heat))*_RhInkClock.z;
                    float wash=lerp(1.,.58,surface.b);
                    col*=1.-.26*wetInk*eddy;
                    col+=lerp(float3(.45,.86,.96),float3(.58,.73,.30),surface.b)*
                        (fringe*.28+.097*foam)*wetInk*wash*relief;
                }
                // Keep the cool sky in shadow. Nearby lanterns can still pool under a roof.
                float2 ridges=float2(.118*bristle,.08*(ribbon.a-.43));
                float2 capillary=float2(.042*air.x,.038*air.y);
                float loose=(1.-smoothstep(.10,.42,coast))*(1.-step(.5,_PracticeCourt));
                float3 sn=normalize(float3(ridges+wetSurface*capillary+waveTilt+.73*wakeSlope.xy-(drift.xy+combed)*loose,1.));
                // A dry brush edge, not a ruled one.
                float4 cast=SAMPLE_TEXTURE2D_LOD(_RhShadowMask,sampler_RhShadowMask,
                    at+float2(.11*bristle,.09*(ribbon.a-.43))*_World.xy,0)*saturate(_RhSwitch.y);
                float shadow=cast.r;
                float3 day=SculptedDay(a,b.rg,sn,shadow,cast.b*_RhShade.x);
                col*=day;
                float contact=SAMPLE_TEXTURE2D_LOD(_Contact,sampler_RegA,at+.016*bristle*_World.xy,0).r;
                contact*=1.-.88*SAMPLE_TEXTURE2D_LOD(_Openings,sampler_Cell,at,0.).r;
                // The scenery picture already darkens each foot by its own shape.
                contact*=1.-.74*_RhShade.x*saturate(_RhSwitch.y);
                col*=lerp(1.,float3(.55,.57,.69),contact);
                float3 ld,ls;
                float gloss=saturate(.13*surface.g+.48*wetSurface+.058*sanct.r+
                    .18*clayGloss*(1.-coast));
                // Match the slope recovery used by WaterSunReflection.
                // The existing light pass also uses this normal for diffuse.
                float3 lampNormal=sn;
                float lampWet=saturate(wetSurface)*(1.-saturate(heat));
                [branch] if(lampWet>.001 && _RhLG.x>.5 && _PracticeCourt<.5)
                    lampNormal=normalize(float3(sn.xy*lerp(1.,1.57,lampWet),sn.z));
                SculptedLights(float3(t,0.),lampNormal,gloss,1.,ld,ls);
                col=SculptedApply(col,.84*SculptedDusk(day)*ld,.74*ls);
                // Direct sun reflects only on the delivered wet surface.
                // The sun mask, the local contact wash and molten crust occlude it.
                [branch] if(wetSurface>.001 && _PracticeCourt<.5 &&
                    _RhSwitch.x>.5 && _RhInkClock.z>.5)
                    col+=WaterSunReflection(sn,a,b.rg,total)*saturate(wetSurface)*
                        (1.-saturate(shadow))*(1.-saturate(contact))*(1.-saturate(heat));
                col=lerp(col,incandescent,heat);
                return float4(max(.001,col*_World.z),1.);
            }
            ENDHLSL
        }
    }
}
