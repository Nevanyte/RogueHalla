"""Exercise the before/after, grayscale, pigment selection and 3D handoff."""
from pathlib import Path
from playwright.sync_api import sync_playwright
import os,sys
from compare import heroes
from pigments import PALETTES

port=int(os.getenv("RH_PORT","3000"))
offline='offline' in sys.argv
url='https://offline.invalid/Palette.html' if offline else f'http://127.0.0.1:{port}/palette.html'
errors=[]
Path('frames').mkdir(exist_ok=True)
with sync_playwright() as pw:
    b=pw.chromium.launch(executable_path='/usr/bin/chromium',args=['--no-sandbox','--use-angle=swiftshader','--enable-unsafe-swiftshader'])
    p=b.new_page(viewport={'width':390,'height':844},is_mobile=True,has_touch=True,offline=offline,reduced_motion="reduce")
    p.on('pageerror',lambda e:errors.append(str(e)))
    p.on('console',lambda m:errors.append(m.text[:220]) if m.type=='error' else None)
    if offline:
        # Supply just the local documents to an offline tab. Every other resource
        # must be embedded, including all models, swatches and comparison images.
        def document(file):
            payload=Path(file).read_bytes()
            return lambda route:route.fulfill(body=payload,content_type='text/html; charset=utf-8')
        for file in ('Palette.html','RogueHalla.html'):
            p.route('https://offline.invalid/'+file,document(file))
    p.goto(url)
    p.evaluate("Promise.all(Array.from(document.images,i=>i.decode()))")
    assert p.locator('figure:visible').count()==1
    assert p.locator('.current').get_attribute('data-hero')=='Torven'
    for name,faction,ink,tint,stops in heroes:
        p.locator('[data-pick="'+name+'"]').tap()
        p.wait_for_selector('figure.current[data-hero="'+name+'"]')
        assert p.locator('#open').get_attribute('href').endswith('#'+name.lower())
        assert p.locator('.current .after').is_visible() and not p.locator('.current .before').is_visible()
        shot=p.screenshot(path='frames/'+name+'-check.png')
        p.locator('#prev').tap()
        assert p.locator('.current .before').is_visible() and not p.locator('.current .after').is_visible()
        assert p.screenshot()!=shot
        p.locator('#gray').tap()
        assert p.locator('.group').evaluate('e=>getComputedStyle(e).filter')=='grayscale(1)'
        p.locator('#final').tap()
        p.locator('#gray').tap()
        assert p.screenshot()==shot
        material,idx=stops[2]
        a,before,after=next(r for r in PALETTES[name] if r[0]==material)
        p.locator('.current .colors button').nth(2).tap()
        sample=p.locator('#readout').text_content()
        assert material in sample and before.split()[idx].upper() in sample and after.split()[idx].upper() in sample,sample
        if name=='Moss':p.screenshot(path='frames/Moss-swatch.png')
        p.locator('.current .colors button').nth(2).tap()
        assert p.locator('#readout').text_content().startswith('Select')
        print(name,sample,flush=True)
    for w,h in [(320,568),(375,667),(412,915),(768,1024),(844,390),(1366,800)]:
        p.set_viewport_size({'width':w,'height':h})
        p.wait_for_timeout(100)
        assert p.evaluate('document.documentElement.scrollWidth <= innerWidth')
        assert p.evaluate('document.body.scrollHeight <= innerHeight')
        assert p.locator('figure:visible').count()==(1 if h>w else 5)
        p.screenshot(path='frames/compare-'+str(w)+'.png')
        print(w,h,p.evaluate("document.body.scrollHeight"))
    p.set_viewport_size({'width':390,'height':844})
    p.locator('#open').tap()
    p.wait_for_function('document.querySelector("h1").textContent==="Solvi" && document.querySelector(".loading").hidden && document.querySelector("canvas").style.display==="block"',timeout=20000)
    assert not errors,errors
    print("Verified comparison page. Offline =",offline)
    b.close()
