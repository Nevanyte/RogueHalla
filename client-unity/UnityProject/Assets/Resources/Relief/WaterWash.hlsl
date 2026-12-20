#ifndef RH_RELIEF_WATER
#define RH_RELIEF_WATER
TEXTURE2D(_RhWakeSheet); SAMPLER(sampler_RhWakeSheet);
float4 _RhWakeRect; // origin in tiles, reciprocal width, lifetime envelope

float3 WakeSample(float2 tile)
{
    float2 uv = (tile - _RhWakeRect.xy) * _RhWakeRect.z;
    float3 wave = 0.;
    [branch] if (_RhWakeRect.w > 0. && all(uv >= 0.) && all(uv <= 1.))
    {
        float3 data = SAMPLE_TEXTURE2D_LOD(_RhWakeSheet, sampler_RhWakeSheet, uv, 0.).rgb;
        float2 apron = min(uv, 1. - uv);
        wave = (data * 255. - 128.) / 127. * _RhWakeRect.w * smoothstep(0., .063, min(apron.x, apron.y));
    }
    return wave;
}

// Pigment follows the local flow while the large flower and root rings remain anchored.
float3 WaterWash(float2 tile, float2 uv, float level, float3 bed, float bog,
                 float4 current, float3 wake, float grain)
{
    float time = _RhInkClock.x * step(.5, _RhInkClock.y);
    float2 p = tile + wake.xy * .14;
    float s = sin(1.32*p.x + .61*p.y + .78*time);
    float c = cos(-.46*p.x + 1.73*p.y - 1.17*time + .63*s);
    float2 basin = float2(.24 + .18*c,.32 + .19*s);
    float2 speed = lerp(basin, current.xy, smoothstep(.05,.75,current.w));
    speed = float2(.96*speed.x-.28*speed.y,.28*speed.x+.96*speed.y);
    float2 ripple = float2(.0042*c,.003*s) + .026*wake.xy;
    float3 pool = DriftingWash(5.,tile,uv + ripple,speed * lerp(.194,.081,bog),level).rgb;
    float3 tone = lerp(bed,pool,lerp(.58,.36,bog));
    float2 slope = float2(s,c) * .076 + wake.xy;
    float ridge = max(0.,dot(slope,float2(-.76,-.65)) + .16*wake.z);
    float shadow = saturate(dot(slope,float2(.76,.65)) - .21*wake.z);
    float ribbon = sin(5.4*p.y + 1.8*c - .75*time + 1.91*s);
    float glint = smoothstep(1.01,1.32,ribbon + grain*.52 + .23*c + .37*ridge);
    float3 sky = lerp(float3(.42,.83,.82),float3(.46,.54,.158),bog);
    tone *= 1. - .49*shadow;
    tone += sky * (.63*ridge + .073*glint*_RhInkClock.z);
    return tone;
}
#endif
