from pathlib import Path
from base64 import b64encode
import zipfile,json
site=Path("site")
def data(file,mime):
 return 'data:'+mime+';base64,'+b64encode((site/file).read_bytes()).decode()
def load(file):
 return (site/file).read_text()
css=load("style.css")
for svg in ['scorch.svg','grain.svg']:css=css.replace(svg,data(svg,'image/svg+xml'))
js=load('main.js')
assert '</script>' not in js.lower()
html=load('index.html').replace('mark.svg',data('mark.svg','image/svg+xml')).replace('<link rel="stylesheet" href="style.css?v=6">','<style>'+css+'</style>')
files={}
for name in ['Torven','Varr','Eldra','Moss','Solvi']:
 for ext,typ in [('png','image/png'),('glb','model/gltf-binary'),('webp','image/webp')]:
  filename=name+'.'+ext
  files[filename]=data(filename,typ)
html=html.replace('<script src="main.js?v=7"></script>', '<script>/*'+load('THREE-LICENSE.txt')+'*/\nwindow.assets='+json.dumps(files)+';'+js+'</script>')
Path('RogueHalla.html').write_text(html)
# Shared visual references. The models pack also includes both offline views.
references=['Cast.png','Grayscale.png','Arena.png','Comparison.png','Outlines.png',
            'Torven-portrait.png','Pigments.csv','RogueHalla.gpl','README.md']
names=['Torven','Varr','Eldra','Moss','Solvi']
assert all(len(list(site.glob(name+'.glb')))==1 and Path(name+'.blend').is_file() for name in names)
assert '<script src=' not in html and 'window.assets=' in html
with zipfile.ZipFile('RogueHalla-models.zip','w',zipfile.ZIP_DEFLATED) as z:
 for name in names:
  for file in [site/(name+'.glb'), Path(name+'.blend')]:
   z.write(file,'RogueHalla/'+file.name)
 for file in [*references,'RogueHalla.html','Palette.html']:
  z.write(file,'RogueHalla/'+file)
with zipfile.ZipFile('RogueHalla-source.zip','w',zipfile.ZIP_DEFLATED) as z:
 for file in [*references,'board.py','proof.py','portrait.py','heroes.py','pigments.py',
              'bake.py','frame.py','build.py','main.js','package.json','package-lock.json',
              'pack.py','capture.py','cards.js','verify.py','compare.py','palette-view.html',
              'check_palette.py','check_blends.py','verify_compare.py',*sorted(site.iterdir())]:
  z.write(file,'RogueHalla/'+str(file))
 for file in ['model.py','bake.py','frame.py']:
  z.write('eldra-original/'+file,'RogueHalla/eldra-original/'+file)
