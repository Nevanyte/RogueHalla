"""Use build.py to generate a fresh model and run this script in Blender.
Bake occlusion into glTF vertex colours, then roundtrip the result to Blender.
"""
import sys
nameIn=sys.argv[-1]
import bpy,numpy as np,struct,json,math
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
bpy.ops.wm.read_factory_settings(use_empty=True)
path=Path('site/'+nameIn+'.glb').resolve()
raw=bytearray(path.read_bytes())
L=struct.unpack_from('<I',raw,12)[0];data=json.loads(raw[20:20+L])
def array(i):
 a=data['accessors'][i]; b=data['bufferViews'][a['bufferView']]
 return np.frombuffer(raw, {5126:'<f4',5125:'<u4',5123:'<u2'}[a['componentType']],offset=L+28+b['byteOffset'],count=a['count']*(3 if a['type']=='VEC3' else 1)).reshape(-1,3)
Vs=[];Fs=[];parts=[]
for m in data['meshes']:
 a=m['primitives'][0]; t=a['attributes']
 V,N,C=[array(t[q]) for q in ['POSITION','NORMAL','COLOR_0']];F=array(a['indices'])
 Fs.extend((F.astype(int)+len(Vs)).tolist()); Vs.extend(V.tolist())
 parts.append((m['name'],V,N,C))
tree=BVHTree.FromPolygons(Vs, Fs, all_triangles=True)
D=[]
for i in range(62):
 y=(i+.5)/31-1;r=math.sqrt(1-y*y)
 D.append(Vector((r*math.cos(i*2.4),y,r*math.sin(i*2.4))))
for name,V,N,C in parts:
 if name in ['Glow','eyes']:continue
 occ=[]
 for p,n in zip(V,N):
  u=Vector(n);start=Vector(p)+u*.0013
  o=w=0
  for d in D:
   dot=d.dot(u)
   if dot<.01:continue
   w+=dot
   h=tree.ray_cast(start,d,.125)[3]
   if h is not None:o+=dot*(1-h/.125)**1.88
  occ.append(o/w)
 k=.42 if name in ['Portrait','Gilt hems','Sun brass','Hands'] else .33 if name=='Scorch mantle' else .67
 C*=1-np.array(occ)[:,None]*np.array([.88,1,.96])*k
# Ambient occlusion changes the final color bounds recorded in the GLB.
for m in data['meshes']:
 idx=m['primitives'][0]['attributes']['COLOR_0']
 values=array(idx)
 attr=data['accessors'][idx]
 attr['min']=values.min(axis=0).tolist()
 attr['max']=values.max(axis=0).tolist()
payload=json.dumps(data,separators=(',',':')).encode('utf-8')
payload+=b' '*(-len(payload)%4)
binary=raw[20+L:]
header=struct.pack('<4sIII4s',b'glTF',2,20+len(payload)+len(binary),len(payload),b'JSON')
path.write_bytes(header+payload+binary)
bpy.ops.import_scene.gltf(filepath=str(path))
assert sum(ob.type=='MESH' for ob in bpy.context.scene.objects)==len(parts)
print(len(parts),'objects',sum(len(o.data.polygons) for o in bpy.context.scene.objects if o.type=='MESH'),'faces')
exec(Path('frame.py').read_text().replace('bpy.data.filepath',repr(str(Path(nameIn+'.blend').resolve()))))
