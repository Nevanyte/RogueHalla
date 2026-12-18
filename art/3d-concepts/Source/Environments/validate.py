"""Geometry, moving pivots, map plan and Unity material checks. No Editor required."""
import struct,json,math,hashlib
from pathlib import Path
import numpy as np
import yaml
def fetch(doc,binary,idx):
    a=doc['accessors'][idx];v=doc['bufferViews'][a['bufferView']]
    dtype={5126:'<f4',5123:'<u2',5125:'<u4',5121:'u1'}[a['componentType']]
    dim={'VEC4':4,'VEC3':3,'VEC2':2,'SCALAR':1}[a['type']]
    assert v['byteOffset']%4==0 and v['byteOffset']+v['byteLength']<=len(binary)
    assert v['byteLength']==a['count']*dim*np.dtype(dtype).itemsize
    c=np.frombuffer(binary,dtype,count=a['count']*dim,offset=v['byteOffset']).reshape(-1,dim)
    assert np.isfinite(c).all()
    if 'min' in a:
        assert np.allclose(a['min'],c.min(axis=0)) and np.allclose(a['max'],c.max(axis=0))
    return c
def verify(entry):
    name=entry['id']
    raw=Path('site',name+'.glb').read_bytes()
    magic,version,size,jlen,chunk=struct.unpack_from('<4sIII4s',raw)
    assert (magic,version,size,chunk)==(b'glTF',2,len(raw),b'JSON')
    g=json.loads(raw[20:20+jlen]);binary=raw[28+jlen:]
    assert struct.unpack_from('<I4s',raw,20+jlen)==(len(binary),b'BIN\0')
    assert g['buffers']==[{'byteLength':len(binary)}]
    assert g['materials'][0]['doubleSided']
    assert len(g['nodes'])==len(g['meshes'])==len(entry['mesh'])
    data=[fetch(g,binary,i) for i in range(len(g['accessors']))]
    counts={}
    vertices=0;minimum=1
    for node in g['nodes']:
        k=node['name']
        obj=g['meshes'][node['mesh']]
        assert obj['name']==k
        assert len(obj['primitives'])==1
        prim=obj['primitives'][0];a=prim['attributes']
        p,n,c,t=[data[a[x]] for x in ['POSITION','NORMAL','COLOR_0','TEXCOORD_0']]
        f=data[prim['indices']].reshape(-1,3)
        assert len(p)==len(n)==len(c)==len(t)
        assert len(np.unique(f))==len(p) and f.max()<len(p)
        assert np.allclose(np.linalg.norm(n,axis=1),1,atol=1.e-5)
        assert np.all(c[:,3]==65535) and g['accessors'][a['COLOR_0']]['normalized']
        assert int(c[:,:3].max())>0
        assert np.all(t[:,1]>=0) and np.all(t[:,1]<=1)
        q=p[f].astype(float)
        areas=np.linalg.norm(np.cross(q[:,1]-q[:,0],q[:,2]-q[:,0]),axis=1)
        assert np.all(areas>0),(k,areas.min())
        minimum=min(minimum,float(areas.min()))
        _,vid=np.unique(p,axis=0,return_inverse=True)
        assert len(np.unique(np.sort(vid.reshape(-1)[f],axis=1),axis=0))==len(f)
        counts[k]=len(f);vertices+=len(p)
    assert counts==entry['mesh'] and sum(counts.values())==entry['triangles']
    clip={'Coffer':'Offer','Coliseum':'Seal'}.get(name)
    assert len(g.get('animations',[]))==int(clip is not None)
    for animation in g.get('animations',[]):
        assert animation['name']==clip
        channels={}
        for track in animation['channels']:
            tgt=track['target'];key=g['nodes'][tgt['node']]['name']
            sampler=animation['samplers'][track['sampler']]
            times=data[sampler['input']].ravel()
            values=data[sampler['output']]
            assert len(times)==len(values) and times[0]==0 and np.all(np.diff(times)>0)
            if tgt['path']=='rotation':assert np.allclose(np.linalg.norm(values,axis=1),1,atol=1.e-5)
            channels[(key,tgt['path'])]=values
        if clip=='Seal':
            assert len(channels)==8
            for i in range(4):
                a,b=[channels[('Door'+str(i)+d,'translation')] for d in 'AB']
                assert np.isclose(np.linalg.norm(a[-1]-b[-1]),2)
                assert np.linalg.norm(a[0]-b[0])>6
        if clip=='Offer':
            assert len(channels)==10
            for i in range(1,4):
                key='Card'+str(i)
                assert channels[(key,'translation')][-1,1]>1.2
                assert np.allclose(channels[(key,'scale')][-1],1)
            assert np.isclose(2*math.acos(channels[('Lid','rotation')][-1,-1]),1.831,atol=.0001)
    print(f"{name:10} {vertices:6,} vertices   {sum(counts.values()):6,} triangles   {len(counts):2} meshes   {clip or 'static'}")
def check_plan():
    def pattern(name,n):
        grid=Path('patterns',name+'.txt').read_text().splitlines()
        assert len(grid)==n and all(len(row)==n for row in grid)
        return grid
    b=pattern('bog',29)
    assert sum(s.startswith(':') for s in b)>0 and ':' in b[0] and ':' in b[-1]
    v=pattern('volcano',22)
    assert v[-1]== '..#OO#####OO#####OO#..'
    c=pattern('church',29);assert c[16][13:16]=='DDD' and c[28][12:17]=='.....'
    ice=pattern('cave',29);assert ''.join(ice).count('D')==3
    rows=pattern('hall',37);hall=''.join(rows)
    assert hall.count('E')==2 and hall.count('L')==9
    from scipy.ndimage import label
    mask,n=label(np.array([list(r) for r in rows])=='#')
    regions=sorted(np.bincount(mask.ravel())[1:])
    assert regions==[9]*32+[27] and all('#' not in r[15:22] for r in rows[8:])
    arena=''.join(pattern('coliseum',18));assert arena.count('+')==16 and arena.count('P')==20
    print('All six footprint checks passed.')
def check_unity():
    folder=Path('unity')
    meta={f.name[:-5]:yaml.safe_load(f.read_text()) for f in folder.glob('*.meta')}
    for f in ('EnvironmentWash.mat','CofferWash.mat'):
        mat=yaml.safe_load((folder/f).read_text().split('&2100000\n')[-1])['Material']
        assert mat['m_Shader']['guid']==meta['RogueHallaWash.shader']['guid']
        prop=mat['m_SavedProperties']
        assert prop['m_TexEnvs'][0]['_Paper']['m_Texture']['guid']==meta['PaperPigment.png']['guid']
        assert prop['m_Floats'][2]['_FlipTags']==1
    assert meta['PaperPigment.png']['TextureImporter']['mipmaps']['sRGBTexture']==0
    tex=(folder/'PaperPigment.png').read_bytes()
    assert tex[:8]==b'\x89PNG\r\n\x1a\n' and struct.unpack_from('>II',tex,16)==(256,256)
    shaders=(folder/'RogueHallaWash.shader').read_text()
    assert shaders.count('{')==shaders.count('}') and 'Cull Off' in shaders and '_FlipTags' in shaders
    print('Material links and texture metadata verified. Shader compile requires Unity.')
if __name__=='__main__':
    data=json.loads(Path('catalog.json').read_text())
    for row in data:verify(row)
    check_plan();check_unity()

