import {Stage,asset} from './stage'
import catalog from './catalog.json'

const $=s=>document.querySelector(s)
const $$=s=>Array.from(document.querySelectorAll(s))
const say=(s,t)=>{$(s).textContent=t}
const press=(el,on)=>el.setAttribute('aria-pressed',String(on))
const graphic=(node,kind)=>node.querySelector('use').setAttribute('href','#ic'+kind)
const paper=document.documentElement, body=document.body, canvas=$('canvas'), screen=$('#window')
const still=$('.still'),note=$('dialog'),progress=$('.wait'),motion=$('#motion'),action=$('#toggle')
const show=(el,yes)=>el.hidden=!yes
const touches=new Map()
const mobile=matchMedia('(pointer:coarse)').matches||navigator.maxTouchPoints>0
const hint=mobile?'Drag to orbit · Pinch to zoom':'Drag to orbit · Scroll to zoom'
let index=0,stage=null,mode='folio',active=false,serial=0,stamp=0,dirty=false,frame=0,busy=false
let gray=false,requested=false,resizeFrame=0
const current=()=>catalog[index]
const download=name=>{
  for(const el of $$('.save')){
    el.href=asset(name+'.glb')
    el.download=name+'.glb'
    el.setAttribute('aria-label','Download '+current().title+' as GLB')
  }
}
const getNumber=()=>String(index+1).padStart(2,'0')
function refresh(){
  const c=current()
  say('h1',c.title);say('#region',c.zone);say('#which',getNumber()+' / 07')
  say('#kind',c.kind);say('#allegiance',c.faction)
  say('#legend',c.text);say('#with','With '+c.hero)
  say('#plateNo',getNumber()+'  ·  '+c.zone)
  say('#data',c.kind+'   ·   '+c.size+'   ·   '+c.triangles.toLocaleString('en-US')+' triangles')
  say('#notesTitle',c.title)
  say('#figkey',c.caption)
  say('#play',c.play);say('#details',c.detail);say('#story',c.text)
  if(c.diagram) $('#diagram').innerHTML=c.diagram
  else{
    const im=new Image()
    im.alt='The closed reward chest'
    im.src=asset('plates/'+c.id+'-detail.webp')
    $('#diagram').replaceChildren(im)
  }
  document.title=c.title+' · RogueHalla'
  canvas.setAttribute('aria-label',c.title+', '+c.kind+'. Drag or use arrows to orbit, plus and minus to zoom, Home to reset.')
  for(const v of ['ink','mist','gold','wash','sky'])paper.style.setProperty('--'+v,'#'+c[v])
  $('meta[name=theme-color]').content='#'+c.mist
  for(const item of nav) item.setAttribute('aria-current',String(item.dataset.id===c.id))
  download(c.id)
  for(const a of [$('#plus'),$('#minus'),$('#reset')])a.disabled=busy
  update()
}
function update(){
  const c=current()
  body.dataset.mode=mode
  body.dataset.render=stage?'model':'plates'
  body.dataset.selected=c.id
  body.dataset.state=active?'on':'off'
  for(const b of $$('#cameras button')){
    press(b,b.dataset.mode===mode)
    b.disabled=busy
  }
  const hasClip=c.id==='Coffer'||c.id==='Coliseum'
  action.disabled=busy
  press(action,active)
  graphic(action,hasClip||c.id==='Scorch'?'State':'Lift')
  say('#toggle span',active?c.undo:c.toggle)
  show($('.zoom'),!!stage)
  show(motion,!!stage)
  if(stage){
    const title=stage.paused?'Play motion':'Pause motion'
    motion.title=title;motion.setAttribute('aria-label',title)
    graphic(motion,stage.paused?'Play':'Pause')
  }
  say('#how',stage?hint:'Still views · 3D model available to download')
  show($('.hint svg'),!!stage)
  screen.classList.toggle('cropped',!!(stage?.moved))
}
function showStill(){
  const c=current()
  const alternate=active!==(c.id==='Coffer')
  const suffix=mode==='folio'?alternate?'-detail':'':'-'+mode
  still.src=asset('plates/'+c.id+suffix+'.webp')
  still.alt=c.title+(suffix==='-arena'?' at the game angle':suffix==='-hero'?' beside '+c.hero:suffix==='-detail'?', alternate view':'')
  show(still,true)
}
function useStills(){
  touches.clear()
  if(stage){
    try{stage.clear();stage.fibers.dispose();stage.renderer.dispose()}catch{}
    stage=null
  }
  busyState(false)
  show(canvas,false);show(progress,false)
  showStill();update()
  body.dataset.ready='true'
}
function invalidate(){
  dirty=true
  if(!frame&&stage&&!document.hidden&&!note.open)frame=requestAnimationFrame(redraw)
}
function redraw(t){
  frame=0
  if(!stage||!stage.root||busy||document.hidden||note.open)return
  const fps=mode==='arena'?24:30
  if(dirty||requested||t-stamp>=1000/fps-.7){
    dirty=false;stamp=t;requested=false
    stage.tick(t)
  }
  if(body.hasAttribute('data-moving')!==Boolean(stage.transition))body.toggleAttribute('data-moving',Boolean(stage.transition))
  if(stage.transition||!stage.paused)frame=requestAnimationFrame(redraw)
}
function clearCrop(){screen.classList.remove('cropped')}
function resize(){
  if(!stage)return
  const w=Math.round(screen.getBoundingClientRect().width)
  const h=Math.round(screen.getBoundingClientRect().height)
  if(w!==stage.w||h!==stage.h){
    stage.size(w,h)
    clearCrop()
    invalidate()
  }
}
function busyState(on){
  busy=on
  screen.setAttribute('aria-busy',String(on))
  body.dataset.ready=String(!on)
  show(progress,on)
  for(const a of [$('#plus'),$('#minus'),$('#reset')])a.disabled=on
  if(!on) update()
}
function setViewDefaults(){
  const id=current().id
  if(!['Scorch','Coffer','Coliseum'].includes(id))active=mode==='arena'
}
async function select(i){
  const s=++serial
  touches.clear()
  index=(i+catalog.length)%catalog.length
  const c=current()
  active=c.id==='Coffer'
  setViewDefaults()
  clearCrop();busyState(true);refresh()
  if(!stage){useStills();return}
  show(canvas,false);show(still,false)
  progress.textContent='Opening '+c.title+'…'
  try{
    resize()
    if(!await stage.choose(c)||s!==serial)return
    if(mode!=='folio')await stage.view(mode)
    if(s!==serial)return
    active=stage.cut
    busyState(false);show(canvas,true)
    stage.draw()
    invalidate()
  }catch(err){
    if(s===serial){console.warn('Displaying the illustrated views.',err);useStills()}
  }
}
async function view(key){
  if(busy)return
  mode=key
  setViewDefaults()
  if(!stage){
    if(['Scorch','Coliseum','Coffer'].includes(current().id))active=current().id==='Coffer'
    showStill();update();return
  }
  const s=serial
  try{
    const loading=mode==='hero'&&!stage.visitor
    if(loading){
      progress.textContent='Placing '+current().hero+'…'
      busyState(true)
      show(canvas,false)
    }
    update()
    await stage.view(mode)
    if(s!==serial||!stage)return
    active=stage.cut
    clearCrop()
    busyState(false);show(canvas,true)
    stage.draw()
    invalidate()
  }catch(err){
    if(s===serial){console.warn('Using the still views.',err);useStills()}
  }
}
async function toggle(){
  if(busy)return
  const c=current(),movable=['Coffer','Coliseum'].includes(c.id)
  const to=!active
  if(!stage){
    mode='folio';active=to;showStill();update()
    return
  }
  if(mode==='hero'&&!movable){
    await stage.view('folio')
    mode='folio'
  }
  active=to
  stage.setAction(active)
  body.toggleAttribute('data-moving',Boolean(stage.transition))
  update();invalidate()
}
function setGray(){
  gray=!gray
  press($('#gray'),gray);body.classList.toggle('gray',gray)
}
function pause(on){
  if(!stage)return
  stage.paused=on
  if(on&&stage.transition){
    stage.transition=null
    stage.setCover(active?1:0)
    if(stage.layers.length&&!stage.moved)stage.frame()
  }
  update();invalidate()
}
function reset(){
  if(!stage||busy)return
  touches.clear()
  stage.frame()
  clearCrop()
  invalidate()
}
function formatHash(i){
  return '#'+catalog[(i+catalog.length)%catalog.length].id.toLowerCase()
}
function fromHash(){
  const slug=location.hash.slice(1).toLowerCase()
  const found=catalog.findIndex(c=>[c.id,c.label,c.faction,c.hero].some(n=>n.toLowerCase()===slug))
  return found>=0?found:0
}
function moveTo(i){
  if((i+catalog.length)%catalog.length===index&&body.dataset.ready==='true'){reset();return}
  const hash=formatHash(i)
  if(location.hash===hash)select(i)
  else location.hash=hash
}
const nav=catalog.map((c,i)=>{
  const b=document.createElement('button'),im=new Image(),label=document.createElement('span')
  b.dataset.id=c.id
  im.src=asset('thumb/'+c.id+'.webp');im.alt=''
  label.textContent=c.label
  b.title=c.zone+' · '+c.title
  b.setAttribute('aria-label',b.title)
  b.append(im,label)
  b.addEventListener('click',()=>moveTo(i))
  $('nav').append(b)
  return b
})
window.addEventListener('hashchange',()=>{if(note.open)note.close();select(fromHash())})
motion.addEventListener('click',()=>pause(!stage.paused))
$('#gray').addEventListener('click',setGray)
$('#read').addEventListener('click',()=>{note.showModal();note.scrollTop=0})
note.addEventListener('click',e=>{if(e.target===note)note.close()})
note.addEventListener('close',invalidate)
$('#reset').addEventListener('click',reset)
action.addEventListener('click',toggle)
for(const b of $$('#cameras button'))b.addEventListener('click',()=>view(b.dataset.mode))
const fitZoom=amount=>{
  if(!stage||busy)return
  stage.scaleBy(amount,stage.w/2,stage.h/2)
  crop()
}
$('#plus').addEventListener('click',()=>fitZoom(1.32))
$('#minus').addEventListener('click',()=>fitZoom(1/1.32))
const crop=()=>{
  screen.classList.add('cropped')
  requested=true
  invalidate()
}
function pinch(){
  const [a,b]=[...touches.values()]
  return [(a.x+b.x)/2,(a.y+b.y)/2,Math.max(1,Math.hypot(a.x-b.x,a.y-b.y))]
}
function where(e){
  const rect=screen.getBoundingClientRect()
  return {x:e.clientX-rect.left,y:e.clientY-rect.top,pan:e.button===1||e.button===2||e.shiftKey}
}
canvas.addEventListener('contextmenu',e=>e.preventDefault())
canvas.addEventListener('pointerdown',e=>{
  if(!stage||busy||touches.size>1)return
  canvas.setPointerCapture(e.pointerId)
  touches.set(e.pointerId,where(e))
})
canvas.addEventListener('pointermove',e=>{
  const prev=touches.get(e.pointerId)
  if(!prev||!stage||busy)return
  const both=touches.size===2
  const old=both?pinch():[]
  const p=where(e);p.pan=prev.pan||e.shiftKey
  touches.set(e.pointerId,p)
  if(both){
    const [x,y,d]=pinch()
    stage.scaleBy(d/old[2],old[0],old[1],x-old[0],y-old[1])
  }else if(p.pan)stage.scaleBy(1,prev.x,prev.y,p.x-prev.x,p.y-prev.y)
  else stage.rotate(p.x-prev.x,p.y-prev.y)
  crop()
})
for(const evt of ['pointerup','pointercancel','lostpointercapture'])canvas.addEventListener(evt,e=>touches.delete(e.pointerId))
canvas.addEventListener('wheel',e=>{
  if(!stage||busy)return
  e.preventDefault()
  const p=where(e)
  stage.scaleBy(Math.exp(-Math.min(400,Math.max(-400,e.deltaY*(e.deltaMode===1?18:1)))*.0018),p.x,p.y)
  crop()
},{passive:false})
canvas.addEventListener('dblclick',reset)
document.addEventListener('keydown',e=>{
  if(note.open||e.altKey||e.ctrlKey||e.metaKey)return
  const k=e.key
  if(e.target===canvas&&stage&&!busy){
    const deltas={ArrowLeft:[26,0],ArrowRight:[-26,0],ArrowUp:[0,22],ArrowDown:[0,-22]}
    if(deltas[k]){
      e.preventDefault()
      if(e.shiftKey)stage.scaleBy(1,0,0,...deltas[k])
      else stage.rotate(...deltas[k])
      crop();return
    }
    if(k==='Home'){e.preventDefault();reset();return}
    if(k==='+'||k==='='){e.preventDefault();fitZoom(1.24);return}
    if(k==='-'||k==='_'){e.preventDefault();fitZoom(1/1.24);return}
  }
  if(k==='ArrowRight'||k==='ArrowLeft'){
    e.preventDefault()
    const i=(index+(k==='ArrowRight'?1:-1)+catalog.length)%catalog.length
    moveTo(i)
    if(e.target.closest('nav'))nav[i].focus({preventScroll:true})
  }
  if(/^[1-7]$/.test(k))moveTo(Number(k)-1)
})
document.addEventListener('visibilitychange',()=>{if(!document.hidden)invalidate()})
new ResizeObserver(()=>{
  cancelAnimationFrame(resizeFrame)
  resizeFrame=requestAnimationFrame(resize)
}).observe(screen)
canvas.addEventListener('webglcontextlost',e=>{e.preventDefault();useStills()})
try{
  if(window.WebGL2RenderingContext&&canvas.getContext('webgl2',{alpha:true,antialias:true,powerPreference:'low-power'})){
    stage=new Stage(canvas)
    stage.motionQuery.addEventListener?.('change',e=>pause(e.matches))
  }
}catch(e){stage=null}
select(fromHash())
