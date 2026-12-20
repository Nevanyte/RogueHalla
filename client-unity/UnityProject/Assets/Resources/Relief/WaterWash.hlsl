#ifndef RH_RELIEF_WATER
#define RH_RELIEF_WATER
TEXTURE2D(_RhWakeSheet); SAMPLER(sampler_RhWakeSheet);
float4 _RhWakeRect; // origin in tiles, reciprocal width, lifetime envelope

float3 WakeSample(float2 tile, out float front)
{
    float2 uv = (tile - _RhWakeRect.xy) * _RhWakeRect.z;
    float3 wave = 0.;
    front = 0.;
    [branch] if (_RhWakeRect.w > 0. && all(uv >= 0.) && all(uv <= 1.))
    {
        float4 data = SAMPLE_TEXTURE2D_LOD(_RhWakeSheet, sampler_RhWakeSheet, uv, 0.);
        float2 apron = min(uv, 1. - uv);
        float fade = _RhWakeRect.w * smoothstep(0., .063, min(apron.x, apron.y));
        wave = (data.rgb * 255. - 128.) / 127. * fade;
        front = data.a * fade;
    }
    return wave;
}

// Still pigment has broad overlapping washes, without the circular stamps
// painted into the Backwater sheet. Grain and ribbon are already sampled by
// Landscape. No additional texture reads or wet cells are introduced.
// Four neighbouring pools share a smooth boundary in world space.
// Hash small cell coordinates only. No tiled imprint or moving screen grid.
float WaterPaper(float2 p)
{
    float2 i = floor(p), f = frac(p);
    f = f * f * (3. - 2. * f);
    float4 h = frac(dot(i, float2(.1031,.1273)) + float4(0.,.1031,.1273,.2304));
    h *= h + 19.19;
    h = frac(h * h * 3.717);
    return lerp(lerp(h.x,h.y,f.x),lerp(h.z,h.w,f.x),f.y)-.5;
}

float3 MarshBed(float2 tile, float4 grain, float4 ribbon, float2 air, float bog)
{
    float2 p = tile + 1.15 * air;
    float bend = sin(dot(p, float2(.22, -.16))) +
        .46 * cos(dot(p, float2(.12, .31)));
    float tide = sin(dot(p, float2(.12, .29)) + 1.25 * bend);
    float lay = sin(dot(p, float2(.39, 1.16)) + 1.91 * bend + .62 * tide);
    float fray = sin(dot(p, float2(1.29, 2.71)) + 1.4 * lay + .7 * bend);
    // Varied paper relief breaks up the pooled edge. Deep channels have
    // a cooler pigment than the colour left on the silt.
    float fibre = WaterPaper(tile * float2(3.27,5.48) + float2(tide, 1.21 * lay));
    // Short irregular flecks are anchored to the paper. The longer
    // broken rims shift with the pressure in WaterWash.
    float grainTip = WaterPaper(tile * float2(16.7,27.8) + float2(2.3 * fibre, lay));
    float cloud = WaterPaper(p * float2(1.43,1.86) + float2(fray, bend) * .39);
    float tooth = clamp(.46 * (grain.a - .91) + .51 * (ribbon.a - .433), -.115, .115) +
        .63 * cloud + .41 * fibre + .128 * grainTip;
    float drift = clamp(.61 * air.x - .29 * air.y + .45 * cloud, -.8, .8);
    float glaze = saturate(.504 + .237 * bend + .143 * tide + .143 * lay + .37 * tooth + .167 * drift);
    float edge = smoothstep(.27, .81, lay + .32 * fray + .62 * tooth);
    float vein = smoothstep(.62, .77, glaze) - smoothstep(.77, .84, glaze);
    float3 deep = lerp(float3(.004,.042,.093), float3(.002,.030,.066), bog);
    float3 wash = lerp(float3(.014,.193,.249), float3(.009,.207,.222), bog);
    float3 light = lerp(float3(.116,.331,.426), float3(.068,.463,.36), bog);
    float3 col = lerp(deep, wash, smoothstep(.034, .59, glaze));
    col = lerp(col, light, .72 * smoothstep(.51, .93, glaze) + .14 * edge);
    col += lerp(float3(.027,.043,.072), float3(.071,.062,.012), bog) * vein * edge;
    float cut = smoothstep(.57, .83, abs(.81 * fray + .27 * tooth + .19 * tide));
    float split = smoothstep(.10, .65, tooth + .4 * bend + .54 * grainTip);
    col += float3(.072,.087,.039) * cut * split * (.53 + .47 * edge);
    return col * (1. + .164 * tooth + .056 * fray * edge + .157 * grainTip);
}

// Moving pigment follows the public wet field. A quiet bank attenuates
// glints; no new water, shoreline, wake or interaction is created.
float3 WaterWash(float2 tile, float3 bed, float bog,
                 float4 current, float3 wake, float grain, out float2 tilt)
{
    float time = _RhInkClock.x * step(.5, _RhInkClock.y);
    float2 p = tile + wake.xy * .14;
    float s = sin(1.32 * p.x + .61 * p.y - .78 * time);
    float c = cos(-.46 * p.x + 1.73 * p.y - 1.17 * time + .63 * s);
    float2 basin = float2(.24 + .18 * c, .32 + .19 * s);
    float2 speed = lerp(basin, current.xy, smoothstep(.05, .75, current.w));
    // Respect mapped flow at bends instead of rotating it across the bank.
    float bank = smoothstep(.001, .10, current.z) *
        (1. - smoothstep(.12, .48, current.z));
    // The moving wash is sampled in map space, like the current field.
    // Advect a broad, low-contrast wash. Two staggered phases avoid a
    // texture reset. Local pressure still drives the separate slope response.
    float phase = frac(time * .18 + dot(tile, float2(.017, -.024)));
    float phase2 = frac(phase + .5);
    float blend = smoothstep(0., 1., abs(2. * phase - 1.));
    float2 q0 = p - speed * 2.2 * (phase - .5);
    float2 q1 = p - speed * 2.2 * (phase2 - .5);
    float wash0 = sin(dot(q0, float2(.28,.73)) + .8 * sin(dot(q0, float2(.21,-.31))));
    float wash1 = sin(dot(q1, float2(.28,.73)) + .8 * sin(dot(q1, float2(.21,-.31))));
    float toneWash = lerp(wash0, wash1, blend);
    float3 tone = bed * (1. + .080 * toneWash + .039 * s);
    float2 slope = float2(s, c) * .076 + wake.xy;
    float ridge = max(0., dot(slope, float2(-.76, -.65)) + .16 * wake.z);
    float shadow = saturate(dot(slope, float2(.76, .65)) - .21 * wake.z);
    // Two long wave fronts and a shorter ripple break the sky reflection.
    // Use the same local slope for sunlight and lamps as for the moving paint.
    float ribbon = sin(5.4 * p.y + 1.8 * c - .75 * time + 1.91 * s);
    float wind = sin(dot(p, float2(1.32, 14.34)) - time * 2.01 + .9 * c + 1.32 * s);
    float quiet = (1. - .72 * bank) * lerp(1., .74, bog);
    tilt = quiet * (float2(.126*s+.042*ribbon, .154*c+.055*wind) +
        float2(-.012,.062)*ribbon*wind);
    float cut = smoothstep(.45, .97, wind + grain * .57);
    float glint = smoothstep(.81, 1.13, ribbon + grain * 1.02 + .29 * c + .64 * ridge);
    glint *= .16 + .84 * cut;
    float caustic = max(0., .83 * s + .31 * wind - .3 * c);
    caustic *= caustic;
    float3 sky = lerp(float3(.42, .83, .82), float3(.44, .63, .243), bog);
    tone *= 1. - .54 * shadow + .055 * caustic * quiet;
    tone = lerp(tone, tone * float3(.84, .89, .78), .30 * bank);
    tone += sky * (.70 * ridge + .161 * glint * _RhInkClock.z) * quiet;
    return tone;
}
#endif
