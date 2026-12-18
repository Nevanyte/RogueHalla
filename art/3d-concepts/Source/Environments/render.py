"""Make portraits from the seven real-time environments, including 50° and hero detail."""
import base64,os,sys,json,subprocess
from pathlib import Path
from playwright.sync_api import sync_playwright
from urllib.parse import urlparse
ledger=json.loads(Path('ledger.json').read_text())
names=[o["id"] for o in ledger]
code="""import {Stage} from './stage'
import ledger from './ledger.json'
let s=new Stage(document.querySelector('canvas'),true)
window.select=async id=>{
 await s.choose(ledger.find(o=>o.id===id))
 s.time.value=1.927
}
window.pic=async ([mode,width,height,fmt,tog])=>{
 s.size(width,height,1)
 if(tog>=0)s.setAction(tog===1,false)
 await s.view(mode)
 if(tog>=0)s.setAction(tog===1,false)
 s.draw()
 return s.renderer.domElement.toDataURL('image/'+fmt,.966)
}
"""
script=subprocess.check_output(['./node_modules/.bin/esbuild','--bundle','--minify','--loader=js'],input=code.encode())
review='--review' in sys.argv
args=[n for n in sys.argv[1:] if n in names]
errors=[]
with sync_playwright() as pw:
    b=pw.chromium.launch(executable_path=os.getenv('CHROMIUM','/usr/bin/chromium'),args=['--no-sandbox','--use-angle=swiftshader','--enable-unsafe-swiftshader'])
    p=b.new_page(viewport={'width':900,'height':750},offline=True,reduced_motion='reduce')
    p.on('pageerror',lambda e:errors.append(str(e)))
    p.on('console',lambda m:errors.append(m.text[:1900]) if m.type=='error' else None)
    def serve(r):
        path=urlparse(r.request.url).path
        if path=='/':r.fulfill(body='<style>body{margin:0;background:linear-gradient(169deg,#dfe9e6,#fffaf1 73%,#f6f1e4)}canvas{display:block}</style><canvas></canvas>',content_type='text/html')
        elif path.endswith('.glb'):r.fulfill(path=Path('site'+path).resolve(),content_type='model/gltf-binary')
        else:r.fulfill(status=204)
    p.route('https://gallery.invalid/**',serve)
    p.goto('https://gallery.invalid/')
    p.add_script_tag(content=script.decode())
    for name in args or names:
        p.evaluate('n=>select(n)',name)
        tasks=[('folio',900,750,'png',-1,'work/'+name+'-paint.png'),('hero',740,618,'png',-1,'work/'+name+'-near.png')] if review else [
           ('folio',1500,1250,'png',-1,'shots/'+name+'.png'),
           ('folio',948,858,'webp',-1,'site/plates/'+name+'.webp'),
           ('folio',192,175,'webp',-1,'site/thumb/'+name+'.webp'),
           ('hero',1112,916,'webp',-1,'site/plates/'+name+'-hero.webp'),
           ('arena',1080,950,'webp',-1,'site/plates/'+name+'-arena.webp'),
           ('folio',1138,962,'webp',0 if name=='Coffer' else 1,'site/plates/'+name+'-detail.webp')]
        for mode,w,h,mime,action,path in tasks:
            uri=p.evaluate('args=>pic(args)',[mode,w,h,mime,action])
            if errors:raise RuntimeError(errors[:2])
            if review:
                p.set_viewport_size(dict(width=w,height=h));p.screenshot(path=path)
            else:Path(path).write_bytes(base64.b64decode(uri.split(',')[1]))
        print(name,'OK',flush=True)
    b.close()

