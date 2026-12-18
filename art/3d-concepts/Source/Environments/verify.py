"""Check the user-facing 3D gallery, touch gestures and downloadable models.
Pass 'offline' for the single-file guide, or set GALLERY_URL for a local web server.
"""
import os,json,sys,hashlib,urllib.parse,urllib.request
from pathlib import Path
from playwright.sync_api import sync_playwright
o=Path('work');o.mkdir(exist_ok=True)
offline='offline' in sys.argv
base=os.getenv('GALLERY_URL','http://127.0.0.1:3000/world/')
web=Path('site');entries=json.loads(Path('catalog.json').read_text())
prefix='offline-' if offline else ''
faults=[]
if not offline:
 for f in sorted(web.rglob('*')):
    if f.is_file():
        url=base+str(f.relative_to(web))
        with urllib.request.urlopen(url,timeout=10) as r:
            assert r.status==200 and r.read()==f.read_bytes(),url
 with urllib.request.urlopen(base) as r:assert r.read()==(web/'index.html').read_bytes()
 print('Matched the entire site to the files on disk.',flush=True)
def test():
 with sync_playwright() as pw:
  browsers=pw.chromium.launch(executable_path=os.getenv('CHROMIUM','/usr/bin/chromium'),args=['--no-sandbox','--use-angle=swiftshader','--enable-unsafe-swiftshader'])
  def load(w,h,anchor='',plates=False,touch=True,animate=False):
    p=browsers.new_page(viewport=dict(width=w,height=h),is_mobile=touch,has_touch=touch,device_scale_factor=1,accept_downloads=True,reduced_motion='no-preference' if animate else 'reduce',offline=offline)
    p.set_default_timeout(25000)
    p.on('pageerror',lambda e:faults.append(str(e)))
    p.on('console',lambda m:faults.append(m.text[:480]) if m.type=='error' else None)
    if plates:p.add_init_script('delete window.WebGL2RenderingContext;')
    if offline:
        def serve(r):
            if r.request.url.split("#")[0]=='https://offline.invalid/':r.fulfill(path=Path('RogueHalla-Field-Guide.html').resolve(),content_type='text/html')
            else:
                faults.append('Remote request from standalone '+r.request.url[:80]);r.abort()
        p.route('https://offline.invalid/**',serve)
        p.goto('https://offline.invalid/'+anchor,timeout=60000)
    else:p.goto(base+anchor)
    p.wait_for_selector('body[data-ready=true]')
    assert p.locator('body').get_attribute('data-render')==('plates' if plates else 'model')
    return p
  def choose(p,row):
    i=row['id'];p.locator('button[data-id="'+i+'"]').tap()
    p.wait_for_selector('body[data-ready=true][data-selected="'+i+'"]')
    assert p.locator('h1').inner_text()==row['title']
    assert p.locator('nav button[aria-current=true]').get_attribute('data-id')==i
  def shot(p,t,canvas=False):
    p.wait_for_timeout(140)
    data=p.locator('#window').screenshot() if canvas else p.screenshot()
    (o/(prefix+t+'.png')).write_bytes(data)
    return hashlib.sha256(data).hexdigest()
  def ctrl(p,k):
    p.locator('[data-mode="'+k+'"]'+('[aria-pressed]' if k else '')).tap()
    p.wait_for_selector('body[data-ready=true][data-mode="'+k+'"]')
  def download(p,c):
    with p.expect_download() as dl:p.locator('header .save').tap()
    name=c['id']+'.glb'
    assert dl.value.suggested_filename==name and dl.value.path().read_bytes()==(web/name).read_bytes(),name
  def press(p,b):
    p.locator('#'+b).tap()
    p.wait_for_selector('body:not([data-moving])')
  p=load(390,844)
  assert len(p.locator('nav button').all())==7
  for row in entries:
    i=row['id']
    if i!='Warren':choose(p,row)
    p.wait_for_selector('canvas:visible')
    ctrl(p,'folio')
    assert p.locator('#toggle').inner_text().strip()==row['undo' if i=='Coffer' else 'toggle']
    assert p.evaluate('document.body.scrollWidth==innerWidth && document.body.scrollHeight==innerHeight')
    a=shot(p,'phone-'+i,True)
    download(p,row)
    press(p,'toggle')
    assert p.locator('#toggle').inner_text().strip()==row['toggle' if i=='Coffer' else 'undo']
    b=shot(p,'toggle-'+i,True)
    assert a!=b,i
    press(p,'toggle')
    d=shot(p,'restore-'+i,True)
    assert a==d,('restore mismatch',i)
    ctrl(p,'arena')
    e=shot(p,'top-'+i,True)
    ctrl(p,'hero')
    f=shot(p,'scale-'+i,True)
    assert len({a,b,e,f})==4,i
    ctrl(p,'folio')
    p.locator('#read').tap()
    assert p.locator('dialog').is_visible()
    assert p.locator('#notesTitle').inner_text()==row['title']
    if i in ['Warren','Coffer']:shot(p,'notes-'+i)
    print('Passed',i,'including download, framing, two states, notes scroll',p.locator('dialog').evaluate('d=>d.scrollHeight-d.clientHeight'),flush=True)
    p.locator('#close').tap()
    assert not p.locator('dialog').is_visible()
  press(p,'gray');assert p.locator('#gray').get_attribute('aria-pressed')=='true'
  assert 'grayscale' in p.locator('#window').evaluate('w=>getComputedStyle(w).filter')
  shot(p,'mono')
  press(p,'gray')
  c=p.context.new_cdp_session(p)
  def touch(k,*points):
    c.send('Input.dispatchTouchEvent',{'type':'touch'+k,'touchPoints':[dict(x=x,y=y,id=i) for i,(x,y) in enumerate(points)]})
  a=shot(p,'gesture-a',True)
  touch('Start',(288,350));touch('Move',(195,408));touch('End')
  b=shot(p,'gesture-b',True)
  touch('Start',(150,300),(230,400));touch('Move',(133,225),(271,439));touch('End')
  d=shot(p,'gesture-c',True)
  touch('Start',(150,300),(230,400));touch('Move',(112,270),(192,370));touch('End')
  e=shot(p,'gesture-d',True)
  press(p,'reset')
  f=shot(p,'gesture-reset',True)
  assert len({a,b,d,e})==4 and a==f,('gestures',a,b,d,e,f)
  print('Touch rotate, pinch, pan, reset and grayscale passed.',flush=True)
  p.close()
  if not offline:
    p=load(1280,750,'#gallows',False,False)
    assert p.locator('body').get_attribute('data-selected')=='Gallows'
    p.locator('#plus').click();p.locator('#minus').click()
    p.locator('canvas').focus();p.keyboard.press('ArrowRight')
    assert 'cropped' in p.locator('#window').get_attribute('class')
    p.keyboard.press('Home')
    assert 'cropped' not in p.locator('#window').get_attribute('class')
    p.keyboard.press('4')
    p.wait_for_selector('body[data-selected=Rime][data-ready=true]')
    shot(p,'computer')
    p.locator('#read').click();p.keyboard.press('Escape')
    assert not p.locator('dialog').is_visible()
    p.keyboard.press('ArrowLeft')
    p.wait_for_selector('body[data-selected=Gallows][data-ready=true]')
    p.go_back()
    p.wait_for_selector('body[data-selected=Rime][data-ready=true]')
    p.close()
    p=load(375,812,'#coliseum',False,True,True)
    assert p.locator('#motion').get_attribute('aria-label')=='Pause motion'
    p.locator('#toggle').tap()
    p.wait_for_selector('body:not([data-moving])')
    assert p.locator('#toggle').inner_text()=='Open gates'
    press(p,'motion')
    before=shot(p,'sealed-live',True)
    press(p,'toggle')
    assert before!=shot(p,'open-live',True)
    choose(p,entries[-1])
    press(p,'motion')
    press(p,'toggle')
    press(p,'motion')
    assert p.locator('#toggle').inner_text()=='Open chest'
    assert shot(p,'closed-live',True)==shot(p,'closed-still',True)
    p.close()
    print('Keyboard controls, history, motion pause and both animation clips passed.',flush=True)
  p=load(360,690,'#scorch',True)
  for row in entries:
    choose(p,row)
    for k in ['hero','arena','folio']:
        ctrl(p,k)
        p.wait_for_function("document.querySelector('.still').naturalWidth>0")
    press(p,'toggle')
    assert '-detail.webp' in p.locator('.still').get_attribute('src') or offline
    p.wait_for_function("document.querySelector('.still').naturalWidth>0")
  shot(p,'no-webgl')
  p.close();browsers.close()
  print('All fallback plates passed.',flush=True)
try:test()
finally:
 if faults: print('Browser errors',faults[:8])
 assert not faults,faults[:5]
print('PASS',prefix or 'cloud')

