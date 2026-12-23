#ifndef ROGUEHALLA_SPLASH_BRISTLE
#define ROGUEHALLA_SPLASH_BRISTLE
float Grain(float2 p)
{
    float3 q=frac(p.xyx*float3(.1031,.1030,.0973));
    q+=dot(q,q.yzx+33.33);
    return frac((q.x+q.y)*q.z);
}
float Cloud(float2 p)
{
    float2 c=floor(p), f=frac(p); f=f*f*(3.-2.*f);
    return lerp(lerp(Grain(c),Grain(c+float2(1,0)),f.x),lerp(Grain(c+float2(0,1)),Grain(c+1.),f.x),f.y);
}
// The marks of many hairs drawn along d: long that way, fine across it.
float Hairs(float2 p, float2 d, float fine)
{
    float s=dot(p,d), u=dot(p,float2(-d.y,d.x));
    return .42*Cloud(float2(s*4.,u*fine))+.33*Cloud(float2(s*7.+9.,u*fine*2.3))+.25*Cloud(float2(s*2.5+3.,u*fine*.27));
}
// A dry brush drawn once across the screen: 1 where the ink still lies.
float Wiped(float2 screen, float amount)
{
    if (amount<=0.) return 1.;
    float2 d=float2(.94,.342);
    float front=amount*1.75-dot(screen,d)*.95-.55*Hairs(screen,d,70.);
    return 1.-smoothstep(-.03,.03,front);
}
#endif
