// Draws posed figures with a GLSL copy of Figure.shader (field-figure path) on a two-colour ground.
const {chromium}=require('playwright'),fs=require('fs');
const page_fn=async(job)=>{
  const un=(s,T)=>{const b=Uint8Array.from(atob(s),c=>c.charCodeAt(0));return new T(b.buffer)};
  const SS=job.ss||3,W=job.w*SS,H=job.h*SS;
  const cv=window.cv||(window.cv=document.createElement('canvas'));cv.width=W;cv.height=H;
  const g=window.gg||(window.gg=cv.getContext('webgl2',{antialias:false,preserveDrawingBuffer:true,alpha:false}));
  const COMMON=`#version 300 es
  precision highp float;precision highp int;
  uniform vec3 sunHue,skyHue,sunWay;uniform float strength;uniform vec4 view;uniform vec2 head;uniform vec2 pit;uniform vec3 mid;
  float sat(float x){return clamp(x,0.,1.);}
  vec3 enc(vec3 c){c=clamp(c,0.,1.);return mix(12.92*c,1.055*pow(max(c,vec3(1e-6)),vec3(1./2.4))-.055,step(.0031308,c));}
  vec3 day(vec3 n,float hidden,float closed){vec3 warm=mix(vec3(1.),sunHue,.72),cool=mix(vec3(1.),skyHue,.72);
   float share=mix(.38,.54,strength);float face=min(1.28,sat(dot(n,sunWay))/max(.4,sunWay.z));float open=.5+.5*n.z;
   float light=share*face*(1.-hidden);float back=share*.34*(1.-open)*(1.-.6*hidden);
   return cool*((1.-share)*mix(.80,1.,open)*(1.-.44*closed))+warm*(light+back);}
  float hash(vec2 p){return fract(sin(dot(p,vec2(127.1,311.7)))*43758.5453);}
  float vn(vec2 p){vec2 i=floor(p),f=fract(p);f=f*f*(3.-2.*f);return mix(mix(hash(i),hash(i+vec2(1,0)),f.x),mix(hash(i+vec2(0,1)),hash(i+vec2(1,1)),f.x),f.y);}
  float fbm(vec2 p){return .5*vn(p)+.27*vn(p*2.1+3.)+.15*vn(p*4.3+7.)+.08*vn(p*8.7+1.);}
  `;
  const XF=`vec3 turn(vec3 p){return vec3(p.x*head.x+p.z*head.y,p.y,-p.x*head.y+p.z*head.x);}
  vec3 tip(vec3 p){return vec3(p.x,p.y*pit.x+p.z*pit.y,-p.y*pit.y+p.z*pit.x);}`;
  const prog=(k,v,f)=>{window.PP=window.PP||{};if(PP[k])return PP[k];const p=g.createProgram();for(const [t,s] of [[g.VERTEX_SHADER,v],[g.FRAGMENT_SHADER,f]]){const o=g.createShader(t);g.shaderSource(o,s);g.compileShader(o);if(!g.getShaderParameter(o,g.COMPILE_STATUS))throw Error(k+g.getShaderInfoLog(o));g.attachShader(p,o)}
   ['aP','aN','aC','aG'].forEach((n,i)=>g.bindAttribLocation(p,i,n));g.linkProgram(p);if(!g.getProgramParameter(p,g.LINK_STATUS))throw Error(g.getProgramInfoLog(p));return PP[k]=p};
  const fig=prog('fig',COMMON+XF+`in vec3 aP;in vec3 aN;in vec3 aC;in vec3 aG;out vec3 n,col,glow,ink;
   void main(){vec3 w=tip(turn(aP));n=tip(turn(aN));col=aC;glow=aG;ink=aP*vec3(52.,35.,58.);
   gl_Position=vec4((w.x-view.x)*view.z,(w.y-view.y)*view.w,w.z*.12,1.);}`,
  COMMON+`in vec3 n,col,glow,ink;out vec4 o;
   void main(){vec3 N=normalize(n)*(gl_FrontFacing?1.:-1.);vec3 p=ink;
   float wide=sin(.31*p.y+.34*p.x+sin(.21*p.z));float fleck=sin(p.x+.23*p.z+wide)*cos(.49*p.y-.19*p.x);float nib=sin(2.04*p.x+1.77*p.z+.85*wide);
   float wash=.065*wide+.054*fleck+.018*nib;float lum=dot(col,vec3(.2126,.7152,.0722));
   float light=dot(N,normalize(vec3(-.48,.71,-.56)))+wash;float strip=smoothstep(.19,.245,light);
   vec3 shadow=vec3(.35,.37,.57);vec3 tone=mix(shadow,vec3(1.1,1.045,1.015),.62*strip+.38*sat(light+.18));
   tone+=vec3(.14,.13,.085)*smoothstep(.78,.82,light);vec3 c=col*tone*(1.+wash);
   c+=vec3(1.,.88,.65)*pow(sat(dot(N,normalize(vec3(-.31,.48,-.84)))),15.)*.12*.62;
   float rim=1.-smoothstep(.105,.58,abs(N.z)+.05*wide+.055*fleck);vec3 dry=vec3(.014,.009,.025);
   float body=sat(.36+.46*smoothstep(.15,.55,lum));c=mix(c,dry,rim*body);c+=vec3(.7,.83,1.)*sat(N.y-.57)*.085;
   c+=glow*(1.22+.16*wide+.081*fleck);
   vec3 m=vec3(N.xy,-N.z);vec3 sn=normalize(vec3(m.x,dot(m,vec3(0.,-.78,.6257795)),dot(m,vec3(0.,.6257795,.78))));
   c*=mix(vec3(1.),day(sn,0.,0.),.49);o=vec4(enc(c),1.);}`);
  const shp=prog('sh',COMMON+XF+`in vec3 aP;void main(){vec3 q=turn(aP);q.xz+=vec2(-sunWay.x/sunWay.z,sunWay.y/sunWay.z)*max(q.y,0.);q.y=0.;vec3 w=tip(q);gl_Position=vec4((w.x-view.x)*view.z,(w.y-view.y)*view.w,0.,1.);}`,COMMON+`out vec4 o;void main(){o=vec4(1.);}`);
  const gp=prog('gr',COMMON+`out vec2 uv;void main(){vec2 p=vec2(float((gl_VertexID<<1)&2),float(gl_VertexID&2));uv=p;gl_Position=vec4(p*2.-1.,.99,1.);}`,
  COMMON+`in vec2 uv;out vec4 o;uniform sampler2D sh;uniform vec3 ga,gb;uniform float px;uniform float flatg;
   void main(){vec2 s=(uv*2.-1.)/view.zw+view.xy;vec2 t=vec2(s.x,s.y/max(.05,pit.y));
   float f=fbm(t*.9+11.),f2=fbm(t*3.1+5.);float k=smoothstep(.40,.60,f+.22*(f2-.5));vec3 c=mix(ga,gb,k*.85+.08);
   c*=1.+.13*(fbm(t*7.)-.5)+.10*(f2-.5);float edge=smoothstep(.0,.05,abs(k-.5));c*=mix(.93,1.,edge);
   float a=0.;for(int i=-3;i<=3;i++)for(int j=-3;j<=3;j++)a+=texture(sh,uv+vec2(i,j)*px).r;a/=49.;
   c*=mix(vec3(1.),vec3(.50,.52,.66),a);if(flatg>.5)c=ga;o=vec4(enc(c),1.);}`);
  const set=(p)=>{g.useProgram(p);const u=(n)=>g.getUniformLocation(p,n);const h=job.yaw*Math.PI/180,q=job.pitch*Math.PI/180;
   g.uniform2f(u('head'),Math.cos(h),Math.sin(h));g.uniform2f(u('pit'),Math.cos(q),Math.sin(q));
   g.uniform4f(u('view'),job.cx,job.cy,2*job.scale/job.w,2*job.scale/job.h);g.uniform3fv(u('sunHue'),job.sun);g.uniform3fv(u('skyHue'),job.sky);g.uniform3fv(u('sunWay'),job.way);g.uniform1f(u('strength'),job.strength);return u};
  const buf=(i,a,n,t,nm)=>{const b=g.createBuffer();g.bindBuffer(g.ARRAY_BUFFER,b);g.bufferData(g.ARRAY_BUFFER,a,g.STATIC_DRAW);g.enableVertexAttribArray(i);g.vertexAttribPointer(i,n,t,nm,0,0);return b};
  const bs=[buf(0,un(job.P,Float32Array),3,g.FLOAT,false),buf(1,un(job.N,Float32Array),3,g.FLOAT,false),buf(2,un(job.C,Float32Array),3,g.FLOAT,false),buf(3,un(job.G,Float32Array),3,g.FLOAT,false)];
  const ib=g.createBuffer(),T=un(job.T,Uint32Array);g.bindBuffer(g.ELEMENT_ARRAY_BUFFER,ib);g.bufferData(g.ELEMENT_ARRAY_BUFFER,T,g.STATIC_DRAW);
  const tx=g.createTexture();g.bindTexture(g.TEXTURE_2D,tx);g.texImage2D(g.TEXTURE_2D,0,g.RGBA8,W,H,0,g.RGBA,g.UNSIGNED_BYTE,null);
  for(const [k,v] of [[g.TEXTURE_MIN_FILTER,g.LINEAR],[g.TEXTURE_MAG_FILTER,g.LINEAR],[g.TEXTURE_WRAP_S,g.CLAMP_TO_EDGE],[g.TEXTURE_WRAP_T,g.CLAMP_TO_EDGE]])g.texParameteri(g.TEXTURE_2D,k,v);
  const fb=g.createFramebuffer();g.bindFramebuffer(g.FRAMEBUFFER,fb);g.framebufferTexture2D(g.FRAMEBUFFER,g.COLOR_ATTACHMENT0,g.TEXTURE_2D,tx,0);
  g.viewport(0,0,W,H);g.disable(g.DEPTH_TEST);g.disable(g.CULL_FACE);g.clearColor(0,0,0,1);g.clear(g.COLOR_BUFFER_BIT);
  set(shp);g.drawElements(g.TRIANGLES,T.length,g.UNSIGNED_INT,0);
  g.bindFramebuffer(g.FRAMEBUFFER,null);g.clear(g.COLOR_BUFFER_BIT|g.DEPTH_BUFFER_BIT);
  let u=set(gp);g.uniform3fv(u('ga'),job.ga);g.uniform3fv(u('gb'),job.gb);g.uniform1f(u('px'),job.scale*SS*.018/W);g.uniform1f(u('flatg'),job.flat?1:0);g.drawArrays(g.TRIANGLES,0,3);
  g.enable(g.DEPTH_TEST);g.depthFunc(g.LEQUAL);g.frontFace(g.CW);
  if(!job.nofig){set(fig);g.drawElements(g.TRIANGLES,T.length,g.UNSIGNED_INT,0);}
  const e=g.getError();if(e)throw Error('gl '+e);
  const out=document.createElement('canvas');out.width=job.w;out.height=job.h;const c=out.getContext('2d');
  // box filter SS x SS
  const im=new ImageData(job.w,job.h),px=new Uint8Array(W*H*4);g.readPixels(0,0,W,H,g.RGBA,g.UNSIGNED_BYTE,px);
  const lin=window.LUT||(window.LUT=Float32Array.from({length:256},(_,i)=>{i/=255;return i<=.04045?i/12.92:((i+.055)/1.055)**2.4}));
  for(let y=0;y<job.h;y++)for(let x=0;x<job.w;x++){let r=0,q=0,b=0;for(let j=0;j<SS;j++)for(let i=0;i<SS;i++){const k=((H-1-(y*SS+j))*W+x*SS+i)*4;r+=lin[px[k]];q+=lin[px[k+1]];b+=lin[px[k+2]]}
   const s=1/(SS*SS),E=v=>{v*=s;return 255*(v<=.0031308?12.92*v:1.055*v**(1/2.4)-.055)};const d=(y*job.w+x)*4;im.data[d]=E(r)+.5;im.data[d+1]=E(q)+.5;im.data[d+2]=E(b)+.5;im.data[d+3]=255}
  c.putImageData(im,0,0);bs.forEach(b=>g.deleteBuffer(b));g.deleteBuffer(ib);g.deleteTexture(tx);g.deleteFramebuffer(fb);
  return out.toDataURL('image/png').split(',')[1];
};
(async()=>{const jobs=JSON.parse(fs.readFileSync(process.argv[2]));const n=Math.min(4,jobs.length);
 const b=await chromium.launch({args:['--use-angle=swiftshader','--enable-unsafe-swiftshader','--ignore-gpu-blocklist']});
 let i=0;await Promise.all([...Array(n)].map(async()=>{const p=await b.newPage();while(i<jobs.length){const j=jobs[i++];const r=await p.evaluate(page_fn,j);fs.writeFileSync(j.out,Buffer.from(r,'base64'));}}));await b.close()})().catch(e=>{console.error(e);process.exit(1)});
