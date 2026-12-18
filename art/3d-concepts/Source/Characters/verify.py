"""Interaction checks and contact sheet captures at mobile and desktop dimensions."""
from playwright.sync_api import sync_playwright
from pathlib import Path
import os
port=int(os.getenv("RH_PORT", "3000"))
import sys,json,http.client,socket,zipfile,struct
names=['Torven','Varr','Eldra','Moss','Solvi']
for name in names:
 glb=Path('site/'+name+'.glb').read_bytes()
 header=struct.unpack_from('<4sIII',glb)
 assert header[0:3]==(b'glTF',2,len(glb))
 j=json.loads(glb[20:20+header[3]])
 print(name,len(j['nodes']),sum(j['accessors'][m['primitives'][0]['indices']]['count']//3 for m in j['meshes']),len(glb),flush=True)
Path("frames").mkdir(exist_ok=True)
offline='offline' in sys.argv
errors=[]
if not offline:
 ip=sys.argv[1] if len(sys.argv)>1 else '127.0.0.1'
 print('Testing',ip)
 con=http.client.HTTPConnection(ip,port)
 for f in ['','main.js','style.css']+[name+'.glb' for name in names]:
  con.request('GET','/'+f);r=con.getresponse()
  assert r.status==200 and r.read()==(Path('site')/(f or 'index.html')).read_bytes()
with sync_playwright() as pw:
 b=pw.chromium.launch(executable_path='/usr/bin/chromium',args=['--no-sandbox','--use-angle=swiftshader','--enable-unsafe-swiftshader'])
 def openpage(w,h,touch=True):
  p=b.new_page(viewport=dict(width=w,height=h),device_scale_factor=1,has_touch=touch,is_mobile=touch,accept_downloads=True,offline=offline,reduced_motion='reduce')
  p.on('pageerror',lambda e:errors.append(str(e)))
  p.on('console',lambda m:errors.append(m.text[:200]) if m.type=='error' else None)
  if offline:p.set_content(Path('RogueHalla.html').read_text())
  else:p.goto(f'http://127.0.0.1:{port}/')
  return p
 def waitHero(p,name):
  p.wait_for_function('n=>document.querySelector("h1").textContent===n && document.querySelector(".loading").hidden && document.querySelector("canvas").style.display==="block"',arg=name,timeout=18000)
  p.wait_for_timeout(220)
 p=openpage(390,844)
 waitHero(p,'Torven')
 for i in [0,4,3,2,1]:
  name=names[i]
  if i!=0:p.locator('[data-name="'+name+'"]').tap()
  waitHero(p,name)
  p.screenshot(path='frames/'+name+'-phone.png')
  skill=p.locator('#skill')
  assert skill.is_visible()==(i in [1,3,4])
  if skill.is_visible():
   assert skill.get_attribute('aria-pressed')=='false'
   skill.tap()
   assert skill.get_attribute('aria-pressed')=='true'
   p.wait_for_timeout(350)
   p.screenshot(path='frames/'+name+'-active.png')
   skill.tap()
  with p.expect_download() as d:p.locator('.download').tap()
  assert d.value.path().read_bytes()==Path('site/'+name+'.glb').read_bytes()
  print('Downloaded',name,flush=True)
 p.locator('.compareButton').tap()
 p.screenshot(path='frames/phone-lineup.png')
 p.locator('#grey').tap()
 assert p.locator('#grey').get_attribute('aria-pressed')=='true'
 p.screenshot(path='frames/phone-grey.png')
 p.locator('#shape').tap()
 assert p.locator('#grey').get_attribute('aria-pressed')=='false'
 p.screenshot(path='frames/phone-shapes.png')
 p.locator('.compare button').last.tap()
 waitHero(p,'Solvi')
 for i in [1,2,0]:
  button=p.locator('[data-view="'+str(i)+'"]');button.tap()
  assert button.get_attribute('aria-pressed')=='true'
  p.wait_for_timeout(620);p.screenshot(path='frames/view'+str(i)+'.png')
 c=p.context.new_cdp_session(p)
 def touch(k,*points):
  c.send('Input.dispatchTouchEvent',{'type':'touch'+k,'touchPoints':[dict(x=x,y=y,id=i) for i,(x,y) in enumerate(points)]})
 touch('Start',(305,406));touch('Move',(130,400));touch('End')
 p.wait_for_timeout(450)
 before=p.screenshot()
 touch('Start',(150,300),(230,400));touch('Move',(111,210),(270,461));touch('End')
 p.wait_for_timeout(450)
 assert len(set([before,p.screenshot(),Path('frames/view0.png').read_bytes()]))==3
 p.locator('#reset').tap();p.locator('#spin').tap()
 assert p.locator('#spin').get_attribute('aria-pressed')=='true'
 p.locator('#spin').tap();p.close()
 if not offline:
  p=openpage(1260,792,False);waitHero(p,'Torven')
  p.screenshot(path='frames/computer.png')
  p.locator('.compareButton').click();p.screenshot(path='Lineup.png')
  p.locator('#shape').click();p.screenshot(path='Silhouettes.png');p.close()
 b.close()
assert not errors,errors
print('Verified 5 heroes, gallery, cameras, controls, downloads, offline='+str(offline))
