"""Build a small, legible plan for each model using the same drawings as the geometry."""
import json,struct,html
from pathlib import Path
from collections import defaultdict

def read_glb(path):
    data=path.read_bytes()
    magic,version,size,n=struct.unpack_from('<4sIII',data)
    assert magic==b'glTF' and version==2 and len(data)==size
    return json.loads(data[20:20+n])
def diagram(ch):
    key=ch['grid']
    if not key:return ''
    grid=Path('patterns',key+'.txt').read_text().splitlines()
    w=len(grid[0]);h=len(grid)
    assert len(grid)==len(grid[0]) and all(len(row)==w for row in grid)
    colors={' ':None,'.':'#fff8df','*':'#fff8df','#':'#'+ch['ink'],'P':'#7d5c51' if key=='coliseum' else '#695579','T':'#574339','r':'#897050','R':'#5b8397','~':'#ffad52','O':'#f85e32','%':'#87c3ad','X':'#674952','H':'#ca7056','+':'#c29858','G':'#9b8498','D':'#efb349','L':'#ffbf42','=':'#96d8e8',':':'#f4d48b','E':'#b83b26'}
    inks=defaultdict(list)
    for z,row in enumerate(grid):
        for x,g in enumerate(row):
            fill=colors[g]
            if fill:
                inks[fill].append('M%d %dh1v1h-1z'%(x,z))
    strokes=[]
    for j in range(1,w):
        strokes.append(f'M0 {j}H{w}M{j} 0V{h}')
    svg=[f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="-.5 -.5 {w+1} {h+1}" role="img" aria-label="{html.escape(ch["kind"])} floor plan">']
    for color,parts in inks.items():
        svg.append(f'<path fill="{color}" d="{"".join(parts)}"/>')
    svg.append(f'<path fill="none" stroke="#756843" stroke-width=".043" opacity=".32" d="{"".join(strokes)}"/>')
    for z,row in enumerate(grid):
        for x,g in enumerate(row):
            if g=='E':
                svg.append(f'<circle cx="{x+.5}" cy="{z+.5}" r=".8" fill="#ad3623" stroke="#fffad5" stroke-width=".24"/>')
    svg.append('</svg>')
    return ''.join(svg)

legend=['Bog and crossings','Lava and outlets','Church and graves','Ice and pillars','Nave and shrine','Gates and pillars','Closed coffer']
items=[]
for c,key in zip(json.loads(Path('ledger.json').read_text()),legend):
    gltf=read_glb(Path('site',c['id']+'.glb'))
    polys={m['name']:sum(gltf['accessors'][p['indices']]['count']//3 for p in m['primitives']) for m in gltf['meshes']}
    items.append(dict(**c,diagram=diagram(c),caption=key,triangles=sum(polys.values()),mesh=polys))
    print(c['id'],sum(polys.values()),len(polys),'parts')
Path('catalog.json').write_text(json.dumps(items,ensure_ascii=False,separators=(',',':')))

