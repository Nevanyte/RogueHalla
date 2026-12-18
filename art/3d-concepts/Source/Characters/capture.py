"""Capture the actual hand-built meshes in a separate Chromium renderer."""
from playwright.sync_api import sync_playwright
import base64,sys,subprocess
from pathlib import Path
import os
port=int(os.getenv("RH_PORT", "3000"))
reference=os.getenv("RH_BASELINE")
import json
shots=Path('frames');shots.mkdir(exist_ok=True)
names=['Torven','Varr','Eldra','Moss','Solvi']
def save(uri,path):
 Path(path).write_bytes(base64.b64decode(uri.split(',')[1]))
with sync_playwright() as playwright:
 source=Path('main.js').read_text()+Path('cards.js').read_text()
 js=subprocess.check_output(['./node_modules/.bin/esbuild','--bundle','--minify','--loader=js'],input=source.encode())
 b=playwright.chromium.launch(executable_path='/usr/bin/chromium',args=['--no-sandbox','--use-angle=swiftshader','--enable-unsafe-swiftshader'])
 p=b.new_page(viewport={'width':420,'height':800},is_mobile=True,has_touch=True,reduced_motion="reduce")
 p.on('pageerror',lambda e:print('page error',e))
 p.route('**/main.js*',lambda r:r.fulfill(body=js,content_type='application/javascript'))
 p.route('**/*.webp*',lambda r:r.fulfill(status=204))
 if reference:
  # Freeze the same camera and animation state on a previous export.
  from urllib.parse import urlsplit
  p.route("**/*.glb*", lambda route: route.fulfill(
   path=str(Path(reference) / Path(urlsplit(route.request.url).path).name),
   content_type="model/gltf-binary"))
 p.route('**/grain.svg',lambda r:r.fulfill(status=204))
 p.route('**/scorch.svg',lambda r:r.fulfill(status=204))
 for name in sys.argv[1:] or names:
  i=names.index(name)
  p.goto(f'http://127.0.0.1:{port}/?n='+name+'#'+name.lower())
  p.wait_for_function('document.querySelector(".loading").hidden && document.querySelector("canvas").style.display==="block"',timeout=16000)
  def render(*args):
   return p.evaluate('reviewFrame(...'+json.dumps(args)+')')
  yaw=[.17,-.17,.21,.12,-.13][i]
  center=[1.781,1.595,1.598,1.393,1.831][i]
  scale=[.723,.46,.435,.567,.59][i]
  if reference:
   save(render(yaw,.09,1.147,2.463,0,684,856),'site/'+name+'-before.png')
   print('reference',name,flush=True)
   continue
  save(render(yaw,.05,center,scale,0,160,160,'icon'),'site/'+name+'.webp')
  save(render(yaw,.09,1.147,2.463,0,684,856),'site/'+name+'.png')
  save(render(yaw,.02,center-.077,scale*1.6,0,510,495),shots/(name+'-face.png'))
  save(render(yaw+.81,.18,1.116,2.55,0,426,530),shots/(name+'-side.png'))
  save(render(yaw+3.14,.14,1.129,2.52,0,425,530),shots/(name+'-back.png'))
  save(render(.29,.8727,1.03,2.31,0,352,382),shots/(name+'-arena.png'))
  save(render(.07,.09,1.125,2.49,0,246,322,'shape'),shots/(name+'-shape.png'))
  if i in (1,4):
   p.locator('#skill').tap()
   save(render(yaw,.09,1.14,2.51,0,530,665),shots/(name+'-skill.png'))
  print('verified',name,flush=True)
 b.close()
