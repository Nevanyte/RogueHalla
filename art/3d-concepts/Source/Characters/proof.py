"""Check the reduced, 50-degree arena view at equal scale with and without color."""
from pathlib import Path
import base64
from playwright.sync_api import sync_playwright
def inline(name):
 return 'data:image/png;base64,'+base64.b64encode(Path('frames/'+name+'-arena.png').read_bytes()).decode()
heroes=['Moss','Varr','Eldra','Torven','Solvi']
s="""<!doctype html><meta charset="utf-8"><style>
*{box-sizing:border-box}body{margin:0;background:#f8f5ec;color:#483d37}
header{text-align:center;padding:24px;font:22px Georgia;letter-spacing:2px}
article{display:flex;justify-content:space-evenly;align-items:center;height:189px;background:linear-gradient(160deg,#dae4dc,#d7dcd9 61%,#c9d5d7)}
section{text-align:center;font:17px Georgia}
img{height:154px;display:block;margin-bottom:-4px}
article+article{filter:grayscale(1);margin-top:2px}
footer{text-align:center;font:12px Arial;letter-spacing:3px;text-transform:uppercase;padding-top:15px}
</style><header>ROGUEHALLA &nbsp; / &nbsp; Arena study</header>"""
s+='<article>'+''.join('<section><img src="'+inline(hero)+'">'+hero+'</section>' for hero in heroes)+'</article>'
s+=s[s.index('<article>'):]+'<footer>50° orthographic view &nbsp; · &nbsp; color and grayscale</footer>'
with sync_playwright() as pw:
 b=pw.chromium.launch(executable_path='/usr/bin/chromium',args=['--no-sandbox'])
 p=b.new_page(viewport={'width':900,'height':500},device_scale_factor=1)
 p.set_content(s)
 p.screenshot(path='Arena.png');b.close()
