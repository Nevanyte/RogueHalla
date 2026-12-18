"""Self-contained export tests. Open every native scene and re-import every FBX."""
import bpy,sys
from pathlib import Path
import numpy as np
sys.path.insert(0,str(Path.cwd()))
from export import points,names

def check(name,ext):
    paint=points(Path('site',name+'.glb'))
    p=str(Path("models/"+name+"."+ext).resolve())
    if ext=='blend':bpy.ops.wm.open_mainfile(filepath=p)
    else:
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.context.scene.render.fps=30
        bpy.ops.import_scene.fbx(filepath=p,colors_type='LINEAR',use_anim=True,anim_offset=0)
    scene=bpy.context.scene
    scene.frame_set(0)
    objects={o.name:o for o in scene.objects if o.type=='MESH'}
    assert set(objects)==set(paint),(name,objects.keys())
    err=0;count=0;uv_err=0;start=[]
    for k,o in objects.items():
        mesh=o.data
        co=mesh.color_attributes.active_color
        expected,uv=paint[k]
        assert co is not None and co.domain=='CORNER'
        assert len(co.data)==len(expected)==len(mesh.loops),(k,len(co.data),len(expected),len(mesh.loops))
        actual=np.empty(len(co.data)*4,dtype='f')
        co.data.foreach_get('color',actual)
        actual=actual.reshape(-1,4)
        assert np.isfinite(actual).all()
        # Compare per-corner values including order.
        err=max(err,np.abs(actual-expected).max())
        t=np.empty(len(co.data)*2,dtype='f')
        mesh.uv_layers[0].data.foreach_get('uv',t)
        t=t.reshape(-1,2);t[:,1]=1-t[:,1]
        uv_err=max(uv_err,np.abs(t-uv).max())
        count+=len(mesh.polygons)
        start.append(np.array(o.matrix_world).copy())
    scene.frame_set(50)
    moving=[k for k,o in objects.items() if not np.allclose(start[list(objects.keys()).index(k)],np.array(o.matrix_world),atol=1e-4)]
    print('CHECK',name,ext,count,'triangles','RGB err',round(float(err),6),'UV err',round(float(uv_err),6),'moving',moving,flush=True)
    return float(err),float(uv_err),len(moving)==dict(Coliseum=8,Coffer=4).get(name,0)
results=[]
for name in names:
    for suffix in ['blend','fbx']:
        results.append(check(name,suffix))
assert all(err<.0051 and uv<.0005 and ok for err,uv,ok in results),results
print('All 14 models passed')

