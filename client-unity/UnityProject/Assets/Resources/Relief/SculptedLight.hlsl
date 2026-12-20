#ifndef ROGUEHALLA_SCULPTED_LIGHT_INCLUDED
#define ROGUEHALLA_SCULPTED_LIGHT_INCLUDED

// Existing atmosphere globals. Positions are tile X, tile Y, height and radius.
float4 _RhMapInfo, _RhLI, _RhLG;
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
float4 _RhSculptGridInfo; // origin X/Y, inverse cell size, valid

float3 SculptedNormal(float3 worldNormal)
{
    return normalize(float3(worldNormal.x,
        dot(worldNormal, float3(0.,-.78,.6257795)),
        dot(worldNormal, float3(0.,.6257795,.78))));
}

float3 SculptedSun(float4 a, float2 b, float3 n)
{
    [branch] if (_RhSwitch.x < .5) return 1.;
    float weights[6] = {a.r,a.g,a.b,a.a,b.r,b.g};
    float total=0., strength=0.; float3 sun=0., sky=0.;
    [unroll] for (int k=0;k<6;k++)
    {
        float w=weights[k]; total+=w;
        sun+=_RhSunCol[k+1].rgb*w;
        sky+=_RhAmbCol[k+1].rgb*w;
        strength+=_RhAmbCol[k+1].a*w;
    }
    [branch] if (total < .01) return 1.;
    sun/=total; sky/=total; strength=saturate(strength/total);
    float lum=dot(sun,float3(.2126,.7152,.0722));
    float3 tint=lerp(1.,clamp(sun/max(.16,lum),.78,1.22),.16);
    // Same direction as RegionShadowMap.ShadowPerHeight. A level floor is neutral.
    float slope=dot(n,normalize(float3(-.85,-.577,1.)))-.697;
    float skyLum=dot(sky,float3(.2126,.7152,.0722));
    float3 bounce=lerp(1.,clamp(sky/max(.12,skyLum),.78,1.22),
        .14*(1.-saturate(slope+.697)));
    return tint*bounce*(1.+clamp(slope*.40*strength,-.26,.13));
}

#ifndef RH_GROUND_HAS_REGION_WEIGHTS
float3 SculptedSunAt(float2 pt, float3 n)
{
    [branch] if (_RhSwitch.x < .5 || _RhMapInfo.x < 1. || _RhMapInfo.y < 1.) return 1.;
    float2 uv=saturate(pt/_RhMapInfo.xy);
    float4 a=SAMPLE_TEXTURE2D_LOD(_RhRegA,sampler_RhRegA,uv,0.);
    float2 b=SAMPLE_TEXTURE2D_LOD(_RhRegB,sampler_RhRegA,uv,0.).rg;
    return SculptedSun(a,b,n);
}

#endif

// Attenuate the edges of grated lanterns, leaf dapple and pierced temple shades.
// The rotation follows the same clock as the flame and can be held for reduced motion.
float LampPattern(float code, float2 ray, float falloff)
{
    float2 unit = ray * rsqrt(max(.0001, dot(ray, ray)));
    float t = _RhInkClock.x;
    float crossBar = 4.*unit.x*unit.y*(unit.x*unit.x-unit.y*unit.y);
    float grate = smoothstep(.07,.54,abs(crossBar+.18*sin(.8*t)));
    float leaf = sin(4.12*ray.x+.27*t)*cos(5.3*ray.y-.61*t);
    float glass = abs(dot(unit,float2(.961,.276)));
    float cover = code < 1.5 ? .69+.42*grate : code < 2.5 ? .92+.18*leaf : .79+.23*smoothstep(.15,.44,glass);
    return lerp(1.,cover,falloff);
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
    [loop] for (int j=0;j<8;j++)
    {
        float code=j<4 ? a[j&3] : b[j&3];
        int i=(int)floor(code*255.+.5)-1;
        if (i<0) break;
        [branch] if (i>=24 || i>=(int)_RhLI.x) continue;
        float4 lp=_RhLP[i], lc=_RhLC[i];
        float2 dv=lp.xy-p.xy;
        float dist=length(dv*float2(1.,.78));
        [branch] if (dist>=lp.w) continue;
        float att=saturate((1.-dist/max(.01,lp.w))*1.3);
        att=att*att*(3.-2.*att);
        [branch] if (att<.003) continue;
        float vis=1.;
        float slot=round(frac(lc.a)/.05)-1.;
        [branch] if (_RhLI.z>.5 && shadowAmount>.01 && slot>=0.)
        {
            float2 q=clamp((p.xy-lp.xy)/(lp.w/.78)*.5+.5,.0052,.9948);
            float mask=SAMPLE_TEXTURE2D_LOD(_RhShadowAtlas,sampler_RhShadowAtlas,
                float2((slot+q.x)*.2,q.y),0.).r;
            vis=lerp(1.,mask,shadowAmount);
        }
        [branch] if (lc.a>=1. && _RhLI.w>.5 && shadowAmount>.01)
            vis*=LampPattern(floor(lc.a),dv,att);
        float3 ray=float3(dv,lp.z-p.z);
        float3 l=ray*rsqrt(max(.00001,dot(ray,ray)));
        float wrap=saturate((dot(n,l)+.24)/1.24);
        float direct=lerp(.74,.14+.93*wrap,_RhLI.y);
        float vertical=saturate(1.-abs(ray.z)/max(.9,lp.w*1.6));
        float3 energy=lc.rgb*(att*vis*lerp(.32,1.,vertical));
        diffuse+=energy*direct;
        [branch] if (gloss>.01 && _RhLG.x>.5)
        {
            float3 halfV=l+float3(0.,.6257795,.78);
            halfV*=rsqrt(max(.00001,dot(halfV,halfV)));
            spec+=energy*pow(saturate(dot(n,halfV)),23.)*gloss;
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
