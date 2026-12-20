#ifndef RH_RELIEF_CURRENTS
#define RH_RELIEF_CURRENTS
// The same projected coordinates and sRGB pigment array are bound to both surfaces.
TEXTURE2D(_RhLiquidFlow); SAMPLER(sampler_RhLiquidFlow);

float4 LiquidCurrent(float2 tile)
{
    float4 result = 0.;
    [branch] if (_RhLiquidInvSize.x > 0.)
    {
        float4 flow = SAMPLE_TEXTURE2D_LOD(_RhLiquidFlow, sampler_RhLiquidFlow, tile * _RhLiquidInvSize.xy, 0.);
        result = float4((255. * flow.rg - 128.) / 127., flow.ba);
    }
    return result;
}

// Two intervals of the same wash overlap. Each restarts at zero weight with
// a zero derivative. Stretch and compression at bends cannot grow over time.
float4 DriftingWash(float layer, float2 tile, float2 uv, float2 velocity, float level)
{
    float seconds = _RhInkClock.x * step(.5, _RhInkClock.y);
    float2 phase = frac(seconds * .157 + dot(tile, float2(.017, -.024)) + float2(0., .5));
    float weight = smoothstep(0., 1., abs(2. * phase.x - 1.));
    float4 first = SAMPLE_TEXTURE2D_ARRAY_LOD(_Paint, sampler_Paint,
        uv - velocity * (phase.x - .5), layer, max(0., level));
    float4 second = SAMPLE_TEXTURE2D_ARRAY_LOD(_Paint, sampler_Paint,
        uv - velocity * (phase.y - .5), layer, max(0., level));
    return lerp(first, second, weight);
}

// Use a single connected bed of basalt from the lake through the three lips
// to the end of the rivers. The moving wash exposes heat between the plates.
float3 LavaPigment(float2 tile, float level, float pool, float descent)
{
    float4 current = LiquidCurrent(tile);
    float seconds = _RhInkClock.x * step(.5, _RhInkClock.y);
    float2 radial = tile - _RhLiquidInvSize.zw;
    float2 axis = radial * rsqrt(1. + dot(radial, radial));
    float2 eddy = float2(-axis.y, axis.x);
    float2 slope = lerp(float2(.02, .71), axis * .55 + eddy * .35, pool);
    float2 speed = lerp(slope, current.xy, smoothstep(.07, .74, current.w));
    // Unroll a little of the steep fall into the texture. This reaches zero at
    // ground level. Both meshes sample the identical stroke at their meeting point.
    float2 run = tile - float2(.19 * axis.x, .46) * descent;
    // The crust is sampled once. Advect the broad wash below it instead of
    // cross-fading two copies of the crack edges. A small extension at the
    // front of the wave tightens into a darker backwash behind it.
    float4 currentInk = DriftingWash(3.,tile,run*.068,speed*.18,level+.96);
    float2 curve = float2(sin(run.y*.74+run.x*.53),cos(run.x*.62-run.y*.44));
    float2 pressure = currentInk.ra - float2(.34,.43);
    float2 drift = speed * sin(1.04*run.y + .43*run.x + curve.x - .77*seconds);
    drift += float2(-speed.y,speed.x) * cos(.68*run.x-1.18*run.y+.59*seconds)*.51;
    float2 uv = run*.163 + curve*.037 + pressure*.024 + drift*.021;
    float4 paint = SAMPLE_TEXTURE2D_ARRAY_LOD(_Paint, sampler_Paint, uv, 1., max(0.,level));
    float2 wash = paint.rg;
    #if !defined(UNITY_COLORSPACE_GAMMA)
        wash = pow(max(.0001, wash), .45455);
    #endif
    float head = sin(.64*run.x+1.57*run.y-.86*seconds+.78*curve.y);
    float surge = currentInk.a + .16*head + .27*pool;
    float hot = smoothstep(.41,.87,surge);
    float fissure = wash.x + .11*pool + .17*(surge-.5);
    float seam = smoothstep(.24,.74,fissure);
    float fire = smoothstep(.62,1.02,fissure);
    float gold = smoothstep(.35,1.1,wash.y+.23*hot);
    float3 coal = lerp(float3(.006,.006,.018),float3(.114,.026,.028),
        saturate(fissure+.29*hot+.08*paint.a));
    float3 dye = lerp(coal,float3(.63,.041,.009),seam);
    dye = lerp(dye,float3(.994,.212,.015),fire);
    dye = lerp(dye,float3(1.,.705,.17),.89*gold);
    float3 body = lerp(dye, paint.rgb*float3(.97,.76,.56),.41);
    body += float3(.053,.012,.006)*pool*(.57+.77*hot);
    return body * (.87+.105*hot+.116*currentInk.a);
}
#endif
