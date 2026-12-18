import * as T from 'three'
import {GLTFLoader} from 'three/examples/jsm/loaders/GLTFLoader.js'
import {vertexShader,fragmentShader} from './cast-shader'
import {paperTexture,vPaint,fPaint,ptVert,ptFrag} from './wash'
const temp=new T.Vector3()
const ease=t=>t*t*(3-2*t)
const asset=name=>window.worldFiles?.[name]||name+'?folio=3'
const V=(x=0,y=0,z=0)=>new T.Vector3(x,y,z)
const dealloc=object=>{
  if(!object)return
  object.traverse(o=>{o.geometry?.dispose();o.material?.dispose()})
  object.removeFromParent()
}
const loader=new GLTFLoader()
const regions={
  Warren:[34,35,-1.76,.4,16,64,2.6,.053],
  Scorch:[44,44,-2.02,1.4,12,77,3.7,.076],
  Gallows:[36,36,-1.52,.9,14.4,39,3.6,.04],
  Rime:[42,45,-2.08,22,-22,156,2.45,.037],
  Sanctum:[44,45,-1.53,15,-15,126,4.91,.051],
  Coliseum:[29,28,-1.3,.64,5.1,29,2.4,.069],
  Coffer:[4.32,3.55,-.196,.27,1.51,38,3.6,.07]
}
const shineActor=(m,hero)=>{
  let p=m.material.name
  if(p==='Wraiths'||p==='Veins'){m.visible=false;return}
  m.material.dispose()
  m.material=new T.ShaderMaterial({vertexShader,fragmentShader,vertexColors:true,side:T.DoubleSide,
    uniforms:{warmth:{value:hero==='Eldra'?1:0},flatness:{value:/eyes|Flame core|Glow/.test(p)?1:0},
    skin:{value:/Portrait|Hands/.test(p)?1:0},shine:{value:/brass|metal|silver/i.test(p)?.26:/tresses|Fringe|Crown/.test(p)?.046:.008}}})
}
function dropShadow(x,y,z,w,h,color,opacity){
  const g=new T.PlaneGeometry(w,h)
  const m=new T.ShaderMaterial({
    transparent:true,depthWrite:false,side:T.DoubleSide,
    uniforms:{color:{value:new T.Color(color)},alpha:{value:opacity}},
    vertexShader:`varying vec2 p;varying vec2 ndc;void main(){p=uv*2.-1.;gl_Position=projectionMatrix*modelViewMatrix*vec4(position,1.);ndc=gl_Position.xy/gl_Position.w;}`,
    fragmentShader:`varying vec2 p;varying vec2 ndc;uniform vec3 color;uniform float alpha;void main(){
     float s=pow(p.x*p.x*p.x*p.x+p.y*p.y*p.y*p.y,.25);
     float fog=(1.-smoothstep(.50,1.,s))*.65+(1.-smoothstep(.14,1.,length(p)))*.35;
     float edge=max(abs(ndc.x),abs(ndc.y));
     gl_FragColor=vec4(color,fog*alpha*(1.-smoothstep(.895,1.,edge)));
     #include <colorspace_fragment>
    }`})
  const object=new T.Mesh(g,m)
  object.rotation.x=-Math.PI/2;object.position.set(x,y,z);object.renderOrder=-1
  return object
}
class Stage {
  constructor(canvas,save=false){
    this.renderer=new T.WebGLRenderer({canvas,alpha:true,antialias:true,preserveDrawingBuffer:save,powerPreference:'low-power'})
    this.camera=new T.OrthographicCamera(-1,1,1,-1,.04,420)
    this.wash={value:1};this.time={value:0};this.fibers=paperTexture()
    this.scene=new T.Scene()
    this.scene.background=null
    this.serial=0;this.previous=0;this.paused=false;this.motionQuery=matchMedia('(prefers-reduced-motion: reduce)')
    this.paused=this.motionQuery.matches
    this.size(1,1,1)
    this.mode='folio'
  }
  size(w,h,ratio){
    this.w=Math.max(1,w);this.h=Math.max(1,h)
    this.dpr=ratio||Math.min(2.4,window.devicePixelRatio||1,Math.sqrt(1450000/(w*h)))
    this.renderer.setPixelRatio(this.dpr);this.renderer.setSize(this.w,this.h,false)
    if(this.current&&this.root){
      if(this.transition){this.transition=null;this.setCover(this.cut?1:0)}
      this.frame()
    }
    if(this.motes)this.motes.material.uniforms.density.value=regions[this.current.id][6]*this.dpr
  }
  clear(){
    for(let child of [...this.scene.children])dealloc(child)
    this.root=this.hero=this.visitor=this.motes=this.mixer=this.clip=this.action=null
    this.transition=null;this.showActor=false
  }
  async choose(ch){
    const serial=++this.serial
    const source=await loader.loadAsync(asset(ch.id+'.glb'))
    if(serial!==this.serial){dealloc(source.scene);return false}
    this.clear()
    this.current=ch;const name=ch.id
    const [w,h,y]=regions[name]
    const s=name==='Coffer'?.114:1
    this.scale=s;this.z0={Scorch:7.09,Rime:2.96}[name]||0
    this.root=source.scene;this.scene.add(this.root)
    this.layers=[];this.triCount=0
    this.root.traverse(m=>{
      if(!m.isMesh)return
      const k=m.name
      let detail=k==='Bog'?1:(name==='Scorch'&&['Light','ThreeRivers','Caldera'].includes(k))?2:['TheMere','GlacialFloor'].includes(k)?3:k==='CoverCanopy'?4:0
      this.triCount+=m.geometry.index.count/3
      m.material.dispose()
      m.material=new T.ShaderMaterial({
        vertexShader:vPaint,fragmentShader:fPaint,vertexColors:true,side:T.DoubleSide,
        uniforms:{
          time:this.time,fibers:{value:this.fibers},detail:{value:detail},fade:{value:1},
          zoomInk:{value:1/s},wash:this.wash,sunTint:{value:new T.Color('#'+ch.gold)}
        }
      })
      if(k.startsWith('Cover')||k==='ThreeRivers')this.layers.push(m)
    })
    this.rim=dropShadow(0,y,this.z0,w*1.145,h*1.146,'#423447',.25)
    this.scene.add(this.rim)
    this.makeMotes()
    if(source.animations.length){
      this.clip=source.animations[0]
      this.mixer=new T.AnimationMixer(this.root)
      this.action=this.mixer.clipAction(this.clip)
      this.action.setLoop(T.LoopOnce,1);this.action.clampWhenFinished=true;this.action.play()
    }
    this.cut=name==='Coffer'
    this.progress=this.cut?1:0
    this.mode='folio';this.setCover(this.progress)
    this.frame()
    return true
  }
  makeMotes(){
    let c=this.current,name=c.id
    const [w,h,_,base,extent,num,density,speed]=regions[name]
    const g=new T.BufferGeometry(),p=[],a=[],b=[]
    let seq=134
    const r=()=>((seq=Math.imul(1664525,seq)+1013904223>>>0)/4294967296)
    for(let j=0;j<num;j++){
      let x=(r()-.5)*w*.86,z=(r()-.5)*h*.86+this.z0
      if(name==='Scorch'){x*=.71;z=z*.74+1.32}
      if(name==='Sanctum'){x=13*(j%2===0?1:-1)+x*.48}
      p.push(x,r()*extent,z);a.push(r());b.push(r())
    }
    g.setAttribute('position',new T.Float32BufferAttribute(p,3))
    g.setAttribute('drift',new T.Float32BufferAttribute(a,1))
    g.setAttribute('phase',new T.Float32BufferAttribute(b,1))
    let m=new T.ShaderMaterial({
      vertexShader:ptVert,fragmentShader:ptFrag,transparent:true,depthWrite:false,
      uniforms:{mode:{value:name==='Sanctum'?3:name==='Scorch'?1:0},time:this.time,tint:{value:new T.Color('#'+c.mote)},
        density:{value:density*this.dpr},base:{value:base},range:{value:extent},speed:{value:speed},scale:{value:this.scale}}
    })
    this.motes=new T.Points(g,m);this.motes.frustumCulled=false;this.motes.renderOrder=4;this.scene.add(this.motes)
  }
  async actor(){
    if(this.visitor)return true
    const ch=this.current,serial=this.serial
    const loaded=await loader.loadAsync(asset('cast/'+ch.hero+'.glb'))
    if(serial!==this.serial||this.visitor){dealloc(loaded.scene);return serial===this.serial}
    this.visitor=new T.Group()
    this.hero=loaded.scene;this.hero.traverse(m=>{if(m.isMesh)shineActor(m,ch.hero)})
    this.hero.position.set(...ch.place);this.hero.rotation.y=ch.id==='Coffer'?.43:.14
    this.visitor.add(this.hero)
    const [x,y,z]=ch.place
    this.visitor.add(dropShadow(x,y+.019,z,1.263,.824,'#251a29',.51))
    this.visitor.visible=this.mode==='hero'
    this.scene.add(this.visitor)
    return true
  }
  setCover(k){
    this.progress=k
    for(let obj of this.layers){
      obj.material.uniforms.fade.value=1-k
      obj.visible=k<.9999
    }
    if(this.action){
      this.action.paused=false
      this.mixer.setTime(k*(this.clip.duration-.001))
    }
    this.root.updateMatrixWorld(true)
  }
  setAction(active,animate=true){
    this.cut=active
    const to=active?1:0
    if(animate&&!this.paused){
      const a=this.transition={start:performance.now(),from:this.progress,to,duration:this.clip?this.clip.duration*940:628}
      if(this.layers.length&&!this.moved){
        const camera=()=>({yaw:this.yaw,pitch:this.pitch,target:this.target.clone(),span:this.span})
        a.first=camera()
        this.setCover(to);this.frame()
        a.last=camera()
        this.setCover(a.from)
        Object.assign(this,a.first,{target:a.first.target.clone()})
      }
    }else{
      this.transition=null;this.setCover(to);if(!this.moved)this.frame()
    }
  }
  async view(view){
    this.mode=view;this.transition=null
    const auto=this.current.id!=='Scorch'&&this.layers.length>0
    if(auto)this.cut=view==='arena'
    this.setCover(this.cut?1:0)
    if(view==='hero'&&!(await this.actor()))return
    if(this.visitor)this.visitor.visible=this.mode==='hero'
    this.frame()
  }
  align(){
    const {yaw,pitch,target,span,w,h,zoom,panX,panY}=this,cam=this.camera
    const a=span/zoom
    cam.left=-(cam.right=a*w/h/2);cam.bottom=-(cam.top=a/2)
    cam.position.setFromSphericalCoords(124,Math.PI/2-pitch,yaw).add(target)
    cam.lookAt(target);cam.translateX(panX);cam.translateY(panY)
    cam.updateProjectionMatrix();cam.updateMatrixWorld()
  }
  frame(){
    if(!this.root)return
    const c=this.current,view=this.mode
    this.moved=false;this.zoom=1;this.panX=this.panY=0
    if(view==='hero'){
      const [yaw,pitch,x,y,z,height,width]=c.focus
      this.yaw=yaw;this.pitch=pitch;this.target=V(x,y,z)
      this.span=Math.max(height,width*this.h/this.w)
    }else{
      this.yaw=view==='arena'?0:c.pose[0];this.pitch=view==='arena'?50*Math.PI/180:c.pose[1]
      if(view==='folio'&&this.cut&&this.layers.length){
        this.pitch=({Warren:.646,Rime:.702,Gallows:.764,Sanctum:.686})[c.id]||this.pitch
      }
      this.target=V();this.span=1;this.align()
      const box=new T.Box3(),mat=new T.Matrix4()
      const fit=()=>{
        this.root.updateMatrixWorld(true)
        this.root.traverseVisible(o=>{
          if(!o.isMesh)return
          const p=o.geometry.attributes.position
          mat.multiplyMatrices(this.camera.matrixWorldInverse,o.matrixWorld)
          for(let j=0;j<p.count;j++){
            temp.fromBufferAttribute(p,j).applyMatrix4(mat);box.expandByPoint(temp)
          }
        })
      }
      fit()
      if(this.clip){
        const k=this.progress
        this.setCover(k<.5?1:0);fit();this.setCover(k)
      }
      const s=box.getSize(V())
      this.span=Math.max(s.y,s.x*this.h/this.w)*(view==='arena'?1.088:1.083)
      this.target=box.getCenter(V()).applyMatrix4(this.camera.matrixWorld)
    }
    this.align()
  }
  draw(){
    if(!this.root)return
    this.align()
    this.motes.visible=!this.paused&&this.mode!=='arena'
    this.renderer.render(this.scene,this.camera)
  }
  tick(t){
    if(!this.root)return
    const dt=Math.min(.075,Math.max(0,(t-this.previous)/1000))
    this.previous=t
    if(!this.paused)this.time.value+=dt
    if(this.transition){
      let a=this.transition,k=Math.min(1,Math.max(0,(t-a.start)/a.duration))
      const step=ease(k)
      this.setCover(a.from+(a.to-a.from)*(this.clip?k:step))
      if(a.first&&!this.moved){
        this.target.lerpVectors(a.first.target,a.last.target,step)
        for(const key of ['yaw','pitch','span'])this[key]=a.first[key]+step*(a.last[key]-a.first[key])
      }
      if(k===1){
        this.transition=null
        if(this.layers.length&&!this.moved)this.frame()
      }
    }
    this.draw()
  }
  rotate(dx,dy){
    this.moved=true
    this.yaw-=dx*4.54/Math.min(this.w,this.h)
    this.pitch=T.MathUtils.clamp(this.pitch+dy*2.91/this.h,.06,1.542)
  }
  scaleBy(amount,x,y,dx=0,dy=0){
    this.moved=true
    const prev=this.span/this.zoom
    this.zoom=T.MathUtils.clamp(this.zoom*amount,.61,8)
    const size=this.span/this.zoom
    this.panX+=(x-this.w*.5)/this.h*(prev-size)-dx*size/this.h
    this.panY+=(.5-y/this.h)*(prev-size)+dy*size/this.h
  }
}
export {Stage,asset}

