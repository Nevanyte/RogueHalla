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
// a zero derivative. A long carry lets a crack stay visible across a bend.
float4 DriftingWash(float layer, float2 tile, float2 uv, float2 velocity, float level)
{
    float motion = step(.5, _RhInkClock.y);
    float seconds = _RhInkClock.x * motion;
    // Extend both the travel time and distance by the same factor.
    float interval = lerp(1., 1.58, motion);
    float2 phase = frac(seconds * (.314 / interval) + dot(tile, float2(.017, -.024)) + float2(0., .5));
    float weight = smoothstep(0., 1., abs(2. * phase.x - 1.));
    float2 travel = (phase - .5) * interval;
    float4 first = SAMPLE_TEXTURE2D_ARRAY_LOD(_Paint, sampler_Paint,
        uv - velocity * travel.x, layer, max(0., level));
    float4 second = SAMPLE_TEXTURE2D_ARRAY_LOD(_Paint, sampler_Paint,
        uv - velocity * travel.y, layer, max(0., level));
    return lerp(first, second, weight);
}

// The map-space projection is shared by the level river and elevated outlets.
// On a sloping relief face the projected outward normal points downhill.
// Blend into the public flow field at grade; never infer new wet cells.
float3 LavaPigment(float2 tile, float level, float pool, float descent, float2 downhill)
{
    // The thin painted overlay, caldera, and rock lips share a projected address.
    // For points at one camera pixel this exactly cancels the vertical offset.
    float2 run = tile - float2(0., .6257795 / .78) * descent;
    // At the lip, follow the receiving floor's projected current. Blend back
    // to the physical course only once the raised sheet is clear of the floor.
    float2 flowAt = lerp(run, tile, smoothstep(.42, 1.60, descent));
    float4 current = LiquidCurrent(flowAt);
    float motion = step(.5, _RhInkClock.y);
    float seconds = _RhInkClock.x * motion;
    float2 radial = run - _RhLiquidInvSize.zw;
    float2 axis = radial * rsqrt(1. + dot(radial, radial));
    float2 eddy = float2(-axis.y, axis.x);
    float2 fallback = axis * .66 + eddy * (.16 * pool);
    float2 floorFlow = lerp(fallback, current.xy, smoothstep(.07, .74, current.w));
    // The translucent toe lies over the floor. Let the same plates pass
    // through it, then turn into the fall over the next tile of relief.
    float grade = smoothstep(.58, 1.60, descent);
    float fall = smoothstep(.10, .66, length(downhill)) * grade;
    float2 down = downhill * rsqrt(max(.0001, dot(downhill, downhill)));
    // Remove an uphill component before turning toward the steep face.
    float sloped = smoothstep(.02, .12, length(downhill)) * grade;
    floorFlow -= down * min(0., dot(floorFlow, down)) * sloped;
    float2 speed = lerp(floorFlow, down * .96, fall);
    // One continuous coordinate field crosses the floor/rock join. Height
    // stretches the brush on steep faces without normal-dependent UV seams.
    float2 bend = float2(sin(.34 * run.x + .47 * run.y),
                         cos(.38 * run.x - .29 * run.y));
    // Tiny colour crests run away from the vent along all three arms,
    // including rotated and mirrored channels. Leave the calm plate intact.
    float outward = motion * step(0., _RhLiquidInvSize.z);
    float reach = dot(axis, radial);
    float roll = sin(lerp(run.y, reach, outward) * 1.91 - seconds * .78 + .88 * bend.x);
    float drift = cos(lerp(run.x, reach, outward) * 2.26 + 1.27 * roll - seconds * .92);
    float2 uv = run * .132 + bend * lerp(.024, .017, motion)
                + float2(roll, drift) * lerp(.0095, .005, motion);

    // Advect the actual fissure pigment. The broad stationary bed supplies
    // weight, while the two overlapping phases move cracks without a reset.
    float4 crust = DriftingWash(1., run, uv, speed * .1815, max(0., level + .24));
    float4 bed = SAMPLE_TEXTURE2D_ARRAY_LOD(_Paint, sampler_Paint,
        run * .054 + bend * .018, 3., max(0., level + .65));
    float2 wash = crust.rg;
    #if !defined(UNITY_COLORSPACE_GAMMA)
        wash = pow(max(.0001, wash), .45455);
    #endif
    float head = (.69 * roll + .31 * drift) * lerp(1., .76, motion);
    float fissure = wash.x + .050 * head + .12 * (bed.a - .45) + .028 * pool;
    float smoulder = smoothstep(.26, .72, fissure);
    float seam = smoothstep(.53, .89, fissure);
    float gold = smoothstep(.62, .92, wash.y + .082 * head + .071 * pool);
    // Blue-black plate interiors and red, pigment-rich edges. A few tiny
    // hot spots run with the flow, leaving quiet areas between them.
    float3 coal = lerp(float3(.011, .008, .021), float3(.092, .022, .028),
        saturate(.61 * bed.r + .29 * pool + .17 * head));
    float3 dye = lerp(coal, float3(.36, .019, .008), smoulder * .79);
    dye = lerp(dye, float3(.965, .13, .012), seam);
    dye = lerp(dye, float3(1., .71, .14), gold * .92);
    float body = smoothstep(.32, .99, wash.x + .034 * drift);
    float streak = smoothstep(.49, .85, bed.r + .13 * roll + .042 * drift);
    dye += float3(.16, .043, .003) * streak * body;
    return dye * (.93 + .12 * bed.r + .021 * head);
}

// Level ground has no relief normal or height.
float3 LavaPigment(float2 tile, float level, float pool, float descent)
{
    return LavaPigment(tile, level, pool, descent, float2(0., 0.));
}
#endif
