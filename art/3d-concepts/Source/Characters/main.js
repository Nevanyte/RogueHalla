const vertexShader=`
 varying vec3 pigment; varying vec3 N; varying vec3 P;
 void main(){
 pigment=color; N=normalize(normalMatrix*normal); P=position;
 gl_Position=projectionMatrix*modelViewMatrix*vec4(position,1.);
 }`;
const fragmentShader=`
 varying vec3 pigment; varying vec3 N; varying vec3 P;
 uniform float warmth; uniform float flatness; uniform float shine; uniform float skin;
 void main(){
 vec3 n=normalize(N)*(gl_FrontFacing?1.:-1.);
 vec3 light=normalize(vec3(-.55,.9,.65));
 float t=dot(n,light);
 // Dry pigment streaks follow object coordinates. Short layers interrupt the
 // transition into shadow, leaving faces soft and large cloth folds legible.
 vec3 q=P*vec3(82.,43.,87.);
 float wash=sin(q.x+.56*q.z+sin(q.y*.4))*cos(.59*q.z-.58*q.y);
 float wide=sin(q.y*.31+q.z*.38+sin(.27*q.x));
 float bristle=sin(q.x*4.56+q.z*4.3+.75*sin(q.y*.8)+wide*2.3);
 float stroke=wash*.041+wide*.026+.017*bristle;
 float slope=t+stroke*(1.-.84*skin);
 float feather=max(.033, fwidth(slope)*.62)+.123*skin;
 float lit=smoothstep(.17-feather,.17+feather,slope);
 float frost=smoothstep(.74-feather,.74+feather,slope);
 float wet=smoothstep(.08,.22,abs(slope-.17));
 vec3 shadow=mix(vec3(.414,.424,.615),vec3(.87,.628,.594),skin);
 vec3 tone=mix(shadow,vec3(1.06,1.016,.984),.66*lit+.34*clamp(slope+.22,0.,1.));
 tone+=vec3(.146,.116,.093)*frost;
 tone+=vec3(.089,.021,.03)*(1.-wet)*(1.-skin);
 vec3 col=pigment*tone;
 float edge=pow(1.-abs(n.z),3.);
 float glow=clamp(dot(n,normalize(vec3(.6,.65,-.6))),0.,1.);
 col+=vec3(.76,.9,1.)*glow*glow*(edge*.305+.035)*smoothstep(.44,.69,n.y+.053*wash);
 col+=vec3(1.,.84,.55)*shine*pow(max(0.,dot(n,normalize(vec3(-.5,.94,1.68)))),18.);
 col*=1.+(wash*.042+wide*.034+bristle*.016)*(1.-skin*.76);
 float bounce=max(0.,1.-length(P-vec3(.48,1.24,.18))*3.85);
 col+=warmth*vec3(1.,.25,.042)*bounce*bounce*.86;
 col=mix(col,pigment*1.05,flatness);
 gl_FragColor=vec4(col,1.);
 #include <colorspace_fragment>
 }`;
import * as T from 'three';
import {GLTFLoader} from 'three/examples/jsm/loaders/GLTFLoader.js';
const $=selector=>document.querySelector(selector);
const canvas=$('canvas'), scene=new T.Scene(),camera=new T.OrthographicCamera(-1,1,1,-1,.01,22);
let renderer;
const roster=[
 ['Torven','Frost','The Rime','#1a578f','#afd8ff','#ecf8ff','M11 0h3v6l4-3v3l-4 3v4l4-2 1-5 2 2-1 2 4-2 1 3-5 2 4 2-1 3-5-4-3 2 3 2 5-3 1 3-4 1 1 5-3 1-1-6-4-2v4l4 3v3l-4-3v6h-3v-6l-4 3v-3l4-3v-4l-4 2-1 6-3-1 1-5-4 1 1-3 5-3-3-2-1-3 4 2 4-2-4-2-5 4-1-3 4-2-5-2 1-3 4 2-1-2 2-2 1 5 4 2V9L7 6V3l4 3Z'],
 ['Varr','Haunted','The Gallows','#5a3a86','#c4afe4','#eee7fa','M12 0 24 16 12 32 0 16Zm0 6L4 16l8 10 8-10Zm0 5 4 5-4 5-4-5Z'],
 ['Eldra','Fire','The Scorch','#a33523','#f6b181','#fff0db',document.querySelector('.fire path').getAttribute('d')],
 ['Moss','Plague','The Warren','#325f3b','#b0d788','#f4f6dc','M12 2a6 6 0 1 1 0 12 6 6 0 1 1 0-12ZM6 14a6 6 0 1 1 0 12 6 6 0 1 1 0-12Zm13 0a6 6 0 1 1 0 12 6 6 0 1 1 0-12Z'],
 ['Solvi','Holy','The Sanctum','#95571c','#f9d773','#fff5dc','M12.5 0l2.5 11 8-4-5 7 7 2-7 2 5 7-8-4-2.5 11-2.5-11-8 4 5-7-7-2 7-2-5-7 8 4ZM12.5 10 10 16l2.5 6L15 16Z']
];
const file=f=>window.assets?.[f]||f+'?cast=6';
const picker=$('.roster');
let effect,animator,playing=false,clock=0;
let current=-1,model,serial=0,initialized=false,failed=false;
const portraitURL=q=>file(q+'.webp');
const selections=roster.map(([name,faction,place,ink,tone],i)=>{
 const a=document.createElement('button');
 a.type='button';a.dataset.name=name;a.title=name+' · '+faction;
 a.setAttribute('aria-label',a.title);
 a.style.setProperty('--wash',tone);a.style.setProperty('--outline',ink);
 a.textContent=name.slice(0,1);
 a.style.backgroundImage='url('+portraitURL(name)+')';
 a.onclick=()=>{location.hash=faction.toLowerCase()};
 picker.append(a);
 return a
});
function switchHero(i){
 if(i===current)return;
 current=i;const id=++serial;
 $('#skill').hidden=true;effect=null;animator=null;playing=false;
 const [name,faction,place,ink,tone,sky,icon]=roster[i];
 document.body.style.setProperty('--red',ink);
 document.body.style.setProperty('--mist',sky);
 document.body.dataset.faction=faction;
 document.title=name+' · RogueHalla';$('.name h1').textContent=name;
 $('.title').innerHTML='<svg class="fire" viewBox="0 0 25 32" aria-hidden="true"><path fill-rule="evenodd" d="'+icon+'"/></svg>'+faction+'<b></b>'+place;
 document.querySelectorAll('#sun stop').forEach(s=>s.setAttribute('stop-color',tone));
 selections.forEach((el,j)=>el.setAttribute('aria-pressed',String(i===j)));
 const d=$('.download');d.href=file(name+'.glb');d.download=name+'.glb';
 d.setAttribute('aria-label','Download '+name+' GLB');
 canvas.setAttribute('aria-label',name+' · '+faction+'. Drag to orbit and pinch to zoom.');
 $('.loading').textContent='Loading '+name+'…';$('.loading').hidden=false;
 const fallback=()=>{
  if(id!==serial)return;
  $('.loading').hidden=true;canvas.hidden=true;canvas.style.display='none';
  $('#actions').style.display='none';$('nav').style.display='none';
  $('#stage').style.background='url('+file(name+'.png')+') center 56% / contain no-repeat';
  $('.hint').textContent='Static preview · 3D requires WebGL 2';
  document.body.classList.remove('inspect');
 };
 if(failed){fallback();return}
 if(model){
  scene.remove(model);model.traverse(m=>{if(m.isMesh){m.geometry.dispose();m.material.dispose()}});model=null;
  renderer.clear()
 }
 spin(false);anim=null;
 new GLTFLoader().load(file(name+'.glb'),g=>{
  if(id!==serial)return;
  $('.loading').hidden=true;canvas.hidden=false;canvas.style.display='block';$('#stage').style.background='';
  $('#actions').style.display='';$('nav').style.display='';
  $('.hint').innerHTML='Drag to orbit <i></i> '+(navigator.maxTouchPoints>0?'Pinch':'Scroll')+' to zoom';
  model=g.scene;scene.add(model);model.traverse(m=>{
   if(!m.isMesh)return;
   const part=m.material.name;
   if(part==='Wraiths'||part==='Veins')effect=m;
   m.material.dispose();
   m.material=new T.ShaderMaterial({vertexShader,fragmentShader,vertexColors:true,side:T.DoubleSide,uniforms:{
    warmth:{value:i===2?1:0},flatness:{value:/eyes|Flame core|Glow/.test(part)?1:0},skin:{value:/Portrait|Hands/.test(part)?1:0},shine:{value:/brass|metal|silver/i.test(part)?.26:/tresses|Fringe|Crown/.test(part)?.046:.008}}});
  });
  if(!initialized){ready();initialized=true}
  const control=$('#skill');
  if(effect||i===3){
   control.hidden=false;control.textContent=i===1?'Haunt':i===4?'Lifesteal':'Owl idle';
   playing=i===3&&!noMotion;
   if(i===3){
    animator=new T.AnimationMixer(model);
    animator.clipAction(g.animations[0]).play();clock=performance.now();
    if(playing)requestTick()
   }
   function updateSkill(){
    control.setAttribute('aria-pressed',String(playing));
    if(effect){effect.scale.setScalar(playing?1:0);effect.visible=playing}
   }
   updateSkill();
   control.onclick=()=>{playing=!playing;clock=performance.now();updateSkill();requestTick()};
  }
  frameHero();
 },undefined,fallback)
}
function frameHero(){
 const m=measure[current];
 params[0]=[m[0],.092,m[1],m[2]];
 params[1]=[m[3],.025,m[4],0];
 params[2]=[.29,Math.PI*50/180,m[1],0];
 [yaw,pitch,elevation,focusX]=params[mode];panX=panY=0;zoom=1;
 document.body.classList.toggle('inspect',mode===1);
 resize();
}
const measure=[
 [.12,1.011,0,.23,1.691,2.18,1.65,.97],
 [-.1,.916,0,-.29,1.501,1.96,1.49,.73],
 // Leave space for the tip of the trailing scarf on narrow screens.
 [.095,.89,-.085,.31,1.474,1.906,1.575,.69],
 [.285,.78,0,.39,1.262,1.705,1.52,.753],
 [-.06,1.141,0,-.23,1.744,2.418,1.747,1.158]
];
function build(){
 try{renderer=new T.WebGLRenderer({canvas,alpha:true,antialias:true,powerPreference:'low-power'});renderer.setPixelRatio(Math.min(devicePixelRatio,2.55))}catch(e){failed=true}
 function followHash(){
  const q=location.hash.slice(1).toLowerCase();
  const j=roster.findIndex(r=>r[1].toLowerCase()===q||r[0].toLowerCase()===q);
  switchHero(j<0?0:j);
 }
 addEventListener('hashchange',followHash);followHash()
}
let mode=0, spinning=false, panX=0,panY=0;
let yaw=.095,pitch=.085,zoom=1, elevation=.89,focusX=0,span=1,framing=.5;
let w,h,anim, last=0;
const params=[[.095,.085,.89,0],[.31,.038,1.474,.024],[.29,Math.PI*50/180,.91,0]];
const noMotion=matchMedia('(prefers-reduced-motion: reduce)').matches;
const buttons=Array.from(document.querySelectorAll('[data-view]'));
function framingFor(m){
 const tall=w/h<=1.1,portrait=m==1;
 const f=$('footer').getBoundingClientRect(),b=$('header').getBoundingClientRect(),n=$('.name').getBoundingClientRect();
 const top=portrait?b.bottom+12:tall?n.bottom+8:Math.min(b.bottom,Math.max(15,h*.055));
 const bottom=f.top-10,space=bottom-top;
 const frameHeight=portrait?measure[current][7]:m==0?measure[current][5]:measure[current][5]*.94;
 const frameWidth=portrait?measure[current][7]*.718:measure[current][6];
 const fh=Math.max(frameHeight*h/space,frameWidth*h/w);
 return [fh,(top+bottom)/2/h];
}
function resize(){
 w=innerWidth;h=innerHeight;renderer.setSize(w,h);
 [span,framing]=framingFor(mode);anim=null;draw();
}
function draw(){
 let size=span/zoom;
 camera.left=-(camera.right=size*w/h/2);camera.bottom=-(camera.top=size/2);
 const target=new T.Vector3(focusX,elevation,0);
 camera.position.setFromSphericalCoords(5,Math.PI/2-pitch,yaw).add(target);
 camera.lookAt(target);
 camera.translateY((framing-.5)*size+panY);camera.translateX(panX);
 camera.updateProjectionMatrix();renderer.render(scene,camera);
}
function spin(on){
 spinning=on;$('#spin').setAttribute('aria-pressed',String(on));if(on){last=performance.now();requestTick()}
}
let scheduled=false;
function requestTick(){if(!scheduled){scheduled=true;requestAnimationFrame(tick)}}
function tick(now){
 scheduled=false;
 if(animator&&playing){animator.update(Math.min(.1,(now-clock)/1000));clock=now}
 if(spinning){yaw+=Math.min(50,now-last)*.00062;last=now}
 if(anim){
  const t=Math.min(1,(now-anim.start)/440);
  const k=t*t*(3-2*t);
  [yaw,pitch,elevation,focusX,span,framing,zoom,panX,panY]=anim.from.map((q,i)=>q+(anim.to[i]-q)*k);
  if(t>=1)anim=null;
 }
 draw();if(spinning||anim||(animator&&playing))requestTick()
}
function view(m){
 mode=m;spin(false);
 buttons.forEach((b,i)=>b.setAttribute('aria-pressed',String(i==m)));
 document.body.classList.toggle('inspect',m===1);
 const to=[...params[m],...framingFor(m),1,0,0];
 yaw=to[0]+Math.atan2(Math.sin(yaw-to[0]),Math.cos(yaw-to[0]));
 anim={from:[yaw,pitch,elevation,focusX,span,framing,zoom,panX,panY],to,start:performance.now()-(noMotion?500:0)};
 requestTick()
}
function orbit(dx,dy){
 yaw-=dx*5.6/Math.min(w,h);pitch=T.MathUtils.clamp(pitch+dy*3.1/h,-.54,1.39);
}
function scale(factor,x,y,dx=0,dy=0){
 const prev=span/zoom;
 zoom=T.MathUtils.clamp(zoom*factor,.72,5.5);
 const size=span/zoom;
 panX=T.MathUtils.clamp(panX+(x-w*.5)/h*(prev-size)-dx*size/h,-.76,.76);
 panY=T.MathUtils.clamp(panY+(framing-y/h)*(prev-size)+dy*size/h,-.98,.98);
 document.body.classList.toggle('inspect',mode==1||zoom>1.25);
}
function shadow(){
 const mat=new T.ShaderMaterial({
  transparent:true,depthWrite:false,side:T.DoubleSide,
  vertexShader:'varying vec2 p;void main(){p=position.xy;gl_Position=projectionMatrix*modelViewMatrix*vec4(position,1.0);}',
  fragmentShader:`varying vec2 p;
   void main(){
    vec2 u=p;float r=length(u);float a=atan(u.x,u.y);
    float cloud=.24*exp(-4.7*r*r);
    float feet=.51*exp(-310.*pow(length((u-vec2(.203,-.118))*vec2(1.,.51)),2.))+
     .56*exp(-310.*pow(length((u+vec2(.139,.012))*vec2(1.,.51)),2.));
    float ring=0.19*(1.-smoothstep(.001,.004+fwidth(r),abs(r-.526)))+.3*(1.-smoothstep(.0007,.003+fwidth(r),abs(r-.56)))*smoothstep(.70,.82,cos(28.*a));
    gl_FragColor=vec4(mix(vec3(.29,.12,.092),vec3(.72,.44,.20),smoothstep(.45,.58,r)),cloud+feet+ring);
   }`});
 const plane=new T.Mesh(new T.PlaneGeometry(2,2),mat);plane.rotation.x=-Math.PI/2;plane.position.y=-.002;scene.add(plane);
}
function ready(){
 shadow();
 buttons.forEach((b,i)=>b.onclick=()=>view(i));
 $('#spin').onclick=()=>{anim=null;spin(!spinning)};
 $('#reset').onclick=()=>view(0);
 const pointers=new Map();
 function track(e){
  if(!pointers.has(e.pointerId))return;
  const old=pointers.get(e.pointerId),p=[e.clientX,e.clientY];
  const dx=p[0]-old[0],dy=p[1]-old[1];
  if(pointers.size===1)orbit(dx,dy);
  else if(pointers.size===2){
   const q=Array.from(pointers.values()).find(t=>t!==old);
   const dist=a=>Math.max(3,Math.hypot(a[0]-q[0],a[1]-q[1]));
   scale(dist(p)/dist(old),(old[0]+q[0])/2,(old[1]+q[1])/2,dx/2,dy/2);
  }
  pointers.set(e.pointerId,p);requestTick()
 }
 canvas.onpointerdown=e=>{anim=null;spin(false);canvas.setPointerCapture(e.pointerId);pointers.set(e.pointerId,[e.clientX,e.clientY])};
 canvas.onpointermove=track;
 canvas.onlostpointercapture=canvas.onpointerup=canvas.onpointercancel=e=>pointers.delete(e.pointerId);
 canvas.addEventListener('wheel',e=>{e.preventDefault();anim=null;spin(false);scale(Math.exp(-e.deltaY*.0016),e.clientX,e.clientY);requestTick()},{passive:false});
 canvas.ondblclick=()=>view(mode==1?0:1);
 canvas.onkeydown=e=>{
  const key=e.key;
  if(key.startsWith('Arrow')){anim=null;spin(false);orbit(({ArrowRight:20,ArrowLeft:-20})[key]||0,({ArrowUp:20,ArrowDown:-20})[key]||0);}
  else if(key==='+'||key==='-'||key==='=')scale(key==='-'?.9:1.1,w*.5,h*framing);
  else if(key==='Home')view(0);else return;
  e.preventDefault();requestTick()
 };
 window.addEventListener('resize',resize);resize();
}
build();
const lineup=$('#lineup');
function showLineup(){
 spin(false);
 const place=$('.compare');
 place.replaceChildren();
 for(let i=0;i<roster.length;i++){
  const [name,faction]=roster[i],button=document.createElement('button');
  const fig=document.createElement('img'),label=document.createElement('span');
  fig.src=file(name+'.png');fig.alt=name;
  label.textContent=faction;
  button.style.setProperty('--ink',roster[i][3]);button.append(fig,document.createTextNode(name),label);
  button.onclick=()=>{lineup.close();selections[i].click()};
  place.append(button)
 }
 lineup.showModal();
}
$('.compareButton').onclick=showLineup;
$('#back').onclick=()=>lineup.close();
for(const [id,state] of [['#shape','solid'],['#grey','grey']]){
 $(id).onclick=()=>{
  const wasOn=lineup.classList.contains(state);
  lineup.classList.remove('solid','grey');
  for (const btn of [$('#shape'),$('#grey')]) btn.setAttribute('aria-pressed','false');
  if(!wasOn){lineup.classList.add(state);$(id).setAttribute('aria-pressed','true')}
 }
}
lineup.onclick=e=>{if(e.target===lineup)lineup.close()}
