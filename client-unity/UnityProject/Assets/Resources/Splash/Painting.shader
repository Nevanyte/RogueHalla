// Turns the champion's light values (Portrait with _Ink 1) into an ink painting, and paints the wash behind it. Drawn once per pick.
Shader "Hidden/RogueHalla/Splash/Painting"
{
    Properties { _MainTex ("Values", 2D) = "black" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        CGINCLUDE
        #pragma target 3.0
        #include "UnityCG.cginc"
        #include "Bristle.cginc"
        sampler2D _MainTex;
        float4 _MainTex_TexelSize, _Pal[6], _Flow, _Tones, _Form;
        ENDCG
        Pass
        {
            Name "Ink"
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            float4 frag(v2f_img i) : SV_Target
            {
                float aspect=_MainTex_TexelSize.z*_MainTex_TexelSize.y;
                float2 p=i.uv*float2(aspect,1.), d=_Flow.xy, k=float2(1./aspect,1.);
                float hair=Hairs(p,d,62.), clump=Cloud(float2(dot(p,d)*2.2,dot(p,float2(-d.y,d.x))*21.)+5.);
                // A loaded brush does not keep to the line.
                float2 stray=float2(Cloud(p*7.),Cloud(p*7.+40.))-.5;
                stray=stray*.007+d*(hair-.5)*.012;
                float2 at=i.uv+stray*k;
                float4 v=tex2D(_MainTex,at);
                float e=.0045, body=v.a*.4;
                body+=.15*(tex2D(_MainTex,at+float2(e,0)*k).a+tex2D(_MainTex,at-float2(e,0)*k).a+tex2D(_MainTex,at+float2(0,e)).a+tex2D(_MainTex,at-float2(0,e)).a);
                float cover=smoothstep(.40,.60,body+(hair-.5)*.55*(1.-abs(2.*body-1.)));
                // Behind the movement a few tufts of the brush drag on, and dry out hair by hair.
                float2 back=d*k; float across=dot(p,float2(-d.y,d.x)), along=dot(p,d);
                float tuft=Cloud(float2(along*.9+2.,across*8.5)), fine=Cloud(float2(along*1.6,across*150.));
                float run=_Flow.z*smoothstep(.50,.92,tuft)*(.35+.65*fine), trail=0.;
                for (int n=1;n<=48;n++)
                {
                    float f=n/48.;
                    trail=max(trail,tex2D(_MainTex,i.uv+back*f*run).a*(1.-f*(1.05-1.0*fine)));
                }
                float drag=smoothstep(.50,.62,trail)*step(.012,run)*(1.-cover);
                // The painter sees masses, not trimmings: the light is gathered over a small patch before it is cut.
                float3 mass=v.rgb*v.a*.5; float full=v.a*.5;
                for (int m=0;m<10;m++)
                {
                    float s,q; sincos(m*.6283,s,q);
                    float4 w=tex2D(_MainTex,at+k*float2(q,s)*((m&1)==0 ? .011 : .0055));
                    mass+=w.rgb*w.a*.12; full+=w.a*.12;
                }
                mass/=max(.05,full);
                // Three tones, cut hard. The champion's own light and dark decide where the colour goes.
                float light=_Tones.w*mass.r+(1.-_Tones.w)*mass.b+(hair-.5)*.22-.42*v.g*v.a;
                // Small things that matter, eyes above all, keep their own light and dark.
                float3 own=tex2D(_MainTex,i.uv+stray*k*.3).rgb; float detail=clamp(own.b-mass.b,-.35,.35);
                light+=1.2*detail*smoothstep(.05,.13,abs(detail));
                float cut=.012;
                float3 ink=lerp(_Pal[0].rgb,_Pal[1].rgb,smoothstep(_Tones.x-cut,_Tones.x+cut,light));
                ink=lerp(ink,_Pal[2].rgb,smoothstep(_Tones.y-cut,_Tones.y+cut,light));
                ink=lerp(ink,_Pal[3].rgb,smoothstep(_Tones.z-cut,_Tones.z+cut,light));
                ink=lerp(ink,_Pal[4].rgb,smoothstep(.95,.98,own.b));
                float3 left=lerp(_Pal[0].rgb,_Pal[1].rgb,smoothstep(.56,.6,clump));
                float a=max(cover,drag);
                return float4(lerp(left,ink,cover)*a,a);
            }
            ENDCG
        }
        Pass
        {
            Name "Wash"
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            float Bleed(float2 p) { return .5*Cloud(p)+.27*Cloud(p*2.1+7.)+.15*Cloud(p*4.3+3.)+.08*Cloud(p*9.+1.); }
            float4 frag(v2f_img i) : SV_Target
            {
                float2 p=i.uv*2.-1.;
                float2 q=p*_Form.xy; float far=Bleed(q*1.3+_Form.z);
                float2 bend=float2(Bleed(q*1.7+11.+_Form.z),Bleed(q*1.7+31.+_Form.z))-.5;
                float r=length((p+bend*.62)*float2(1.,1.04))+.42*(far-.5);
                float a=smoothstep(.86,.52,r);
                // Pigment gathers where the water stopped, and again where it dried a second time.
                float rim=smoothstep(.13,0.,abs(r-.76))+.6*smoothstep(.06,0.,abs(r-.55-.1*far));
                float heart=smoothstep(.62,.05,length(p-float2(_Form.w,.12))+.5*(far-.5));
                float3 colour=lerp(_Pal[2].rgb,_Pal[3].rgb,smoothstep(.35,.7,far));
                colour=lerp(colour,_Pal[4].rgb,saturate(.25+.95*heart));
                colour=lerp(colour,_Pal[1].rgb,.55*saturate(rim)*(1.-heart));
                float grain=Cloud(p*170.)*.5+Cloud(p*83.)*.5;
                a*=saturate(.50+.36*heart+.24*rim)*(.86+.24*grain);
                return float4(colour*a,a);
            }
            ENDCG
        }
    }
}
