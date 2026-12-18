"""Typeset the art board and seven field notes from the actual mesh renders.
All resources are local. No Internet, generative art, or image retouching.
"""
from pathlib import Path
import json,os,sys,base64,html,urllib.parse,mimetypes
from playwright.sync_api import sync_playwright
root=Path.cwd()
pages=json.loads(Path('catalog.json').read_text())
horizon=(root/'site/hills.svg').read_text()
logo='<img class="mark" alt="" src="/site/mark.svg">'
palettes=[
 '242d37 704638 287070 80b75d ffc931',
 '31283e 755161 c53523 ff942f fff2a2',
 '21213c 564863 97899b b995c2 e3ba71',
 '213450 387068 51d1e4 92eff5 e5f2f3',
 '173e4a 408484 efbc57 f8b8b6 fff7e2',
 '223143 a12737 2d8091 b99069 f6d891',
 '101d2e 1b7476 985233 b32732 f4ce77',
]
def stroke(index):
    pieces=[]
    for i,c in enumerate(palettes[index].split()):
        pieces.append(f'<g fill="#{c}" transform="translate({i*35+1} {3 if i%2 else 0}) rotate({(i-2)*1.7})"><path d="M2 4 9 2 19 3 29 1 30 9 31 15 28 23 23 22 9 26 9 24 2 26 3 21 0 16 2 11 0 12Z"/><path d="M2 27 25 24 11 27Z M0 6 1 2 12 2Z" opacity=".52"/></g>')
    return '<svg viewBox="0 0 181 33" class="strokes">'+''.join(pieces)+'</svg>'
def attrs(p):
    return 'style="'+';'.join('--'+key+':#'+p[key] for key in ['ink','mist','sky','gold','wash'])+'"'
def common(title,width,height):
    return f'<!doctype html><html lang="en"><head><title>RogueHalla · {title}</title><meta charset="utf-8"><style>@page{{size:{width}px {height}px;margin:0}}'+"""
*{box-sizing:border-box}
body{margin:0;background:#faf6ea;color:#302d29;font:16px Arial,sans-serif;-webkit-print-color-adjust:exact;print-color-adjust:exact}
h1,h2,h3,p,figure,hr{margin:0}
h1,h2{font-weight:400;line-height:1;font-family:Georgia,'Times New Roman',serif;letter-spacing:-.035em}
.stamp{display:flex;align-items:center;gap:11px;font:600 21px Georgia,serif;text-transform:uppercase;letter-spacing:.155em;color:#342a26}
.mark{width:34px}
.rule{display:inline-block;height:1px;flex:1;background:#bf9b5fa1;position:relative}
.rule:after,.diamond{content:"";width:7px;height:7px;background:#b58d4e;transform:rotate(45deg);display:inline-block}
.rule:after{position:absolute;right:0;top:-3.3px}
.grain{position:absolute;inset:0;background:url('/site/grain.svg');mix-blend-mode:multiply;opacity:.087;pointer-events:none}
.frieze{position:absolute;inset:0;background:linear-gradient(180deg,#375c5b,#4b6952);mask:url('/site/hills.svg') center /100% 100% no-repeat;opacity:.122}
.chapter,h3,figcaption{font:600 14px/1.32 Arial,sans-serif;letter-spacing:.157em;text-transform:uppercase;color:var(--ink,#675739)}
.crest{display:flex;align-items:center;justify-content:space-between;gap:29px}
.plate{isolation:isolate;position:relative;overflow:hidden}
.plate header{position:absolute;display:flex;align-items:center;gap:32px}
.plate main{position:absolute;display:flex;flex-direction:column}
.plate section{display:flex;align-items:stretch;justify-content:center;position:relative}
.plate article{display:grid;grid-template-rows:minmax(0,1fr) auto;justify-items:center}
.portrait{position:relative;display:flex;align-items:center;justify-content:center;min-height:0;min-width:0;width:100%;height:100%}
.portrait img{display:block;max-width:100%;max-height:100%;width:100%;height:100%;object-fit:contain;position:relative}
.portrait::before{content:"";position:absolute;inset:-3% -5%;background:radial-gradient(ellipse closest-side,var(--wash) 10%,transparent);opacity:.52}
.portrait::after{content:"";position:absolute;inset:0;z-index:-1;background:radial-gradient(closest-side,#fffdf0c2,transparent)}
.signature{display:grid;justify-items:center;gap:8px}
.signature h2{font-size:37px;line-height:1.08;font-weight:400;color:color-mix(in srgb,var(--ink) 15%,#232423)}
.signature .chapter{display:flex;align-items:center;gap:11px;font-size:13px;letter-spacing:.138em}
.signature em{opacity:.6;font-weight:500;font-style:normal}
hr{border:none;border-top:1px solid #93683057}
.signature .diamond{width:5px;height:5px;background:var(--gold)}
"""
def board(section):
    width,height=1730,1150
    text=common('Seven environment studies',width,height)+"""
.plate{width:1730px;height:1150px;background:radial-gradient(ellipse at 52% 50%,#fffdf5 7%,transparent 82%),linear-gradient(153deg,#e3ece4,#fcf8ed 38%,#fbf5ea 80%,#f2e5d5)}
.plate header{top:39px;left:72px;right:72px}
.plate header h1{font-size:55px;letter-spacing:-.037em;font-style:italic}
.plate header .chapter{font-size:13px;color:#635941}
.plate main{inset:128px 29px 65px;gap:29px}
.plate section:first-child{height:49%;gap:17px}
.plate section:last-child{height:46%;gap:6px}
.plate section:first-child article{width:31.15%}
.plate section:last-child article{width:24.3%}
.plate section:last-child .signature h2{font-size:34px}
.plate .signature{padding-top:0}
.plate footer{position:absolute;bottom:32px;left:75px;right:75px;display:flex;align-items:center;justify-content:space-between;gap:23px;color:#78664e;font:15px Georgia,serif;font-style:italic}
.plate footer b{opacity:.61;display:block;flex:1;height:1px;background:#baa381}
.plate .frieze{inset:0 0 10% 0;opacity:.082}
.plate .grain{opacity:.089}
</style></head><body><div class="plate"><div class="frieze"></div><div class="grain"></div>
"""
    typ='model' if section=='folio' else 'arena' if section=='arena' else 'detail'
    title={'model':'The seven landmarks','arena':'The arena view','detail':'Second looks'}[typ]
    # Use the same numbering and sequence in the book, app and page.
    if typ=='model':title='A field guide'
    mode={'model':'3D environment studies','arena':'50° orthographic studies','detail':'Cutaways and moving parts'}[typ]
    text+=f'<header><span class="stamp">{logo}RogueHalla</span><span class="rule"></span><h1>{title}</h1><span class="rule"></span><span class="chapter">{mode}</span></header><main>'
    for row in [range(3),range(3,7)]:
        text+='<section>'
        for i in row:
            p=pages[i];img='/shots/'+p['id']+'.png' if typ=='model' else '/site/plates/'+p['id']+'-'+typ+'.webp'
            name=p['title'];label=p['zone']
            if typ=='detail':label=['Canopy lifted','Streams removed','Church interior','Exposed ice floor','Open shrine','Sealed gates','Lid closed'][i]
            text+=f'<article {attrs(p)}><div class="portrait"><img alt="{name}" src="{img}"></div><div class="signature"><h2>{name}</h2><div class="chapter"><em>0{i+1}</em><span class="diamond"></span>{label}</div></div></article>'
        text+='</section>'
    foot={'model':'Five regions, the central arena and a shared reward','arena':'First pillar layout · Open doors · Roofs lifted','detail':'Four removable covers, sample lava channels and two animations'}[typ]
    return text+f'</main><footer><b></b><span>{foot}</span><span class="diamond"></span><span>Each model is framed separately</span><b></b></footer></div></body></html>'

def book():
    s=common('A field guide to the seven models',960,1296)+"""
body{width:960px}
.page{background:radial-gradient(ellipse at 48% 31%,#fffef7 8%,transparent 65%),linear-gradient(163deg,var(--mist),#faf8f0 42%,#fbf8ed);position:relative;isolation:isolate;height:1296px;overflow:hidden;break-after:page}
.page:last-child{break-after:auto}
.page .frieze{height:825px;opacity:.123;background:var(--ink)}
.page .crest{position:absolute;z-index:1;inset:30px 55px auto}
.page .stamp{font-size:17px;gap:7px}
.page .stamp img{width:26px}
.crest .chapter{font-size:12px}
.title{position:absolute;inset:86px 56px auto}
.title h1{font-size:64px;line-height:1.06;letter-spacing:-.044em;margin:4px 0 0;color:color-mix(in srgb,var(--ink) 28%,#232020)}
.title .chapter{font-size:13px;display:flex;align-items:center;gap:14px}
.title .chapter .diamond{width:6px;height:6px;background:var(--gold)}
.strokes{width:148px;height:auto}
.palette{position:absolute;right:0;bottom:6px;display:flex;align-items:end;gap:5px;flex-direction:column}
.palette span{font-family:Arial,sans-serif;color:#6a5d4c;letter-spacing:.115em;text-transform:uppercase;font-size:10px}
.focus{display:flex;position:absolute;inset:166px 47px auto;height:548px;align-items:center;justify-content:center}
.focus::before{content:"";position:absolute;left:7%;top:0;width:86%;height:94%;background:radial-gradient(closest-side,var(--wash),transparent);opacity:.54}
.focus img{width:100%;height:100%;object-fit:contain;position:relative}
.tale{position:absolute;top:706px;left:63px;right:63px;height:98px;display:flex;align-items:center;justify-content:center;text-align:center}
.tale p{font:italic 24px/1.34 Georgia,serif;color:color-mix(in srgb,var(--ink) 35%,#312928);text-wrap:balance;max-width:34em}
.tale p::before{content:"“"}
.tale p::after{content:"”"}
.views{position:absolute;inset:812px 55px auto;display:grid;grid-template-rows:minmax(0,1fr);height:225px;grid-template-columns:1.08fr 1fr .84fr;gap:21px}
figure{display:grid;min-height:0;min-width:0;overflow:hidden;grid-template-rows:minmax(0,1fr) 27px;justify-items:center;gap:2px}
.other{height:100%;width:100%;min-width:0;max-height:196px;display:flex;align-items:center;justify-content:center;min-height:0}
.other img,.other svg{width:100%;height:100%;min-width:0;min-height:0;max-height:196px;object-fit:contain;display:block}
.other svg{max-width:181px}
.with .other{background:linear-gradient(130deg,var(--mist),#e9e5da);mask-image:linear-gradient(90deg,transparent,#000 4%,#000 96%,transparent)}
.with img{object-fit:cover}
figcaption{align-self:center;font-size:11px;font-weight:600;letter-spacing:.108em}
.notes{position:absolute;inset:1062px 56px auto;border-top:1px solid #9f835d75;padding-top:23px;display:grid;grid-template-columns:1fr 1fr;gap:43px}
h3{font-size:12px;color:var(--ink);margin-bottom:7px}
.notes p{font:18.7px/1.36 Georgia,serif;color:#393731;text-wrap:pretty}
.page footer{position:absolute;left:55px;right:55px;bottom:31px;display:flex;align-items:center;justify-content:space-between;gap:15px;font:14px/1.4 Arial,sans-serif;color:#665a48}
.page footer span{color:var(--ink);font:italic 17px/1.23 Georgia,serif}
.page footer .rule{opacity:.56}
</style></head><body>
"""
    for i,p in enumerate(pages):
        name=p['id']
        img='/site/plates/'+name
        back=p['diagram'] or '<img src="'+img+'-detail.webp" alt="Closed chest">'
        plan=p['caption'] if not p['diagram'] else p['size'].split(' +')[0]+' · Plan'
        area=p['size'] if p['diagram'] else '1.6 tiles across the body'
        nums=f'{p["triangles"]:,} triangles · {len(p["mesh"])} parts'
        s+=f"""<article class="page" {attrs(p)}>
        <div class="frieze"></div>
        <header class="crest"><span class="stamp">{logo}RogueHalla</span><div class="rule"></div><div class="chapter">Field guide &nbsp; / &nbsp; 0{i+1} of 07</div></header>
        <div class="title">
            <div class="chapter">{p['zone']}<span class="diamond"></span>{p['kind']}</div>
            <h1>{p['title']}</h1>
            <div class="palette">{stroke(i)}<span>Base pigments</span></div>
        </div>
        <div class="focus"><img src="/shots/{name}.png" alt="{p['title']}"></div>
        <div class="tale"><p>{p['text']}</p></div>
        <div class="views">
          <figure class="with"><div class="other"><img src="{img}-hero.webp" alt="A close view of the model beside {p['hero']}"></div><figcaption>With {p['hero']} for scale</figcaption></figure>
          <figure><div class="other"><img src="{img}-arena.webp" alt="Arena camera study"></div><figcaption>Arena · 50°</figcaption></figure>
          <figure><div class="other">{back}</div><figcaption>{plan}</figcaption></figure>
        </div>
        <div class="notes"><div><h3>In the game</h3><p>{p['play']}</p></div><div><h3>Look closely</h3><p>{p['detail']}</p></div></div>
        <footer><span>Original model and proposed lore</span><div class="rule"></div><div>{area} &nbsp;·&nbsp; {nums}</div></footer></article>"""
    return s+'</body></html>'

def render():
  swatches=['GIMP Palette','Name: RogueHalla environments','Columns: 5','#']
  for page,entry in zip(pages,palettes):
    for i,shade in enumerate(entry.split()):
        r,g,b=bytes.fromhex(shade)
        swatches.append(f"{r:3d} {g:3d} {b:3d}   {page['title']} {i+1}")
  Path('Palette.gpl').write_text('\n'.join(swatches)+'\n')
  failures=[]
  with sync_playwright() as pw:
    b=pw.chromium.launch(executable_path=os.getenv('CHROMIUM','/usr/bin/chromium'),args=['--no-sandbox'])
    def page(source,w,h,dpr=1):
        p=b.new_page(viewport=dict(width=w,height=h),device_scale_factor=dpr,offline=True)
        p.on('pageerror',lambda e:failures.append(str(e)))
        def serve(r):
            path=urllib.parse.urlparse(r.request.url).path
            if path=='/':r.fulfill(body=source,content_type='text/html; charset=utf-8')
            elif path.startswith(('/shots/','/site/','/work/')):
                f=root/path.lstrip('/')
                assert f.resolve().is_relative_to(root)
                r.fulfill(path=f,content_type=mimetypes.guess_type(f)[0])
            else:r.fulfill(status=204)
        p.route('https://guide.invalid/**',serve)
        p.goto('https://guide.invalid/')
        p.evaluate('document.fonts.ready')
        p.evaluate('Promise.all(Array.from(document.images, im=>im.decode()))')
        return p
    if '--book' not in sys.argv:
        for variant,out in [('folio','Environments'),('arena','Arena'),('detail','Details')]:
            src=board(variant)
            p=page(src,1730,1150,1.5)
            p.screenshot(path=out+'.png')
            p.screenshot(path=out+'.jpg',quality=96)
            p.close()
            p=page(src,1730,1150,.62)
            p.screenshot(path='work/'+out+'-proof.png')
            p.close()
            print('Layout',out,flush=True)
    if '--boards' not in sys.argv:
        src=book()
        p=page(src,960,1296,.72)
        gaps=p.evaluate("""()=>Array.from(document.querySelectorAll('article'),item=>{
           let get=s=>item.querySelector(s).getBoundingClientRect()
           return [get('.views').top-get('.tale p').bottom,get('.page footer').top-get('.notes').bottom,get('.tale p').top-get('.focus').bottom, get('.notes').top-get('figcaption').bottom]
        })""")
        assert min(min(a[:2]+a[3:]) for a in gaps)>4,gaps
        print('Minimum measured text gaps',gaps,flush=True)
        for i in [0,2,4,6]:
            p.locator('article').nth(i).screenshot(path='work/folio-'+str(i+1)+'.png')
        p.close()
        # Keep the type live and give mobile readers one compact image for the
        # background and rendered illustrations of each page.
        p=page(src,960,1296,1.875)
        hide=p.add_style_tag(content='.title,.crest,.tale,.notes,figcaption,footer{visibility:hidden}')
        panels=[]
        for i in range(len(pages)):
            jpg=p.locator('article').nth(i).screenshot(type='jpeg',quality=94,timeout=48000)
            panels.append('data:image/jpeg;base64,'+base64.b64encode(jpg).decode())
        hide.evaluate('(node)=>node.remove()')
        p.evaluate('''async panels=>{
          const pages=Array.from(document.querySelectorAll('article'))
          for(let i=0;i<pages.length;i++){
            const page=pages[i],img=new Image()
            img.src=panels[i]
            img.alt=page.querySelector('.focus img').alt+' with close view and plan'
            img.style='width:100%;height:100%;position:absolute;inset:0;z-index:-1'
            await img.decode()
            page.prepend(img)
            page.style.background='none'
            page.querySelectorAll('.frieze,.focus,.other').forEach(n=>n.style.visibility='hidden')
          }
        }''',panels)
        p.pdf(path='RogueHalla-Field-Guide.pdf',prefer_css_page_size=True,print_background=True,outline=True,tagged=True)
        p.close()
    b.close();assert not failures,failures
if __name__=='__main__':render()
