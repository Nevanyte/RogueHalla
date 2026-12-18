"""Same-scale 50° hero checks and the two moving state pairs. All images use the meshes."""
from pathlib import Path
import subprocess, json, os
from urllib.parse import urlparse
from playwright.sync_api import sync_playwright
catalog=json.loads(Path('catalog.json').read_text())
js="""import {Stage} from './stage'
import rows from './ledger.json'
let s=new Stage(document.querySelector('canvas'),true)
s.paused=true
window.draw=async index=>{
  window.worldFiles=index===-2 ? {'Sanctum.glb':'/old-hall.glb'} : index<0 ? {'Scorch.glb':'/old.glb'} : {}
  if(index<0)index=index===-2?4:1
  const c=rows[index]
  await s.choose(c)
  await s.view('hero')
  s.mode='arena'
  s.setCover(c.id==='Scorch'?0:1)
  s.size(680,512,1)
  s.pitch=50*Math.PI/180
  s.yaw=0
  s.span=6.26
  const [x,y,z]=c.place
  s.target.set(x,y+.84,z)
  s.time.value=1.927
  s.draw();s.draw()
  const url=s.renderer.domElement.toDataURL('image/png')
  // The same crop is sampled with and without the hero. Compute the median
  // absolute display-value difference inside the projected outer contour.
  const gl=s.renderer.getContext()
  const read=()=>{
    s.draw()
    const out=new Uint8Array(680*512*4)
    gl.readPixels(0,0,680,512,gl.RGBA,gl.UNSIGNED_BYTE,out)
    return out
  }
  const full=read()
  s.visitor.visible=false
  const empty=read()
  s.visitor.visible=true;s.root.visible=s.rim.visible=false;s.visitor.children[1].visible=false
  const mask=read()
  const Y=(data,j)=>.2126*data[j]+.7152*data[j+1]+.0722*data[j+2]
  const edges=[]
  for(let j=0;j<mask.length;j+=4){
    if(mask[j+3]<250)continue
    if([8,-8,5440,-5440].some(d=>mask[j+d+3]<.5))edges.push(Math.abs(Y(full,j)-Y(empty,j)))
  }
  edges.sort((a,b)=>a-b)
  return [url,edges[Math.floor(edges.length*.5)],edges.length]
}
"""
script=subprocess.check_output(['./node_modules/.bin/esbuild','--bundle','--minify','--loader=js'],input=js.encode())
out=Path('work')
out.mkdir(exist_ok=True)
with sync_playwright() as pw:
    b=pw.chromium.launch(executable_path=os.getenv('CHROMIUM','/usr/bin/chromium'),args=['--no-sandbox','--use-angle=swiftshader','--enable-unsafe-swiftshader'])
    p=b.new_page(viewport=dict(width=1700,height=1048),device_scale_factor=1.28,offline=True)
    faults=[];p.on('pageerror',lambda e:faults.append(str(e)))
    def serve(r):
        path=urlparse(r.request.url).path
        if path=='/old.glb':r.fulfill(path=Path('work/Scorch-before.glb').resolve(),content_type='model/gltf-binary')
        elif path=='/old-hall.glb':r.fulfill(path=Path('work/Sanctum-before.glb').resolve(),content_type='model/gltf-binary')
        elif path=='/':r.fulfill(body='<canvas></canvas><article></article>',content_type='text/html; charset=utf-8')
        else:
            file=Path('site'+path).resolve()
            assert file.is_relative_to(Path('site').resolve())
            if file.is_file():r.fulfill(path=file)
            else:r.fulfill(status=204)
    p.route('https://field.invalid/**',serve)
    p.goto('https://field.invalid/')
    p.add_script_tag(content=script.decode())
    p.add_style_tag(content="""
    *{box-sizing:border-box}body{margin:0;background:#fbf7ed;color:#302c29;font:16px Arial,sans-serif}
    canvas{display:none}article{position:relative;width:1700px;height:1048px;padding:34px 55px 24px;background:linear-gradient(167deg,#e7eee5 0%,#fbf7ed 32%,#fffaf3 69%,#efe6d6)}
    header{display:flex;align-items:center;gap:31px;margin-bottom:27px}
    header img{width:33px}
    .brand{display:flex;align-items:center;gap:11px;letter-spacing:.147em;font:bold 21px Georgia,serif}
    b{height:1px;background:#ae8b57aa;flex:1}
    h1,h2,p,figure{margin:0;font-weight:400}
    h1{font:italic 47px Georgia,serif;letter-spacing:-1px}
    h2{font:31px Georgia,serif;text-align:center;letter-spacing:-.9px;margin:8px 0 4px}
    .k{font-size:13px;letter-spacing:.13em;color:#745636;text-transform:uppercase;font-weight:600}
    .grid{display:grid;grid-template-columns:repeat(5,minmax(0,1fr));gap:15px}
    figure{text-align:center}
    figure img{display:block;width:100%;height:226px;object-fit:cover}
    figure .k{color:var(--ink);display:block;margin-bottom:17px;font-size:12px}
    .gray{filter:grayscale(1)}
    .section{display:flex;align-items:center;justify-content:space-between;gap:23px;margin:27px 0 3px;font:italic 20px Georgia,serif;color:#574835}
    .steps{display:grid;grid-template-columns:repeat(4,minmax(0,1fr));gap:20px}
    .steps img{display:block;width:100%;height:236px;object-fit:contain;position:relative}
    .steps div{position:relative;text-align:center}
    .steps div:before{content:'';position:absolute;inset:5% 0 10%;background:radial-gradient(closest-side,#dfcba68c,transparent)}
    .steps span{font:21px Georgia,serif;letter-spacing:.01em;color:#4a4134}
    """)
    results=[p.evaluate('i=>draw(i)',i) for i in range(5)]
    images=[r[0] for r in results]
    values={catalog[i]['hero']:[round(r[1],2),r[2]] for i,r in enumerate(results)}
    if Path('work/Scorch-before.glb').exists():
        before=p.evaluate('i=>draw(i)',-1)
        values['Eldra before']=[round(before[1],2),before[2]]
    if Path('work/Sanctum-before.glb').exists():
        before=p.evaluate('i=>draw(i)',-2)
        values['Solvi before']=[round(before[1],2),before[2]]
    print('Median grayscale edge differences (8-bit levels) and sample counts',values,flush=True)
    (out/'values.json').write_text(json.dumps(values))
    html='<header><div class="brand"><img src="mark.svg">ROGUEHALLA</div><b></b><h1>At the game angle</h1><b></b><div class="k">50° &nbsp; · &nbsp; Equal scale</div></header><div class="grid">'
    for i,(entry,url) in enumerate(zip(catalog,images)):
        html+=f'<figure style="--ink:#{entry["ink"]}"><img alt="" src="{url}"><h2>{entry["hero"]}</h2><span class="k">{entry["zone"]}</span><img alt="" class="gray" src="{url}"></figure>'
    html+='</div><div class="section"><span class="k">Two moving models</span><b></b>Open and closed poses at the same angle within each pair</div><div class="steps">'
    for k,caption in [('Coliseum','Open · Through traffic'),('Coliseum-detail','Sealed · Patience expires'),('Coffer-detail','Closed · Five guilds'),('Coffer','Open · Three choices')]:
        html+=f'<div><img src="plates/{k}.webp" alt=""><span>{caption}</span></div>'
    html+='</div>'
    p.evaluate('s=>document.querySelector("article").innerHTML=s',html)
    p.evaluate('Promise.all(Array.from(document.images,i=>i.decode()))')
    p.screenshot(path='Readability.jpg',quality=96)
    p.add_style_tag(content='article{transform-origin:top left;transform:scale(.62)}')
    p.screenshot(path='work/scale-proof.png',scale='css',clip=dict(x=0,y=0,width=1054,height=650))
    assert not faults,faults
    print('Rendered five color and grayscale pairs and four mechanical states.')
    b.close()
