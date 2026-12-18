// A repeatable 2D sheet of paper tooth and directional pigment. Computed locally.
import * as T from 'three'
export function paperTexture(){
  let state=7820613
  const rand=()=>((state=Math.imul(1664525,state)+1013904223>>>0)/4294967296)
  const cells=Float32Array.from({length:256*256},rand)
  const noise=(x,y,sx,sy)=>{
    x*=sx;y*=sy;let a=Math.floor(x),b=Math.floor(y),u=x-a,v=y-b
    u=u*u*(3-2*u);v=v*v*(3-2*v)
    const at=(p,q)=>cells[((p+sx*32)%sx)+256*((q+sy*32)%sy)]
    return (at(a,b)*(1-u)+at(a+1,b)*u)*(1-v)+(at(a,b+1)*(1-u)+at(a+1,b+1)*u)*v
  }
  const n=256,buf=new Uint8Array(n*n*4)
  for(let j=0;j<n;j++)for(let i=0;i<n;i++){
    let x=i/n,y=j/n,k=(j*n+i)*4
    let bend=noise(x,y,4,4)-.5
    let dry=noise(x+.018*bend,y+.017*bend,11,173)
    buf[k]=255*(.57*noise(x,y,8,8)+.24*noise(x,y,16,16)+.13*noise(x,y,32,32)+.06*rand())
    buf[k+1]=255*(.52*noise(x+.06*bend,y+.04*bend,9,19)+.27*noise(x,y,26,53)+.21*dry)
    buf[k+2]=255*(.56*dry+.26*noise(x,y+.032*bend,4,74)+.18*rand())
    buf[k+3]=255*(.65*rand()+.35*noise(x,y,74,103))
  }
  const t=new T.DataTexture(buf,n,n)
  t.wrapS=t.wrapT=T.RepeatWrapping;t.generateMipmaps=true
  t.magFilter=T.LinearFilter;t.minFilter=T.LinearMipmapLinearFilter;t.needsUpdate=true
  return t
}
export const vPaint=`
varying vec3 paper;
varying vec3 normalWS;
varying vec3 world;
varying vec3 eye;
varying vec2 weight;
uniform float time;
uniform float zoomInk;
void main(){
 vec3 p=position;
 float m=uv.x;
 float kind=uv.y;
 if(kind>.05 && kind<.275){
   float gust=sin(time*1.25+position.x*.5+position.z*.31)+.41*sin(position.y*2.75-time*1.86);
   p.x+=m*gust*.142/zoomInk;
   p.z+=m*.092*cos(time*1.69+position.y*2.)/zoomInk;
   p.y+=m*.045*sin(position.x*1.273+time*1.75)/zoomInk;
 }
 if(kind>.80&&kind<.91){
   p.x+=m*.08*sin(time*4.6+position.z)/zoomInk;
   p.y+=m*.1*cos(time*3.11+position.x*1.81)/zoomInk;
 }
 vec4 w=modelMatrix*vec4(p,1.);
 eye=normalize((viewMatrix*w).xyz);
 paper=color.rgb;
 normalWS=normalize(mat3(modelMatrix)*normal);
 world=(modelMatrix*vec4(position,1.)).xyz*zoomInk;
 weight=uv;
 gl_Position=projectionMatrix*viewMatrix*w;
}`
export const fPaint=`
uniform sampler2D fibers;
uniform float time;
uniform float wash;
uniform float fade;
uniform int detail;
uniform vec3 sunTint;
varying vec3 paper;
varying vec3 normalWS;
varying vec3 world;
varying vec3 eye;
varying vec2 weight;
float hash(vec2 v){return fract(52.9821*fract(dot(v,vec2(.06711,.00584))));}
void main(){
 if(fade < .999 && hash(gl_FragCoord.xy)>fade)discard;
 vec3 p=world;
 // Oblique object coordinates keep a stroke continuous at changes of plane.
 vec2 st=vec2(p.x+.53*p.z+p.y*.18,p.z*.75-p.y*.84+.131*p.x);
 vec4 a=texture2D(fibers,st*.065);
 vec4 b=texture2D(fibers,vec2(st.x-st.y*.26,st.y+st.x*.11)*.184+.04*a.xy);
 vec4 c=texture2D(fibers,st*.327+vec2(.1,.65));
 float fleck=b.b*.59+c.a*.41;
 float mottling=.41*(a.r-.5)+.26*(b.g-.5)+.15*(fleck-.5);
 float dry=smoothstep(.626,.697,a.b*.46+b.r*.3+c.b*.24);
 float light=dot(normalWS,vec3(-.53,.78,.291));
 vec3 v=pow(clamp(paper,0.,1.),vec3(1./2.2));
 float value=dot(v,vec3(.245,.635,.12));
 float pale=smoothstep(.33,.97,value);
 float shadow=1.-smoothstep(.11,.62,value);
 float edge=pow(1.-abs(dot(normalize(mat3(viewMatrix)*normalWS),eye)),3.0);
 vec3 col=v;
 // A small granulating blue wash in unlit places. No silhouette line.
 col+=shadow*vec3(.014,.033,.056);
 col+=mix(vec3(.56,.73,.85),vec3(.94,.74,.53),pale)*(mottling*.66);
 col+=vec3(.94,.866,.68)*(.067*dry+.026*smoothstep(.54,.565,a.g));
 col+=vec3(.126,.138,.13)*edge*max(0.,light)*.76;
 col+=.027*(smoothstep(.31,.90,light)-.37)*vec3(1.0,.76,.47);
 col+=.019*sunTint*smoothstep(.52,.91,value);
 // Break the largest flat shapes with a second, wider translucent wash.
 col=mix(col,vec3(.898,.944,.92),.032+.079*smoothstep(.49,.83,a.r)*(1.-pale));
 if(detail==1 || detail==3){
   vec2 w=p.xz*.11;
   float k=detail==1?1.:.18;
   vec4 ripple=texture2D(fibers,w*vec2(.44,.71)+a.xy*.031+vec2(time*.014*k,0.));
   float s=smoothstep(.566,.643,ripple.b*.54+a.g*.36+b.a*.1);
   float band=smoothstep(.66,.97,sin(31.*w.y+7.*ripple.r+time*.75*k));
   col+=vec3(.13,.165,.14)*(s+.36*band)*(.46+.66*ripple.g);
   col=mix(col,vec3(.18,.543,.581),.103*(1.-band)*k);
 }
 if(detail==2 && weight.y>.7){
   vec4 rapids=texture2D(fibers,vec2(p.x*.131,p.z*.043-time*.026)+vec2(a.g*.028,b.b*.014));
   float t=smoothstep(.28,.73,rapids.g);
   col=vec3(1.,.309,.098)*.22+v*.78;
   col+=vec3(.08,.22,.164)*t+vec3(.07,.06,.02)*sin(p.z*2.+a.r*5.-time*1.61);
   col+=vec3(.05,.19,.22)*smoothstep(.63,.72,rapids.b);
 }else if(weight.y>.77){
   col+=.076*vec3(.93,.81,.54)*(.76+.23*sin(time*1.94+world.y*1.6));
 }
 if(detail==4){
   float q=smoothstep(.46,.69,b.g+.26*(a.b-.5));
   col+=.043*vec3(.73,1.,.48)*q+vec3(.026,-.006,-.017)*(1.-q);
 }
 col=mix(v,col,wash);
 col+=.019*(hash(gl_FragCoord.xy)-.5);
 gl_FragColor=vec4(pow(clamp(col,0.,1.),vec3(2.2)),1.);
 #include <colorspace_fragment>
}`
export const ptVert=`
attribute float drift;
attribute float phase;
uniform float time;
uniform float density;
uniform float scale;
uniform float speed;
uniform float range;
uniform float base;
uniform int mode;
varying float alpha;
varying float theta;
void main(){
 float t=fract(phase+time*speed*(drift*.46+.6));
 vec3 p=position;
 float a=time*(.42+drift*.32)+phase*31.;
 p.x+=sin(a)*scale*.67+p.y*.062;
 p.z+=cos(a*.83)*scale*.55;
 p.y=base+t*range;
 if(mode==3)p.x+=scale*1.23*sin(t*5.5+phase*17.);
 theta=a+t*3.15;
 alpha=(.5+drift*.49)*smoothstep(0.,.15,t)*(1.-smoothstep(.82,1.,t));
 gl_Position=projectionMatrix*modelViewMatrix*vec4(p,1.);
 gl_PointSize=max(1.1,density*(.67+drift*.84)*(.64+.36*sin(a)));
}`
export const ptFrag=`
uniform vec3 tint;uniform int mode;varying float alpha;varying float theta;
void main(){
 vec2 a=gl_PointCoord.xy-.5;
 a=mat2(cos(theta),sin(theta),-sin(theta),cos(theta))*a;
 float mask=1.-smoothstep(.12,.47,length(a));
 if(mode==3){
    a.y*=1.64;
    a.y+=a.x*a.x*.18;
    mask=1.-smoothstep(.26,.445,length(a));
 }else if(mode==1){mask=1.-smoothstep(.16,.45,abs(a.y)+abs(a.x)*1.52);}
 gl_FragColor=vec4(tint,alpha*mask);
 #include <colorspace_fragment>
}`

