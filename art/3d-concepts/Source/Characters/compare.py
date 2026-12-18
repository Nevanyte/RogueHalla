"""Build the palette viewer and a printable two-row comparison from the same renders."""
from base64 import b64encode
from pathlib import Path
from pigments import PALETTES
from html import escape
import csv

# The columns follow the order in Cast.png. Select five material stops from the
# construction chart rather than sampling lit pixels or recoloring a render.
heroes = [
    ('Moss','Plague','315d41','b1cd81',[
        ('Mulberry lining',1), ('Rain poncho',2), ('Willow shoulder',1),
        ('Mushroom gills',4), ('Mask',2)]),
    ('Varr','Haunted','67438c','b8a3d2',[
        ('Mourning cloth',1), ('Hood',2), ('Service sash',2),
        ('Amethyst',1), ('Amethyst',2)]),
    ('Eldra','Fire','ac3926','ed9464',[
        ('Ink silk',2), ('Scarlet cape',1), ('Cinder scarf',1),
        ('Vermilion hair',3), ('Sun brass',1)]),
    ('Torven','Frost','235b8e','95c8e3',[
        ('Bear fur',3), ('Steel',1), ('Azure sash',2),
        ('Rime on fur',3), ('Silver beard',3)]),
    ('Solvi','Holy','8a5b14','ecd276',[
        ('Turquoise silk',0), ('Turquoise silk',2), ('Hammered gold',1),
        ('Ivory silk',0), ('Ivory curls',2)]),
]
site=Path('site')

def figure(entry):
    name, faction, ink, tint, stops = entry
    chart={material: (a.split(), b.split()) for material,a,b in PALETTES[name]}
    swatches=[]
    for material, index in stops:
        old, new=['#'+values[index].upper() for values in chart[material]]
        description=f'{escape(material)}   {old} → {new}'
        swatches.append(f'<button style="--from:{old};--to:{new}" data-material="{escape(material)}" title="{description}" aria-label="{name}, {description}" aria-pressed="false"></button>')
    return f'''<figure data-hero="{name}" style="--accent:#{ink};--pigment:#{tint}">
      <div class="stage"><img src="{name}-before.png" class="before" alt="{name} before the palette pass" width="684" height="856" draggable="false">
      <img src="{name}.png" class="after" alt="{name} in the final palette" width="684" height="856" draggable="false"></div>
      <figcaption><span>{name}</span><small>{faction}</small></figcaption>
      <div class="colors" role="group" aria-label="{name} pigment samples">{''.join(swatches)}</div>
    </figure>'''

def thumb(entry):
    name,faction,ink,tint,_=entry
    return f'''<button data-pick="{name}" style="--accent:#{ink};--pigment:#{tint}" aria-pressed="false"><img width="44" height="44" src="{name}.webp" alt="">{name}</button>'''

def inline(filename):
    mime={'png':'image/png', 'webp':'image/webp', 'svg':'image/svg+xml'}
    path=site/filename
    return 'data:'+mime[path.suffix[1:]]+';base64,'+b64encode(path.read_bytes()).decode()

def write_colors():
    # A five-column GIMP/Krita palette and a longer list for material editing.
    gpl=['GIMP Palette', 'Name: RogueHalla cast', 'Columns: 5', '#']
    with open('Pigments.csv','w',encoding='utf-8',newline='') as out:
        rows=csv.writer(out)
        rows.writerow(['Hero','Faction','Material','Stop','Before','Final'])
        for name,faction,_,_,stops in heroes:
            chart={}
            for material,a,b in PALETTES[name]:
                chart[material]=b.split()
                for i,(old,new) in enumerate(zip(a.split(),b.split(),strict=True),1):
                    rows.writerow([name,faction,material,i,'#'+old.upper(),'#'+new.upper()])
            for material,i in stops:
                r,g,b=bytes.fromhex(chart[material][i])
                gpl.append(f'{r:3} {g:3} {b:3}   {name} / {material} {i+1}')
    Path('RogueHalla.gpl').write_text('\n'.join(gpl)+'\n')

def build():
    write_colors()
    page=Path('palette-view.html').read_text().replace('<!--figures-->','\n'.join(map(figure,heroes))).replace('<!--picker-->','\n'.join(map(thumb,heroes)))
    (site/'palette.html').write_text(page)
    for filename in ['mark.svg','grain.svg'] + [name+ext for name,*_ in heroes for ext in ['.png','-before.png','.webp']]:
        page=page.replace(filename, inline(filename))
    Path('Palette.html').write_text(page.replace('href="./#','href="RogueHalla.html#').replace('data-gallery="./"','data-gallery="RogueHalla.html"'))

def proof():
    from playwright.sync_api import sync_playwright
    with sync_playwright() as pw:
        browser=pw.chromium.launch(executable_path='/usr/bin/chromium',args=['--no-sandbox'])
        p=browser.new_page(viewport={'width':1570,'height':1280},offline=True)
        p.set_content(Path('Palette.html').read_text())
        p.evaluate("""async () => {
          await Promise.all(Array.from(document.images,i=>i.decode()))
          document.body.classList.add('sheet')
          const group=document.querySelector('.group')
          const copy=group.cloneNode(true)
          group.before(copy)
          copy.classList.add('old')
          copy.insertAdjacentHTML('beforebegin','<h2>Before</h2>')
          group.insertAdjacentHTML('beforebegin','<h2>Final</h2>')
          await Promise.all(Array.from(document.images,i=>i.decode()))
        }""")
        p.locator('main').screenshot(path='Comparison.png')
        browser.close()

if __name__=='__main__':
    build()
    proof()
