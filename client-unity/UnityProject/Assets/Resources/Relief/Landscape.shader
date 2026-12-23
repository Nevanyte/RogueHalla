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
        [NoScaleOffset] _Drift("Wind, plough and depth", 2DArray) = "" {}
        [HideInInspector] _WindWay("Sand and snow wind", Vector) = (0,1,0,1)
        [HideInInspector] _Cone("Middle of the volcano", Vector) = (0,0,0,0)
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
            TEXTURE2D_ARRAY(_Gains); TEXTURE2D_ARRAY(_Drift);
            TEXTURE2D(_RhShadowMask); SAMPLER(sampler_RhShadowMask);
            float4 _RhInkClock, _RhSwitch;
            float _RhBrushLines; // 0 below High: the painted brush lines on dry ground, sand and snow
            float _RhGroundSteps; // 0 on Low: flat ground, light only

            CBUFFER_START(UnityPerMaterial)
                float _PracticeCourt, _Windy;
                float4 _WindWay, _Cone;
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

            // The sand and snow sheets carry the height of what is drawn on them in their alpha. The hills under the paint
            // are baked from it (WashHeights.cs repeats this function): drawing and hill share one address. Of two turned
            // copies the higher one wins, so crests meet crests and no ghost of a second hill shows through.
            struct Hill { float2 one, two; float win; };
            Hill DrawnHill(float slot,float2 p,float2 turn,float2 scale)
            {
                Hill o;
                float2 q=p+1.3*float2(sin(p.y*.13+.7*sin(p.x*.071)),sin(p.x*.11+1.9+.6*sin(p.y*.063)));
                o.one=Turn(q,turn)*scale;
                o.two=Turn(o.one,float2(.758,-.652))*.713+float2(.17,.35);
                float lean=.5*sin(p.x*.17+1.3*sin(p.y*.11))+.5*sin(p.y*.19-1.1*sin(p.x*.083)+2.);
                o.win=smoothstep(-.02,.02,Ink(slot,o.two,5.).a-Ink(slot,o.one,5.).a+.30*lean);
                return o;
            }
            float4 HillInk(float slot,Hill o,float level)
            {
                float4 ink=0.;
                [branch] if(o.win<.999) ink+=Ink(slot,o.one,level)*(1.-o.win);
                [branch] if(o.win>.001) ink+=Ink(slot,o.two,level-.48)*o.win;
                return ink;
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

            // Long soft strokes of a wide brush pulled with the wind, and under them a little of the drawing's own line.
            float Pulled(float2 p,float2 wind,float level,float own)
            {
                float2 q=float2(dot(p,wind),dot(p,float2(-wind.y,wind.x)));
                // The brush swings with the gusts, and it lifts: between two pulls the wash stays bare.
                q.y+=1.3*sin(q.x*.19+1.1*sin(q.y*.13))+.35*sin(q.x*.47-q.y*.21);
                float lift=smoothstep(-.35,.75,sin(q.x*.23+1.7*sin(q.y*.29+.6))+.6*sin(q.y*.41-q.x*.09));
                float2 at=q*float2(.019,.082);
                float stroke=Ink(8.,at,level+1.7).g-Ink(8.,at,level+4.2).g;
                return own+lift*clamp(.85*stroke,-.065,.055);
            }

            // Depth of a lava bed below the ground, in tiles.
            // Deepest bed in tiles. The lava line may move south by at most CARVED*.802, a third of a tile, so a lava tile still shows lava at its middle.
            #define CARVED .41
            // Level of standing water below the plane, and how far south a point moves on screen for each tile it lies deeper.
            #define WATERLINE .10
            #define FALL .8023

            float4 Carving(float2 p)
            {
                return SAMPLE_TEXTURE2D_ARRAY_LOD(_Drift,sampler_RegA,p*_World.xy,1,0.);
            }

            float BankIn(float4 g) { return (g.g*255.-127.5)*(3./255.); }

            // The channel wall stands in broken posts: a ledge of its own height and width, then the drop to the melt.
            float DepthOf(float4 g,float2 post)
            {
                float within=BankIn(g);
                float cut=smoothstep(0.,.035,within)*lerp(post.y,CARVED,smoothstep(post.x,post.x+.05,within));
                return max(g.r*.5,cut);
            }

            // Looks down along the camera ray from the plane the game is played on. Ground that touches the plane
            // stops it at once, so feet, walls and every hazard edge stay where they are.
            float LookDown(float2 from,float2 post,float steps)
            {
                float over=DepthOf(Carving(from),post), at=0.;
                [branch] if(over>.002)
                {
                    float pace=.5/steps, near=0., far=.5;
                    [loop] for(int i=1;i<=12;i++)
                    {
                        at=min(.5,i*pace);
                        if(DepthOf(Carving(from-float2(0.,at*FALL)),post)<=at) { far=at; break; }
                        near=at;
                        if(at>=.5) break;
                    }
                    [unroll] for(int j=0;j<4;j++)
                    {
                        at=.5*(near+far);
                        if(DepthOf(Carving(from-float2(0.,at*FALL)),post)<=at) far=at; else near=at;
                    }
                    at=far;
                }
                return at;
            }

            float2 Scatter(float2 p)
            {
                float3 q=frac(p.xyx*float3(.1031,.1030,.0973)); q+=dot(q,q.yzx+33.33);
                return frac((q.xx+q.yz)*q.zy);
            }

            // Cracked slabs. x: tiles to the crack, y: tiles to the middle of the slab, zw: the slab's own chance.
            float4 Slabs(float2 p,out float2 to)
            {
                to=0.;
                float2 c=floor(p); float a=9., b=9.; float2 own=0.;
                for(int j=-1;j<=1;j++) for(int i=-1;i<=1;i++)
                {
                    float2 k=c+float2(i,j), h=Scatter(k), way=k+.12+.76*h-p; float d=length(way);
                    if(d<a) { b=a; a=d; own=h; to=way; } else b=min(b,d);
                }
                return float4(b-a,a,own);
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

            float4 Wash(Varying v):SV_Target
            {
                float2 t=v.tile, at=t*_World.xy;
                float2 pixel=fwidth(t);
                // How far below the plane this point of the ground lies (GroundDepth.cs), and the point the eye meets there.
                float fallen=0.;
                float2 post=0.;
                float4 carved=float4(0.,0.,0.,0.);
                [branch] if(_Windy>.5 && min(at.x,at.y)>0. && max(at.x,at.y)<1.)
                {
                    float along=t.x*2.3+.55*sin(t.x*1.37)+.4*sin(t.x*3.1), split=frac(along), n=floor(along);
                    float2 chance=frac(sin(float2(n,n+.5)*12.9898)*4375.85453);
                    post=float2(.02+.15*chance.x*smoothstep(0.,.10,split)*(1.-smoothstep(.90,1.,split)),CARVED*(.12+.5*chance.y));
                    // Too small to see from far off: the look down fades out and stops.
                    float worth=1.-smoothstep(.05,.09,max(pixel.x,pixel.y));
                    [branch] if(_RhGroundSteps>.5 && worth>.01)
                    {
                        fallen=LookDown(t,post,_RhGroundSteps)*worth;
                        t.y-=fallen*FALL; at=t*_World.xy;
                    }
                    carved=Carving(t);
                    // The fade only shortens the look down. What lies here keeps its real depth, or lava far off turns to rock.
                    fallen=max(fallen,DepthOf(carved,post));
                }
                float bank=_Windy>.5 ? BankIn(carved) : -1.5;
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
                // Brush lines belong to the ground, never to the player: the same place looks the same from everywhere.
                float brushed=_RhBrushLines*(1.-smoothstep(.03,.07,max(pixel.x,pixel.y)));
                float total=max(.001,dot(a,float4(1.,1.,1.,1.))+b.r+b.g);
                // A brush edge on the shade behind a crest; how low the ground lies, 0 on the tops and 1 in the hollows.
                float hill=smoothstep(.10,.86,carved.b*(1.+1.1*bristle)+.12*bristle);
                float low=saturate(carved.r*2.), worked=carved.a;
                float3 stone=Ink(10.,t*float2(.2222,.16),level+1.05).rgb;
                // Loose ground (WindGround.cs): slope, what was laid down, what was carried off.
                float4 drift=float4(0.,0.,0.,0.);
                float2 combed=0.;
                [branch] if(_Windy>.5)
                {
                    drift=SAMPLE_TEXTURE2D_ARRAY_LOD(_Drift,sampler_RegA,at+.05*shift*_World.xy,0,0.);
                    drift.xy=(drift.xy*255.-128.)*(.8/127.);
                }

                [branch] if(a.r>.001)
                {
                    float4 p=Layer(0.,Turn(base,float2(.9511,.309))*float2(.1,.0909),level,weave);
                    p.rgb*=1.+1.1*(p.a-.48);
                    float3 iron=Temper(p.rgb,float3(.082,.073,.117),.52);
                    iron+=float3(.065,.028,.011)*smoothstep(.48,.79,ribbon.a);
                    iron=lerp(iron,float3(.205,.182,.205)*(.86+.42*ribbon.a+.5*bristle),.80*drift.z);
                    // Old flows: pale ash on their backs, soot where the next one hides. Slabs cracked as they cooled;
                    // close to the fronts the skin was dragged into ropes.
                    float2 core;
                    float4 slab=Slabs(t*float2(.62,.74)+.22*air+.34*shift,core);
                    float crack=(1.-smoothstep(.010,.030+.05*slab.w,slab.x+.10*bristle))*smoothstep(.30,.46,ribbon.a+.35*slab.z-.1);
                    float bevel=smoothstep(.02,.20,slab.x);
                    iron*=lerp(1.24,.66,smoothstep(.05,.42,low));
                    iron*=lerp(1.,(.80+.42*slab.z)*lerp(.80,1.06,bevel)*(1.-.62*crack),worked);
                    // Lobes of dragged skin, each bowed the way it ran: down from the cone.
                    float2 run=t-_Cone.xy, lobeTo; float gone=length(run); run/=max(.1,gone);
                    float4 lobe=Slabs(t*.30+.10*air+17.,lobeTo);
                    lobeTo/=.30;
                    float across=dot(lobeTo,float2(-run.y,run.x));
                    float rope=sin(9.5*gone+1.15*across*across+6.*lobe.z+3.5*(ribbon.a-.43)+2.*bristle);
                    float dragged=(1.-.8*worked)*step(.56,lobe.w)*smoothstep(.06,.34,lobe.x)*(1.-smoothstep(.05,.09,max(pixel.x,pixel.y)));
                    iron*=1.+(.20*rope+.05)*dragged;
                    iron*=lerp(1.,float3(.40,.36,.50),hill);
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
                    // Furrows and graves hold the dusk; a trodden lane is worn to pale clay.
                    dusk=lerp(dusk,float3(.225,.176,.196)*(.86+.5*ribbon.a+.6*bristle),.72*worked);
                    dusk*=lerp(1.14,.60,smoothstep(.04,.26,low)*(1.-.75*worked));
                    dusk*=lerp(1.,float3(.44,.44,.62),.85*hill);
                    dry+=a.g*dusk;
                }
                [branch] if(a.b>.001)
                {
                    float2 p=Turn(base,float2(.96,.28))*.11765;
                    float4 leafy=Layer(4.,p,level+.2,weave);
                    float3 leaf=leafy.rgb*(1.+1.2*(leafy.a-.37));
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
                    // Hags of peat: moss on the heads, black wet soil between them.
                    float sunk=smoothstep(.05,.17,low);
                    marsh=lerp(marsh*float3(1.62,1.60,1.02)+float3(.012,.030,.004)*grassCover,lerp(marsh,float3(.085,.070,.046),.40)*(.95+.6*ribbon.a),sunk);
                    marsh*=lerp(1.,float3(.48,.60,.70),hill);
                    clayGloss=a.b*(1.-grassCover)*(1.-flow)*smoothstep(.39,.70,silt);
                    // Water stands only where the floor lies below its level: the rest of a wet strip is bare mud.
                    float stood=smoothstep(-.004,.012,carved.a*.5-WATERLINE+.03*bristle);
                    if(_Windy>.5) { marsh=lerp(marsh,lerp(float3(.070,.052,.032),float3(.150,.112,.064),saturate(.5+1.5*(ribbon.a-.43)+1.2*bristle)),.85*flow*(1.-stood)); flow*=stood; }
                    // The bank of a bog stands up in cushions of moss, so a puddle beside it never runs into it.
                    float cushion=smoothstep(.12,.62,drift.z*(1.+1.3*(ribbon.a-.43))+.35*bristle);
                    if(_Windy>.5) { marsh=lerp(marsh,float3(.225,.315,.085)*(.62+.85*ribbon.a+.9*bristle),.82*cushion); flow*=1.-cushion; }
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
                    // A puddle: the mud shows through a hand of water.
                    float hand=max(0.,carved.a*.5-WATERLINE);
                    float3 mud=lerp(float3(.105,.082,.052),float3(.205,.165,.098),saturate(.5+1.4*(ribbon.a-.43)+1.1*bristle));
                    shallows=lerp(mud*float3(.95,1.02,.92),mud*float3(.34,.62,.60)+.52*shallows,smoothstep(.005,.075,hand));
                    dry+=a.b*lerp(marsh,shallows,flow);
                }
                [branch] if(a.a>.001)
                {
                    Hill lies=DrawnHill(6.,t,float2(.9877,-.1564),float2(.0606,.0728));
                    float4 snow=HillInk(6.,lies,level);
                    float3 cold=Temper(snow.rgb,float3(.457,.592,.688),.49);
                    // Fresh snow lies bright behind the rocks. In front of them the wind has packed a grey crust:
                    // never the blue of real ice, which is slippery.
                    float2 blow=float2(dot(t,_WindWay.zw),dot(t,float2(-_WindWay.w,_WindWay.z)));
                    float streak=Ink(3.,blow*float2(.021,.155)+.03*air,level-1.1).a-.43;
                    float fresh=saturate(drift.z+.9*streak*drift.z), old=saturate(drift.w*(1.1+1.6*streak));
                    cold*=1.+1.5*(snow.a-HillInk(6.,lies,3.4).a)*worked;
                    cold=lerp(cold,float3(.415,.452,.488)*(.9+.4*ribbon.a+.4*bristle),.72*old);
                    cold=lerp(cold,float3(.735,.835,.925)*(.96+.16*bristle),.86*fresh);
                    combed+=a.a*_WindWay.wz*float2(-1.,1.)*(.55*streak);
                    cold=lerp(cold*float3(1.09,1.07,1.03)+float3(.030,.026,.018),cold*float3(.60,.745,.90),smoothstep(.10,.40,low));
                    // Bluffs: the drawn drift breaks off in a blue face on the side away from the sun, under a white lip.
                    float2 sunward=Turn(SunWay().xy*1.25,float2(.9877,-.1564))*float2(.0606,.0728);
                    Hill higher=lies; higher.one+=sunward; higher.two+=Turn(sunward,float2(.758,-.652))*.713;
                    float drop=HillInk(6.,higher,2.1).a-HillInk(6.,lies,2.1).a;
                    float face=max(smoothstep(.10,.50,carved.b+.10*bristle)*(.12+.88*smoothstep(.028,.060,drop)),hill*step(.15,drift.z));
                    cold=lerp(cold,cold*float3(.42,.57,.84),.95*face);
                    cold+=float3(.13,.12,.10)*smoothstep(-.030,-.085,drop)*worked*(1.-face);
                    // Ridges the wind has cut into packed snow, all one way.
                    float cutAt=blow.y*7.2+1.7*sin(blow.x*.9+2.*air.x)+3.*(ribbon.a-.43), nearby=1.-smoothstep(.05,.09,max(pixel.x,pixel.y));
                    float ridge=frac(cutAt*.159), keel=smoothstep(.0,.55,ridge)*(1.-smoothstep(.62,.74,ridge));
                    float packed=worked*nearby*smoothstep(.36,.52,Ink(3.,blow*float2(.045,.30)+.21,level).a);
                    cold*=1.+packed*(.19*keel-.12);
                    [branch] if(brushed>.01)
                        cold*=1.+brushed*(.8+.6*smoothstep(.010,.05,abs(drop)))*Pulled(t,_WindWay.zw,level,clamp(.6*(HillInk(6.,lies,level-.3)-HillInk(6.,lies,level+2.2)).g,-.05,.04));
                    dry+=a.a*cold;
                }
                [branch] if(b.r>.001)
                {
                    Hill lies=DrawnHill(8.,t,float2(1.,0.),float2(.0571,.0571));
                    float4 sand=HillInk(8.,lies,level-.23);
                    float4 wide=HillInk(8.,lies,3.4);
                    // Ripples run one way: where one copy gives way to the other only the hill is left of either.
                    float alone=smoothstep(.55,1.,abs(2.*lies.win-1.));
                    sand=lerp(wide,sand,alone);
                    // The drawing keeps its lines and its grain; its broad light and dark come from the hill below it.
                    float3 drawing=sand.rgb*lerp(float3(1.,1.,1.),float3(.74,.45,.19)/max(.05,HillInk(8.,lies,4.3).rgb),.72);
                    float3 dune=Temper(drawing,float3(.681,.42,.211),.80);
                    float3 plain=float3(.735,.468,.232)*(1.+.30*(ribbon.a-.43)+.30*bristle);
                    dune=lerp(plain,dune,.80*smoothstep(.02,.55,worked));
                    dune=lerp(dune,float3(.480,.275,.150)*(.88+.45*ribbon.a+.5*bristle),.55*drift.w);
                    // Crests pale, hollows burnt orange. The slope that looks away from the sun starts at a crisp crest.
                    dune=lerp(dune,lerp(float3(.930,.690,.395),float3(.560,.290,.130),smoothstep(.04,.42,low)),.62*worked);
                    float2 sunward=SunWay().xy*.0571*1.25;
                    Hill higher=lies; higher.one+=sunward; higher.two+=Turn(sunward,float2(.758,-.652))*.713;
                    float drop=HillInk(8.,higher,2.7).a-HillInk(8.,lies,2.7).a, broadDrop=HillInk(8.,higher,4.3).a-HillInk(8.,lies,4.3).a;
                    // The drawing gives the face its crisp edge; the map says which faces hang on a crest (GroundDepth.Hills).
                    float lee=smoothstep(.10,.55,carved.b+.10*bristle)*saturate(.30+.42*smoothstep(.018,.046,drop)+.28*smoothstep(.045,.10,drop))*smoothstep(.0,.028,broadDrop+.05*bristle);
                    dune=lerp(dune,dune*float3(.52,.38,.36),lee);
                    dune*=1.+1.7*clamp(sand.a-wide.a,-.05,.05)*worked*(1.-.6*lee);
                    // The brush lines of the drawing, over the smooth hill.
                    [branch] if(brushed>.01)
                        dune*=1.+brushed*(.8+.6*smoothstep(.010,.05,abs(drop)))*Pulled(t,_WindWay.xy,level,alone*clamp(.6*(HillInk(8.,lies,level-.3)-HillInk(8.,lies,level+2.2)).g,-.05,.04));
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
                // A dry brush on firm ground; sand and snow have their own strokes, laid by the wind.
                float firm=brushed*(1.-saturate((b.r*(1.-b.a)+a.a)/total))*(1.-step(.5,_PracticeCourt));
                [branch] if(firm>.01)
                {
                    // Only the lower half of the sheet: long dry strokes, no bark and no veins.
                    float2 q=Turn(t+.10*shift,float2(.42,.9075))*float2(.15,.33);
                    q.y=.02+.23*abs(2.*frac(q.y)-1.);
                    float4 nib=Ink(12.,q,level+1.3);
                    float pulled=smoothstep(.38,.56,ribbon.a+.5*(grain.r-.77));
                    dry*=1.+firm*(.13*(nib.r-.77)-.12*smoothstep(.14,.40,.77-nib.r)*pulled);
                }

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
                    // The cut is a hard edge: it stands exactly where the bank breaks from the plane.
                    if(_Windy>.5) wA.r=smoothstep(-.03,.02,bank);
                    float2 wB=smoothstep(.12,.68,sanct+tooth);
                    if(wA.r>.001)
                    {
                        // The flow has cut its bed. Looking north into the trench, the camera sees the far
                        // bank first and the lava lying below it.
                        // The bank stands in broken columns of unequal height, so the lava line steps along it.
                        float column=saturate(post.y/CARVED*1.9), broad=_Windy>.5 ? saturate(bank) : .5;
                        float sink=CARVED*saturate(.42+.72*column+.4*bristle);
                        float drop=_Windy>.5 ? saturate(fallen/CARVED) : 1., molten=smoothstep(.90,.985,drop);
                        float3 river=LavaPigment(t,level+.8,0.,0.);
                        // Plates of crust ride on the melt. Past the edge of a plate the eye looks under it, so the
                        // melt lies a hand deeper. Cold skins cling to the banks; the middle runs open and hot.
                        float middle=smoothstep(.12,.72,broad+.5*bristle);
                        float2 rift=lerp(float2(.30,.80),float2(.045,.21),middle);
                        float open=smoothstep(rift.x,rift.y,river.r);
                        float3 under=LavaPigment(t-float2(0.,.07),level+.8,0.,0.);
                        float side=open*(1.-smoothstep(rift.x,rift.y,under.r));
                        float warm=saturate(.20+.62*middle+.42*river.r+.30*(ribbon.a-.43));
                        float3 melt=lerp(lerp(float3(.52,.030,.006),float3(1.,.215,.014),smoothstep(.10,.55,warm)),float3(1.,.70,.20),smoothstep(.62,1.05,warm));
                        float3 plate=lerp(float3(.030,.020,.028),float3(.115,.036,.026),middle)*(.7+.9*ribbon.a+1.2*bristle);
                        plate+=float3(.34,.045,.006)*smoothstep(rift.x*.25,rift.x,river.r);
                        river=lerp(plate,lerp(melt,melt*float3(.50,.22,.15)*(.45+1.3*ribbon.a+1.1*bristle),side),open);
                        // How far down the bank this point is: 0 at the lip, 1 at the lava.
                        float bedding=.5+.5*sin(26.*drop+4.*ribbon.a+7.*bristle+1.3*sin(t.x*1.7));
                        // Joints between the columns run down the face: some wide apart, some close, some only half way.
                        float shaft=t.x*2.9+1.3*sin(t.x*1.9+t.y)+.75*sin(t.x*4.7+1.)+.4*bristle, own=frac(sin(floor(shaft)*12.71)*917.3);
                        float edgeOf=min(frac(shaft),1.-frac(shaft));
                        float joints=lerp(1.,smoothstep(0.,.05+.10*own,edgeOf),smoothstep(.75*own-.2,.75*own+.15,drop+.3*bristle))*(.80+.28*own);
                        float3 wall=lerp(float3(.088,.060,.072),float3(.030,.016,.022),drop)*(.60+.80*column)*(.78+.34*bedding+.5*bristle)*(.35+.65*joints);
                        wall+=float3(1.05,.235,.022)*drop*(.12+.88*drop)*(.45+.55*joints);
                        river=lerp(wall,river,molten);
                        col=lerp(col,river,wA.r);
                        incandescent=river;
                        float cover=max(max(wA.a,wA.b),max(wA.g,max(wB.r,wB.g)));
                        heat=saturate(wA.r*(1.-cover))*lerp(.40+.4*drop,1.,molten);
                    }
                    if(wA.a>.001)
                    {
                        float3 ash=Ink(0.,Turn(t,float2(.9511,.309))*.091,level).rgb;
                        // Scorched ground: hottest beside the lava, broken into soot and rust further out.
                        float rust=saturate(.10+.42*smoothstep(.0,.36,surface.r)+.34*surface.a*smoothstep(.36,.56,ribbon.a+.12*bristle)+.27*bristle+.30*(ribbon.a-.42));
                        float3 cinder=lerp(ash*float3(1.13,.65,.51),float3(.278,.054,.023),rust);
                        float ember=pow(feather,6.)*smoothstep(.35,.53,ribbon.a);
                        // Cooled crust in slabs, with the last heat in the joints near the melt.
                        float2 core;
                        float4 slab=Slabs(t*1.05+.22*shift,core);
                        float joint=1.-smoothstep(.02,.10,slab.x+.12*bristle);
                        cinder*=(.72+.50*slab.z)*lerp(1.,.45,joint);
                        cinder+=float3(.80,.150,.012)*joint*smoothstep(-.75,-.05,bank)*smoothstep(.25,.7,slab.w+.2*bristle);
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
                        // The water stands at one level over a floor of many: brown mud under a hand of it, then tea,
                        // then black holes. Tussocks and the moss of the rim stand clear of it.
                        // A map without regions is not carved: one shallow sheet of tea.
                        float reach=.07, bed=.07;
                        [branch] if(_Windy>.5)
                        {
                            reach=max(0.,carved.a*.5-WATERLINE);
                            bed=max(0.,Carving(t-float2(0.,.75*FALL*reach)).a*.5-WATERLINE);
                        }
                        float stain=saturate(.5+1.5*(ribbon.a-.43)+1.3*bristle+.24*weave.x);
                        float3 floorMud=lerp(float3(.066,.050,.024),float3(.190,.140,.062),stain);
                        float3 tea=lerp(floorMud*float3(.92,1.16,.74),float3(.016,.150,.118)*(.8+.55*stain),smoothstep(.015,.10,bed));
                        tea=lerp(tea,float3(.003,.022,.034),smoothstep(.12,.25,bed));
                        float3 sheet=tea+pool*lerp(.18,.42,smoothstep(.01,.10,bed))*(1.-.66*smoothstep(.13,.25,bed));
                        // The sky in the black holes.
                        sheet+=float3(.30,.50,.46)*smoothstep(.10,.19,dot(bogTilt,float2(-.62,-.78))+.05*bristle)*smoothstep(.12,.25,bed)*_RhInkClock.z*.75;
                        float dryTop=1.-smoothstep(.0,.018,reach);
                        float3 moss=lerp(float3(.075,.066,.030),float3(.300,.430,.095),smoothstep(.095,.02,fallen))*(.78+.5*feather);
                        float3 bog=lerp(sheet,moss,dryTop);
                        wetSurface*=lerp(1.,1.-dryTop,wA.b); waveTilt*=lerp(1.,1.-dryTop,wA.b);
                        bog*=lerp(1.,float3(.50,.62,.66),.8*hill*dryTop);
                        // The line of the hazard: the bank breaks off, black water right under it. No outline is drawn:
                        // cushions of moss, bare mud and roots change along it, all of them lighter than the water.
                        float verge=surface.b+.25*tooth;
                        bog*=1.-.72*smoothstep(.40,.50,verge)*(1.-smoothstep(.56,.74,verge))*(1.-dryTop);
                        float grown=smoothstep(.15,.65,drift.z+.8*bristle), hang=.11*(grown-.35)+.16*(ribbon.a-.43);
                        float3 soil=lerp(float3(.205,.158,.092),float3(.285,.390,.110),grown)*(.60+.62*feather+.7*bristle);
                        float vein=Ink(3.,Turn(t,float2(.8,.6))*float2(.31,.12),level).a;
                        soil*=1.-.55*(1.-grown)*(1.-smoothstep(.012,.045,abs(vein-.43)));
                        col=lerp(col,bog,smoothstep(.28,.42,verge));
                        col=lerp(col,soil,(.35+.45*grown)*smoothstep(.10,.30,verge+hang)*(1.-smoothstep(.39,.46,verge-.35*hang)));
                    }
                    if(wA.g>.001)
                    {
                        float4 ice=Ink(7.,(t+ripple)*.1282,level+.35);
                        float3 blue=Temper(ice.rgb,float3(.046,.29,.537),.78);
                        blue*=1.+1.3*(ice.a-.52);
                        blue+=float3(.193,.201,.24)*(1.-smoothstep(.34,.64,surface.g+.11*bristle));
                        // The ice lies lower than the snow: a cut face of blue snow above it, its shade along the bank.
                        float under=saturate(carved.r*.5/.13), step1=1.-smoothstep(.55,.95,under);
                        blue=lerp(blue,lerp(float3(.62,.78,.90),float3(.20,.42,.66),smoothstep(.1,.7,under)),step1*.9);
                        col=lerp(col,blue,smoothstep(.30,.50,surface.g+.5*tooth));
                    }
                    if(wB.r>.001)
                    {
                        float3 blue=Ink(9.,Turn(t+ripple,float2(.9816,-.1908))*.1429,level+.47).rgb;
                        // From the shore inward: a dark gold ring (C98A12, linear), a narrow pale gold step, the teal middle.
                        const float3 HEAL_RIM=float3(.5841,.2542,.0060);
                        float inward=sanct.r+tooth;
                        float3 light=lerp(HEAL_RIM*(.92+.15*feather),float3(.954,.715,.25)*(.95+.13*feather),
                            smoothstep(.50,.62,inward));
                        light=lerp(light,Temper(blue,float3(.073,.457,.43),.76),smoothstep(.68,.90,inward+.12*bristle));
                        // The ring is full strength where it is drawn; wB.r alone would fade its outer half.
                        col=lerp(col,light,smoothstep(.13,.31,inward));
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
                float loose=(1.-smoothstep(.10,.42,max(surface.r,max(sanct.r,sanct.g))))*(1.-saturate(wetSurface))*(1.-step(.5,_PracticeCourt));
                float3 sn=normalize(float3(ridges+wetSurface*capillary+waveTilt+.73*wakeSlope.xy-(drift.xy+combed)*loose,1.));
                // A dry brush edge, not a ruled one.
                float4 cast=SAMPLE_TEXTURE2D_LOD(_RhShadowMask,sampler_RhShadowMask,
                    at+float2(.11*bristle,.09*(ribbon.a-.43))*_World.xy,0)*saturate(_RhSwitch.y);
                float shadow=cast.r;
                // The same sun over the edge of the cut: ground lying low is dark where its ray came through the bank.
                [branch] if(fallen>.03 && heat<.5)
                {
                    float3 way=SunWay();
                    float4 up=Carving(t+way.xy/way.z*fallen*1.5);
                    shadow=max(shadow,.85*saturate((fallen-.02-max(up.r*.5,step(0.,BankIn(up))*CARVED))*16.));
                }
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
                // The melt lights its own banks, most of all the edges that look at it.
                [branch] if(bank>-1.45 && bank<.02)
                {
                    float close=saturate(1.+bank*.6667);
                    float facing=saturate((BankIn(Carving(t+float2(0.,-.16)))-bank)*4.)+.55*saturate((BankIn(Carving(t+float2(.12,.0)))-bank)*5.);
                    float breath=.90+.10*sin(_RhInkClock.x*step(.5,_RhInkClock.y)*1.1+t.x*.7);
                    float glow=close*close*close*breath;
                    col+=(col*2.2+float3(.060,.012,.001))*float3(1.,.34,.07)*glow*1.15;
                    col+=float3(.95,.30,.045)*smoothstep(-.115,-.02,bank+.25*tooth)*(.22+.78*saturate(facing))*.75;
                }
                return float4(max(.001,col*_World.z),1.);
            }
            ENDHLSL
        }
    }
}
