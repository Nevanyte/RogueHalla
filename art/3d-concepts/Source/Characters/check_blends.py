"""Run in Blender after build.py. Compare saved loop paint to GLB colors."""
from pathlib import Path
import json, struct
import bpy
import numpy as np

for name in ('Moss', 'Varr', 'Eldra', 'Torven', 'Solvi'):
    bpy.ops.wm.open_mainfile(filepath=str(Path(name+'.blend').resolve()))
    scene=bpy.context.scene
    raw=Path('site', name+'.glb').read_bytes()
    length=struct.unpack_from('<I',raw,12)[0]
    doc=json.loads(raw[20:20+length])
    obj=[o for o in scene.objects if o.type=='MESH']
    assert len(obj)==len(doc['meshes'])
    worst=0.0
    for entry in doc['meshes']:
        label=entry['name']
        mesh=scene.objects[label].data
        paint=mesh.color_attributes.active_color
        assert paint.name=='Color' and paint.domain=='CORNER'
        primitive=entry['primitives'][0]
        attr=doc['accessors'][primitive['attributes']['COLOR_0']]
        offset=length+28+doc['bufferViews'][attr['bufferView']]['byteOffset']
        rgb=np.frombuffer(raw,dtype='<f4',count=3*attr['count'],offset=offset).reshape(-1,3)
        faces=doc['accessors'][primitive['indices']]
        assert len(mesh.loops)==faces['count']
        index_start=length+28+doc['bufferViews'][faces['bufferView']]['byteOffset']
        dtype={5123:'<u2',5125:'<u4'}[faces['componentType']]
        indices=np.frombuffer(raw,dtype=dtype,count=faces['count'],offset=index_start)
        # The importer discards unreferenced points. Check the rendered corners.
        rgba=np.empty(len(paint.data)*4,dtype=np.float32)
        paint.data.foreach_get('color',rgba)
        err=np.abs(rgba.reshape(-1,4)[:,:3]-rgb[indices]).max()
        # Blender normally stores a quantized sRGB value per corner.
        assert err<=.005,(name,label,err)
        worst=max(worst,err)
    print(name,len(obj),'painted meshes, max linear RGB rounding error',round(float(worst),6))
