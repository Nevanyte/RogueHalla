"""Build one portable gallery and the art and source archives."""
from pathlib import Path
import base64,sys,zipfile,json,hashlib
root=Path.cwd();site=Path('site')
catalog=json.loads(Path('catalog.json').read_text())
names=[r['id'] for r in catalog]
def data(path):
    mime={'.glb':'model/gltf-binary','.webp':'image/webp','.svg':'image/svg+xml'}[path.suffix]
    return 'data:'+mime+';base64,'+base64.b64encode(path.read_bytes()).decode()

def portable():
    css=(site/'style.css').read_text()
    for fn in ('hills.svg','grain.svg'):
        css=css.replace(fn,data(site/fn))
    js=(site/'main.js').read_text()
    assert '</script>' not in js.lower()
    files={str(f.relative_to(site)):data(f) for f in sorted(site.rglob('*')) if f.suffix in ('.glb','.webp')}
    assert len(files)==47
    html=(site/'index.html').read_text()
    html=html.replace('mark.svg',data(site/'mark.svg')).replace('<link rel="stylesheet" href="style.css?v=3">','<style>'+css+'</style>')
    licence=(site/'THREE-LICENSE.txt').read_text()
    html=html.replace('<script src="main.js?v=3"></script>','<script>/*'+licence+'*/\nwindow.worldFiles='+json.dumps(files,separators=(',',':'))+';'+js+'</script>')
    assert '<script src=' not in html and 'worldFiles=' in html and 'href="style.css' not in html
    name=Path('RogueHalla-Field-Guide.html')
    name.write_text(html)
    print('Portable HTML',name.stat().st_size,'bytes including 7 models, 5 heroes and 35 stills.',flush=True)

def files(path):
    return [p for p in sorted(Path(path).rglob('*')) if p.is_file() and '__pycache__' not in str(p) and not p.is_symlink()]
def zipped(name,paths):
    prefix='RogueHalla-Environments/'
    hashes={}
    with zipfile.ZipFile(name,'w',zipfile.ZIP_DEFLATED,compresslevel=7) as z:
        for path in paths:
            item,sub=path if isinstance(path,tuple) else (Path(path),path)
            sub=str(sub)
            assert item.is_file(),item
            assert '..' not in sub and not sub.startswith('/') and sub not in hashes
            hashes[sub]=hashlib.sha256(item.read_bytes()).hexdigest()
            z.write(item,prefix+sub)
        z.writestr(prefix+'Checksums.sha256',''.join(f'{v}  {p}\n' for p,v in hashes.items()))
    with zipfile.ZipFile(name) as z:
        assert z.testzip() is None
        assert all(hashlib.sha256(z.read(prefix+k)).hexdigest()==v for k,v in hashes.items())
    print(name,len(hashes),'files',round(Path(name).stat().st_size/1048576,2),'MiB verified',flush=True)
def packs():
    shared=['README.md','REVIEW.md','RogueHalla-Field-Guide.pdf','ledger.json','Palette.gpl','Readability.jpg']
    exports=[]
    for n in names:
        exports+=[(site/(n+'.glb'),'GLB/'+n+'.glb'),(Path('models')/(n+'.blend'),'Blender/'+n+'.blend'),(Path('models')/(n+'.fbx'),'Unity/Models/'+n+'.fbx')]
    exports.extend((f,'Unity/Materials/'+f.name) for f in files('unity'))
    zipped('RogueHalla-Environment-Models.zip',shared+exports+['Environments.jpg','Arena.jpg','Details.jpg'])
    zipped('RogueHalla-GLB.zip',[(site/(n+'.glb'),n+'.glb') for n in names])
    source=shared+['studio.py','land.py','masonry.py','pigment.py','export.py','verify_models.py','paper.py','stage.js','main.js','cast-shader.js','wash.js','render.py','plans.py','book.py','readability.py','verify.py','pack.py','validate.py','rebuild.sh','package.json','package-lock.json','requirements.txt']
    source+=[n.lower()+'.py' for n in names]+files('patterns')+files('site')+files('unity')+['catalog.json']
    zipped('RogueHalla-Environment-Source.zip',source)
if __name__=='__main__':
    if '--zip' not in sys.argv:portable()
    if '--html' not in sys.argv:packs()
