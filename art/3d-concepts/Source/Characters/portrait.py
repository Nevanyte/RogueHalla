"""Close render of Torven's beard and expression in the gallery lighting."""
from playwright.sync_api import sync_playwright
from pathlib import Path
import os
port=int(os.getenv("RH_PORT", "3000"))
import subprocess
with sync_playwright() as pw:
 b=pw.chromium.launch(executable_path='/usr/bin/chromium',args=['--no-sandbox','--use-angle=swiftshader','--enable-unsafe-swiftshader'])
 p=b.new_page(viewport={'width':960,'height':822},device_scale_factor=1)
 src=Path('main.js').read_text()+Path('cards.js').read_text()
 js=subprocess.check_output(['./node_modules/.bin/esbuild','--bundle','--minify','--loader=js'],input=src.encode())
 p.route('**/main.js*',lambda r:r.fulfill(body=js,content_type='application/javascript'))
 p.goto(f'http://127.0.0.1:{port}/#frost')
 p.wait_for_function('document.querySelector(".loading").hidden && document.querySelector("canvas").style.display==="block"')
 p.add_style_tag(content='header,main,footer,.peaks{display:none}.halo{width:760px;top:41%}.sky{background:linear-gradient(157deg,#f9fcff,#ddebf8 40%,#aecbe6 100%)}')
 p.evaluate('reviewFrame(.34,.014,1.687,.829,0,960,822)')
 p.screenshot(path='Torven-portrait.png')
 b.close()
