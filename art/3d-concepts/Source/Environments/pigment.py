"""Bake dry pigment and soft sky occlusion, write glTF 2.0.
Run in Blender's Python for BVH access. No image sources are used.
"""
from pathlib import Path
import struct,sys,json,math
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree

def unit(a):return a/max(1e-9,np.linalg.norm(a))
def step(a,b,t):
    u=np.clip((t-a)/(b-a),0,1)
    return u*u*(3-2*u)

def make_tree(scene,layer):
    v=[];f=[]
    for k,(a,b) in scene.items():
        if k in ['Gate','Lid','Card1','Card2','Card3','Light','Spirits','Offerings','Ripples']:continue
        if k.startswith('Cover') and not layer.startswith('Cover'):continue
        f.extend((b+len(v)).tolist());v.extend(a[:,:3].tolist())
    return BVHTree.FromPolygons(v,f,all_triangles=True)

sun=unit(np.array([-.58,.96,.38]))
rays=[]
for i in range(16):
    y=.075+.91*(i+.33)/16
    r=math.sqrt(1-y*y)
    rays.append(Vector((r*math.cos(i*2.4),y,r*math.sin(i*2.4))))
sunrays=[Vector(unit(sun+np.array([x,.01,z]))) for x,z in [(-.115,.04),(.025,-.09),(.12,.04),(-.01,.105)]]
def paint(a,tree,name,scale,fast):
    pos=a[:,:3];N=a[:,3:6];rgb=a[:,6:9].astype(float);fx=a[:,9:]
    # Soft occlusion is sampled once per position, including across flat-shaded edges.
    v,inv=np.unique(pos,axis=0,return_inverse=True)
    inv=inv.reshape(-1)
    shade=np.zeros((len(v),2))
    if not fast and tree is not None:
        for i,p in enumerate(v):
            s=Vector(p)+Vector((0,.008*scale,0))
            # Rays start just off the point so chisel marks and blade tips stay crisp.
            occ=0
            for ray in rays:
                dist=tree.ray_cast(s+ray*(.013*scale),ray,3.7*scale)[3]
                if dist is not None:occ+=(1-dist/(3.7*scale))**1.9
            block=0
            for ray in sunrays:
                dist=tree.ray_cast(s+ray*(.018*scale),ray,24*scale)[3]
                if dist is not None:block+=min(1,(1-dist/(24*scale))*1.52)
            shade[i]=[occ/len(rays),block/len(sunrays)]
    occ=shade[inv,0];block=shade[inv,1]
    # Brush ridges cross the terminator at different widths.
    x,y,z=(pos/(scale*.69)).T
    wash=np.sin(1.44*x+.9*z+np.sin(2.5*y))*.038+.025*np.sin(6*x-2*z+3*y)
    slope=N@sun+wash
    day=.53*step(.04,.22,slope)+.3*np.clip(slope+.04,0,1)+.17*step(.67,.85,slope)
    day*=(1-.75*block)
    tone=np.array([.71,.784,.903])+day[:,None]*np.array([.389,.29,.158])
    tone*=1-(occ[:,None]**.75)*np.array([.44,.39,.29])
    # A thin blue bounce along unlit planes, warm granulation on lit ones.
    result=rgb*tone+.023*(1-day[:,None])*np.array([.64,1,1.44])
    result*=1+wash[:,None]*.33
    ambient=fx[:,1]
    unlit=np.where(ambient>.75,.95,np.where((ambient>.28)&(ambient<.5),.40,0))
    if name=='Light':unlit=np.maximum(unlit,.90)
    result=result*(1-unlit[:,None])+rgb*unlit[:,None]
    return np.clip(result,0,1)

def glb(name,fast=False):
    meta=json.loads(Path('work/'+name+'.json').read_text())
    store=np.load('work/'+name+'.npz')
    layers={p['name']:(store['v'+str(i)],store['f'+str(i)]) for i,p in enumerate(meta['parts'])}
    scale=meta['scale']
    G=dict(asset=dict(version='2.0',generator='RogueHalla • cut stone & wash'),scene=0,scenes=[dict(name=name,nodes=[])],nodes=[],meshes=[],materials=[],accessors=[],bufferViews=[],buffers=[])
    B=bytearray()
    def attr(values,kind,typ=5126,norm=False):
        a=np.ascontiguousarray(values,dtype={5126:'<f4',5123:'<u2',5125:'<u4',5121:'u1'}[typ])
        i=len(G['accessors'])
        G['bufferViews'].append(dict(buffer=0,byteOffset=len(B),byteLength=a.nbytes))
        v=dict(bufferView=i,componentType=typ,type=kind,count=len(a))
        if norm:v['normalized']=True
        if typ==5126 and kind in ['VEC3','SCALAR']:
            v['min']=np.atleast_1d(a.min(axis=0)).tolist()
            v['max']=np.atleast_1d(a.max(axis=0)).tolist()
        G['accessors'].append(v)
        B.extend(a.tobytes());B.extend(b'\0'*(-len(B)%4));return i
    G['materials'].append(dict(name='Brushwork',doubleSided=True,pbrMetallicRoughness=dict(metallicFactor=0,roughnessFactor=.97)))
    trees={};ids={}
    for i,p in enumerate(meta['parts']):
        k=p['name'];a,f=layers[k];pivot=np.asarray(p['pivot'])
        ids[k]=i
        cover=k.startswith('Cover')
        if cover not in trees and not fast:trees[cover]=make_tree(layers,k)
        c=paint(a,trees.get(cover),k,scale,fast)
        color=np.column_stack([np.rint((c**2.2)*65535),np.full(len(a),65535)])
        at=dict(POSITION=attr(a[:,:3]-pivot,'VEC3'),NORMAL=attr(a[:,3:6],'VEC3'),
                COLOR_0=attr(color,'VEC4',5123,True),TEXCOORD_0=attr(a[:,9:11],'VEC2'))
        prim=dict(attributes=at,indices=attr(f.flatten(),'SCALAR',5123 if len(a)<65536 else 5125),material=0)
        G['meshes'].append(dict(name=k,primitives=[prim]))
        node=dict(mesh=i,name=k)
        if any(pivot):node['translation']=pivot.tolist()
        G['nodes'].append(node);G['scenes'][0]['nodes'].append(i)
    clips={}
    for k,path,times,values,clip in meta['animations']:
        entry=clips.setdefault(clip,dict(name=clip,samplers=[],channels=[]))
        sam=entry['samplers'];ch=entry['channels']
        ch.append(dict(sampler=len(sam),target=dict(node=ids[k],path=path)))
        sam.append(dict(input=attr(times,'SCALAR'),output=attr(values,'VEC4' if path=='rotation' else 'VEC3'),interpolation='LINEAR'))
    if clips:G['animations']=list(clips.values())
    G['buffers']=[dict(byteLength=len(B))]
    s=json.dumps(G,separators=(',',':')).encode();s+=b' '*(-len(s)%4)
    path=Path('site')/(name+'.glb')
    path.write_bytes(struct.pack('<4sIII4s',b'glTF',2,28+len(s)+len(B),len(s),b'JSON')+s+struct.pack('<I4s',len(B),b'BIN\0')+B)
    print(name,'baked',len(B),'bytes',flush=True)

if __name__=='__main__':
    args=sys.argv[sys.argv.index('--')+1:]
    for k in args:
        if not k.startswith('-'):glb(k,'--quick' in args)

