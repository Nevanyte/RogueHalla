from playwright.sync_api import sync_playwright
from pathlib import Path
import base64
# Lay out existing renders in a common frame. Normalize by capture scale and floor height.
names=['Moss','Varr','Eldra','Torven','Solvi']
facts=['PLAGUE','HAUNTED','FIRE','FROST','HOLY']
col=['296248','644897','c4341a','2667a2','9c721c']
wash=['afd58c','ab9bca','ed9963','99c8e2','eed681']
s="""<!doctype html><meta charset="utf-8"><style>
*{box-sizing:border-box}body{margin:0;min-height:100vh;background:linear-gradient(#f7f2e7,#fffdf8 77%,#f3ebdb);color:#382f2a;font-family:Georgia,serif;overflow:hidden}
header{width:100%;text-align:center;font-size:31px;font-weight:bold;letter-spacing:8px;position:absolute;top:30px}
header img{width:32px;vertical-align:middle;margin:-6px 13px 0 0}
header:after,header:before{content:"";display:inline-block;background:#b19a78;height:1px;width:190px;vertical-align:middle;margin:0 33px}
.row{display:flex;position:absolute;inset:0 30px 0 0}section{flex:1;position:relative}section:nth-child(4){left:-18px}
.wash{position:absolute;left:-18%;top:14%;width:136%;height:70%;background:radial-gradient(ellipse closest-side,var(--tint),transparent);opacity:.47}
.hero{position:absolute;left:50%;transform:translateX(-50%);max-width:none}
.name{text-align:center;position:absolute;bottom:38px;width:100%;font-size:40px;letter-spacing:-1.5px}
sub{margin-top:9px;display:block;font:600 15px Arial;letter-spacing:3.6px;color:var(--accent)}
</style><div class="row">"""
def image(path,t='image/png'):
 return 'data:'+t+';base64,'+base64.b64encode(Path(path).read_bytes()).decode()
for i,name in enumerate(names):
 f='site/'+name+'.png'
 h=2.463*238
 s+=f'<section style="--tint:#{wash[i]};--accent:#{col[i]}"><div class="wash"></div><img class="hero" style="height:{h}px;bottom:{141-h*.037}px" src="{image(f)}"><div class="name">{name}<sub>{facts[i]}</sub></div></section>'
s+='</div><header><img src="'+image("site/mark.svg","image/svg+xml")+'">ROGUEHALLA</header>'
with sync_playwright() as pw:
 b=pw.chromium.launch(executable_path='/usr/bin/chromium',args=['--no-sandbox'])
 p=b.new_page(viewport=dict(width=1900,height=750));p.set_content(s)
 p.screenshot(path='Cast.png')
 p.add_style_tag(content='html{filter:grayscale(1)}')
 p.screenshot(path='Grayscale.png')
 p.add_style_tag(content='.hero{filter:brightness(0) opacity(.86)}.wash{opacity:0}')
 p.screenshot(path='Outlines.png')
 b.close()
