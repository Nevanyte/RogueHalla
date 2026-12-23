#ifndef ROGUEHALLA_SCULPTED_LIGHT_INCLUDED
#define ROGUEHALLA_SCULPTED_LIGHT_INCLUDED

// Existing atmosphere globals. Positions are tile X, tile Y, height and radius.
float4 _RhMapInfo, _RhLI, _RhLG;
float _RhLampInk;
#ifndef RH_SCULPT_SWITCH_DECLARED
float4 _RhSwitch;
#endif
float4 _RhLP[24], _RhLC[24], _RhSunCol[8], _RhAmbCol[8];
#ifndef RH_GROUND_HAS_REGION_WEIGHTS
TEXTURE2D(_RhRegA); SAMPLER(sampler_RhRegA);
TEXTURE2D(_RhRegB);
#endif
TEXTURE2D(_RhShadowAtlas); SAMPLER(sampler_RhShadowAtlas);

// Two point-sampled RGBA texels hold eight light indices for each 32x32 cell.
TEXTURE2D(_RhSculptGrid); SAMPLER(sampler_RhSculptGrid);
float4 _RhSculptGridInfo; // origin X/Y, inverse cell size, 0 off / 1 sparse / field length

float3 SculptedNormal(float3 worldNormal)
{
    return normalize(float3(worldNormal.x,
        dot(worldNormal, float3(0.,-.78,.6257795)),
        dot(worldNormal, float3(0.,.6257795,.78))));
}

// x = 1 when the shadow picture was drawn from the scenery (P-WORLD-LIGHT-1), y = tallest height it holds.
// Then: red sun shadow on the ground, green height of the shadow, blue sky blocked near a foot.
float4 _RhShade;
// The one sun (WorldSun.cs): direction to it in tiles and height, and the hues of sun and sky where the player stands.
float4 _RhSunWay, _RhSunHue, _RhSkyHue;
float3 SunWay() { return _RhSunWay.w>.5 ? _RhSunWay.xyz : float3(-.5862,-.3954,.7071); }

// Sun and sky on one surface. Open, level ground in the sun keeps its painted colour, so every
// other brightness is a statement about the shape. hidden = sun blocked, closed = sky blocked.
float3 SculptedDay(float4 a, float2 b, float3 n, float hidden, float closed)
{
    // Single initialized result and fixed indices also suit GLES vertex code.
    float3 result=float3(1.,1.,1.);
    [branch] if (_RhSwitch.x >= .5)
    {
        float total=dot(a,float4(1.,1.,1.,1.))+b.x+b.y;
        [branch] if (total >= .01)
        {
            float inv=rcp(max(.01,total));
            float3 sun=(_RhSunCol[1].rgb*a.r+_RhSunCol[2].rgb*a.g+
                _RhSunCol[3].rgb*a.b+_RhSunCol[4].rgb*a.a+
                _RhSunCol[5].rgb*b.x+_RhSunCol[6].rgb*b.y)*inv;
            float3 sky=(_RhAmbCol[1].rgb*a.r+_RhAmbCol[2].rgb*a.g+
                _RhAmbCol[3].rgb*a.b+_RhAmbCol[4].rgb*a.a+
                _RhAmbCol[5].rgb*b.x+_RhAmbCol[6].rgb*b.y)*inv;
            float strength=saturate((_RhAmbCol[1].a*a.r+_RhAmbCol[2].a*a.g+
                _RhAmbCol[3].a*a.b+_RhAmbCol[4].a*a.a+
                _RhAmbCol[5].a*b.x+_RhAmbCol[6].a*b.y)*inv);
            float3 luma=float3(.2126,.7152,.0722);
            float3 warm=clamp(sun/max(.16,dot(sun,luma)),.78,1.22);
            float3 cool=clamp(sky/max(.12,dot(sky,luma)),.78,1.22);
            // One sun lights everything in view. The ground's own region keeps a share of its colour.
            [branch] if (_RhSunWay.w>.5) { warm=lerp(warm,_RhSunHue.rgb,.72); cool=lerp(cool,_RhSkyHue.rgb,.72); }
            else { warm=lerp(1.,warm,.30); cool=lerp(float3(.87,.98,1.17),cool,.40); }
            // Under ash or cloud the sky does most of the work and the shadow is fainter.
            float share=lerp(.38,.54,strength);
            float3 way=SunWay();
            float face=min(1.28,saturate(dot(n,way))/max(.4,way.z));
            float open=.5+.5*n.z;
            float light=share*face*(1.-saturate(hidden));
            // Lit ground throws some warm light back onto the shaded side of a stone.
            float back=share*.34*(1.-open)*(1.-.6*saturate(hidden));
            result=cool*((1.-share)*lerp(.80,1.,open)*(1.-.44*saturate(closed)))+warm*(light+back);
        }
    }
    return result;
}

// Nearby lamps light the painted colour, not the shadow lying on it.
float SculptedDusk(float3 day) { return rcp(clamp(dot(day,float3(.2126,.7152,.0722)),.36,1.)); }

#ifndef RH_GROUND_HAS_REGION_WEIGHTS
float3 SculptedDayAt(float2 pt, float3 n, float hidden, float closed)
{
    float3 result=float3(1.,1.,1.);
    [branch] if (_RhSwitch.x >= .5 && _RhMapInfo.x >= 1. && _RhMapInfo.y >= 1.)
    {
        float2 uv=saturate(pt/_RhMapInfo.xy);
        float4 a=SAMPLE_TEXTURE2D_LOD(_RhRegA,sampler_RhRegA,uv,0.);
        float2 b=SAMPLE_TEXTURE2D_LOD(_RhRegB,sampler_RhRegA,uv,0.).rg;
        result=SculptedDay(a,b,n,hidden,closed);
    }
    return result;
}
#endif

// A fixed shade projects a fixed pattern. Fire intensity already flickers in
// the source field; rotating the shade would move the shadow of a rigid cage.
float LampPattern(float code, float2 ray, float falloff)
{
    float d2=dot(ray,ray);
    float2 unit=ray*rsqrt(max(.0001,d2));
    float crossBar=4.*unit.x*unit.y*(unit.x*unit.x-unit.y*unit.y);
    float grate=smoothstep(.07,.54,abs(crossBar));
    float leaf=sin(4.12*ray.x)*cos(5.3*ray.y);
    float glass=abs(dot(unit,float2(.961,.276)));
    // A broad flame blurs the cage at a distance. Preserve the angular
    // average of the original slats (1.0266) as their contrast falls away.
    float cage=lerp(1.0266,.69+.42*grate,rcp(1.+3.*d2));
    float cover=code<1.5 ? cage :
        code<2.5 ? .92+.18*leaf : .79+.23*smoothstep(.15,.44,glass);
    // The direction at the emitter is undefined. Soften the tiny central core.
    return lerp(1.,cover,falloff*smoothstep(.0064,.1225,d2));
}

// Wall occlusion uses the atlas baked by the existing light planner.

void SculptedLights(float3 p, float3 n, float gloss, float shadowAmount,
                    out float3 diffuse, out float3 spec)
{
    diffuse=0.; spec=0.;
    [branch] if (_RhSculptGridInfo.w < .5 || _RhLI.x < .5) return;
    float2 cell=floor((p.xy-_RhSculptGridInfo.xy)*_RhSculptGridInfo.z);
    [branch] if (min(cell.x,cell.y)<0. || max(cell.x,cell.y)>=32.) return;
    float2 uv=float2((cell.x*2.+.5)/64.,(cell.y+.5)/32.);
    float4 a=SAMPLE_TEXTURE2D_LOD(_RhSculptGrid,sampler_RhSculptGrid,uv,0.);
    float4 b=SAMPLE_TEXTURE2D_LOD(_RhSculptGrid,sampler_RhSculptGrid,uv+float2(1./64.,0.),0.);
    // A field with more contributors than fit in a full cell uses the
    // existing bounded uniforms there. Each lamp is still shaded once.
    bool dense=_RhSculptGridInfo.w>8.5 && b.a>0.;
    int limit=dense ? min(24,(int)_RhSculptGridInfo.w) : 8;
    [loop] for (int j=0;j<limit;j++)
    {
        int i=j;
        [branch] if (!dense)
        {
            float code=j<4 ? a[j&3] : b[j&3];
            i=(int)floor(code*255.+.5)-1;
            if (i<0) break;
        }
        [branch] if (i>=24 || i>=(int)_RhLI.x) continue;
        float4 lp=_RhLP[i], lc=_RhLC[i];
        float2 dv=lp.xy-p.xy;
        // Map X, map Y and height are all measured in tiles. Use one
        // distance for the emitting sphere and the surface normal.
        float3 ray=float3(dv,lp.z-p.z);
        float d2=dot(ray,ray);
        float radial=d2/max(.0001,lp.w*lp.w);
        [branch] if (radial>=1.) continue;
        float edge=1.-radial;
        float att=edge*edge*(1.-.18*radial);
        [branch] if (att<.003) continue;
        float vis=1.;
        float slot=round(frac(lc.a)/.05)-1.;
        [branch] if (_RhLI.z>.5 && shadowAmount>.01 && slot>=0.)
        {
            float2 q=clamp((p.xy-lp.xy)/(lp.w/.78)*.5+.5,.0052,.9948);
            float2 masks=SAMPLE_TEXTURE2D_LOD(_RhShadowAtlas,sampler_RhShadowAtlas,
                float2((slot+q.x)*.2,q.y),0.).rg;
            vis=lerp(1.,masks.r,shadowAmount);
            // The second channel projects the pose onto the ground only.
            // A fighter must not block its own lamp or darken another light.
            if (shadowAmount>.99) vis*=1.-.69*masks.g*_RhLampInk;
        }
        [branch] if (lc.a>=1. && _RhLI.w>.5 && shadowAmount>.01)
            vis*=LampPattern(floor(lc.a),dv,att);
        float3 l=ray*rsqrt(max(.00001,d2));
        float facing=dot(n,l);
        // A small wrap keeps painted planes legible. Back-facing surfaces
        // receive no direct light from this source.
        float wrap=saturate((facing+.08)/1.08);
        float direct=lerp(.74,wrap,_RhLI.y);
        float3 energy=lc.rgb*(att*vis);
        diffuse+=energy*direct;
        [branch] if (gloss>.01 && _RhLG.x>.5)
        {
            float3 halfV=l+float3(0.,.6257795,.78);
            halfV*=rsqrt(max(.00001,dot(halfV,halfV)));
            // Wet pigment reflects a narrower image of the lamp. Dry mineral
            // and cloth spread a weaker, broader lobe. The existing normal,
            // source visibility and colour still own the reflection.
            float wetLobe=smoothstep(.09,.42,gloss);
            float alpha2=lerp(.20,.08,wetLobe);
            float nh=saturate(dot(n,halfV));
            float den=max(.0001,1.-(1.-alpha2)*nh*nh);
            float lobe=alpha2/den;
            lobe*=lobe*lerp(.58,1.,wetLobe);
            float3 viewDir=float3(0.,.6257795,.78);
            float grazing=1.-saturate(dot(viewDir,halfV));
            float g2=grazing*grazing;
            float fresnel=1.+.75*g2*g2*grazing;
            float visible=smoothstep(0.,.18,dot(n,viewDir));
            spec+=energy*lobe*gloss*fresnel*visible*smoothstep(0.,.22,facing);
        }
    }
}

float3 SculptedApply(float3 base, float3 diffuse, float3 spec)
{
    float room=saturate((.98-max(base.r,max(base.g,base.b)))*3.);
    return base + (base+.074)*min(diffuse,float3(1.1,1.1,1.1))*.83*room
        + min(spec,float3(.20,.20,.20))*lerp(.3,1.,room);
}

#endif
