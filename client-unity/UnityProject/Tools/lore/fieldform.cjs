// Draws posed field models with a GLSL copy of Enamel.shader, contour included, on a two-colour ground.
const {chromium}=require('playwright'),fs=require('fs');
const page_fn=async(job)=>{
  const un=(s,T)=>{const b=Uint8Array.from(atob(s),c=>c.charCodeAt(0));return new T(b.buffer)};
  const SS=job.ss,W=job.w*SS,H=job.h*SS;
  const cv=window.cv||(window.cv=document.createElement('canvas'));cv.width=W;cv.height=H;
  const g=window.gg||(window.gg=cv.getContext('webgl2',{antialias:false,preserveDrawingBuffer:true,alpha:true,premultipliedAlpha:false}));
  const HEAD=`#version 300 es
  precision highp float;uniform vec4 view;uniform vec2 px;uniform float line;
  vec3 enc(vec3 c){c=clamp(c,0.,1.);return mix(12.92*c,1.055*pow(max(c,vec3(1e-6)),vec3(1./2.4))-.055,step(.0031308,c));}
  float hash(vec2 p){return fract(sin(dot(p,vec2(127.1,311.7)))*43758.5453);}
  float vn(vec2 p){vec2 i=floor(p),f=fract(p);f=f*f*(3.-2.*f);return mix(mix(hash(i),hash(i+vec2(1,0)),f.x),mix(hash(i+vec2(0,1)),hash(i+vec2(1,1)),f.x),f.y);}
  float fbm(vec2 p){return .5*vn(p)+.27*vn(p*2.1+3.)+.15*vn(p*4.3+7.)+.08*vn(p*8.7+1.);}
  `;
  const prog=(k,v,f)=>{window.PP=window.PP||{};if(PP[k])return PP[k];const p=g.createProgram();for(const [t,s] of [[g.VERTEX_SHADER,HEAD+v],[g.FRAGMENT_SHADER,HEAD+f]]){const o=g.createShader(t);g.shaderSource(o,s);g.compileShader(o);if(!g.getShaderParameter(o,g.COMPILE_STATUS))throw Error(k+g.getShaderInfoLog(o));g.attachShader(p,o)}
   ['aP','aN','aS','aL','aC','aM'].forEach((n,i)=>g.bindAttribLocation(p,i,n));g.linkProgram(p);if(!g.getProgramParameter(p,g.LINK_STATUS))throw Error(g.getProgramInfoLog(p));return PP[k]=p};
  const fig=prog('fig',`uniform float rim;in vec3 aP;in vec3 aN;in vec3 aS;in vec3 aL;in vec4 aC;in vec2 aM;out vec3 n,p;out vec4 tint;out vec2 m;
   void main(){float z=aP.z+(rim>.5?.075:0.);gl_Position=vec4((aP.x-view.x)*view.z,(aP.y-view.y)*view.w,z*.12,1.);
   if(rim>.5){vec2 q=aS.xy;float brush=.95+.14*sin(37.*aL.x+21.*aL.y+19.*aL.z);gl_Position.xy+=2.*line*brush*q*inversesqrt(dot(q,q)+.026)*px;}
   n=aN;p=aL;tint=aC;m=aM;}`,
  `uniform float rim;in vec3 n,p;in vec4 tint;in vec2 m;out vec4 o;
   void main(){if(rim>.5){o=vec4(enc(vec3(.019,.014,.044)),1.);return;}
   vec3 N=normalize(n)*(gl_FrontFacing?1.:-1.);vec3 q=p*vec3(31.,39.,29.);
   float bloom=sin(q.z+.52*q.x-.7*q.y+.33*cos(1.7*q.y));float split=sin(1.73*q.x+.75*q.y+1.33*q.z+.65*bloom);float paper=sin(.48*q.x-.89*q.z+1.35*sin(.29*q.x));
   float ink=.066*bloom+.054*split+.05*paper;float d=dot(N,normalize(vec3(-.54,.68,-.58)));float lit=smoothstep(.16,.31,d+ink);
   vec3 wash=mix(vec3(.42,.41,.6),vec3(1.21,1.12,.97),lit);float side=smoothstep(.75,.965,1.-abs(N.z)-ink*.23);
   vec3 c=tint.rgb*(wash+ink)+vec3(.012,.014,.027);c+=smoothstep(.86,.93,d+ink)*vec3(.077,.063,.045);c=mix(c,vec3(.018,.011,.043),side*.42);
   float k=m.y+tint.a*.23;vec3 hi=mix(tint.rgb,vec3(1.,.84,.57),.23);c+=hi*k*(.96+.12*bloom)+vec3(.08,.054,.035)*k;
   c=c/(1.+.24*max(vec3(0.),c-.5));o=vec4(enc(max(vec3(.001),c*m.x)),1.);}`);
  const gp=prog('gr',`out vec2 uv;void main(){vec2 p=vec2(float((gl_VertexID<<1)&2),float(gl_VertexID&2));uv=p;gl_Position=vec4(p*2.-1.,.99,1.);}`,
  `in vec2 uv;out vec4 o;uniform vec3 ga,gb;uniform float flatg;
   void main(){vec2 s=(uv*2.-1.)/view.zw+view.xy;vec2 t=vec2(s.x,s.y/.78);float f=fbm(t*.9+11.),f2=fbm(t*3.1+5.);float k=smoothstep(.40,.60,f+.22*(f2-.5));vec3 c=mix(ga,gb,k*.85+.08);
   c*=1.+.13*(fbm(t*7.)-.5)+.10*(f2-.5);c*=mix(.93,1.,smoothstep(.0,.05,abs(k-.5)));if(flatg>.5)c=ga;o=vec4(enc(c),1.);}`);
  const set=(p)=>{g.useProgram(p);const u=n=>g.getUniformLocation(p,n);g.uniform4f(u('view'),job.cx,job.cy,2*job.scale/job.w,2*job.scale/job.h);g.uniform2f(u('px'),1/job.w,1/job.h);g.uniform1f(u('line'),job.line);return u};
  const bs=['P','N','S','L','C','M'].map((k,i)=>{const b=g.createBuffer();g.bindBuffer(g.ARRAY_BUFFER,b);g.bufferData(g.ARRAY_BUFFER,un(job[k],Float32Array),g.STATIC_DRAW);g.enableVertexAttribArray(i);g.vertexAttribPointer(i,k=='C'?4:k=='M'?2:3,g.FLOAT,false,0,0);return b});
  const ib=g.createBuffer(),T=un(job.T,Uint32Array);g.bindBuffer(g.ELEMENT_ARRAY_BUFFER,ib);g.bufferData(g.ELEMENT_ARRAY_BUFFER,T,g.STATIC_DRAW);
  g.viewport(0,0,W,H);g.disable(g.CULL_FACE);g.enable(g.DEPTH_TEST);g.depthFunc(g.LEQUAL);g.frontFace(g.CW);g.clearColor(0,0,0,0);g.clear(g.COLOR_BUFFER_BIT|g.DEPTH_BUFFER_BIT);
  let u;if(!job.clear){g.depthMask(false);u=set(gp);g.uniform3fv(u('ga'),job.ga);g.uniform3fv(u('gb'),job.gb);g.uniform1f(u('flatg'),job.flat?1:0);g.drawArrays(g.TRIANGLES,0,3);g.depthMask(true);}
  u=set(fig);for(const r of [0,1]){g.uniform1f(u('rim'),r);g.drawElements(g.TRIANGLES,T.length,g.UNSIGNED_INT,0);}
  const e=g.getError();if(e)throw Error('gl '+e);
  const out=document.createElement('canvas');out.width=job.w;out.height=job.h;const c=out.getContext('2d');
  const im=new ImageData(job.w,job.h),px=new Uint8Array(W*H*4);g.readPixels(0,0,W,H,g.RGBA,g.UNSIGNED_BYTE,px);
  const lin=window.LUT||(window.LUT=Float32Array.from({length:256},(_,i)=>{i/=255;return i<=.04045?i/12.92:((i+.055)/1.055)**2.4}));
  for(let y=0;y<job.h;y++)for(let x=0;x<job.w;x++){let r=0,q=0,b=0,a=0;for(let j=0;j<SS;j++)for(let i=0;i<SS;i++){const k=((H-1-(y*SS+j))*W+x*SS+i)*4;if(!px[k+3])continue;a++;r+=lin[px[k]];q+=lin[px[k+1]];b+=lin[px[k+2]]}
   const s=1/Math.max(a,1),E=v=>{v*=s;return 255*(v<=.0031308?12.92*v:1.055*v**(1/2.4)-.055)};const d=(y*job.w+x)*4;im.data[d]=E(r)+.5;im.data[d+1]=E(q)+.5;im.data[d+2]=E(b)+.5;im.data[d+3]=255*a/(SS*SS)}
  c.putImageData(im,0,0);bs.forEach(b=>g.deleteBuffer(b));g.deleteBuffer(ib);
  return out.toDataURL('image/png').split(',')[1];
};
(async()=>{const jobs=JSON.parse(fs.readFileSync(process.argv[2]));const n=Math.min(4,jobs.length);
 const b=await chromium.launch({args:['--use-angle=swiftshader','--enable-unsafe-swiftshader','--ignore-gpu-blocklist']});
 let i=0;await Promise.all([...Array(n)].map(async()=>{const p=await b.newPage();while(i<jobs.length){const j=jobs[i++];const r=await p.evaluate(page_fn,j);fs.writeFileSync(j.out,Buffer.from(r,'base64'));}}));await b.close()})().catch(e=>{console.error(e);process.exit(1)});
