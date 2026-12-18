"""Export self-contained .blend and vertex-color FBX scenes from the same GLBs."""
import bpy, sys, os, math, json, struct
import numpy as np
from pathlib import Path
from mathutils import Vector
paths=Path('models');paths.mkdir(exist_ok=True)
names=['Warren','Scorch','Gallows','Rime','Sanctum','Coliseum','Coffer']

def points(path):
    raw=path.read_bytes()
    _,_,size,n=struct.unpack_from('<4sIII',raw)
    assert len(raw)==size
    items=json.loads(raw[20:20+n])
    def data(i):
        a=items['accessors'][i]
        b=items['bufferViews'][a['bufferView']]
        typ,dim=a['componentType'],a['type']
        count={'SCALAR':1,'VEC2':2,'VEC3':3,'VEC4':4}[dim]
        x=np.frombuffer(raw, {5121:'u1',5123:'<u2',5125:'<u4',5126:'<f4'}[typ],offset=28+n+b.get('byteOffset',0),count=a['count']*count)
        if a.get('normalized'):x=x.astype('f4')/(65535 if typ==5123 else 255)
        return x.reshape(-1,count)
    return {m['name']:(data(m['primitives'][0]['attributes']['COLOR_0'])[data(m['primitives'][0]['indices']).ravel()],data(m['primitives'][0]['attributes']['TEXCOORD_0'])[data(m['primitives'][0]['indices']).ravel()]) for m in items['meshes']}

def build(name):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.preferences.filepaths.save_version=0
    path=Path('site',name+'.glb').resolve()
    paint=points(path)
    scene=bpy.context.scene
    scene.render.fps=30
    bpy.ops.import_scene.gltf(filepath=str(path),merge_vertices=False)
    scene.name=name
    scene.frame_start=0
    scene.frame_end=math.ceil(max((a.frame_range[1] for a in bpy.data.actions),default=1))
    scene.frame_set(0)
    scene.unit_settings.system='METRIC'
    scene.view_settings.view_transform='Standard'
    objs=list(scene.objects)
    assert set(paint)=={o.name for o in objs}
    for obj in objs:
        data=obj.data
        rgba,uv=paint[obj.name]
        assert len(rgba)==len(data.loops),(name,obj.name,len(rgba),len(data.loops))
        data.color_attributes.remove(data.color_attributes['Color'])
        att=data.color_attributes.new(name='Color',type='FLOAT_COLOR',domain='CORNER')
        att.data.foreach_set('color',np.ascontiguousarray(rgba,dtype='f4').ravel())
        data.color_attributes.active_color=att
        data.color_attributes.render_color_index=0
        data.update()
        obj.select_set(False)
    bpy.ops.export_scene.fbx(filepath=str((paths/(name+'.fbx')).resolve()),
        object_types={'MESH'},check_existing=False,axis_forward='-Z',axis_up='Y',
        apply_scale_options='FBX_SCALE_UNITS',apply_unit_scale=True,use_mesh_modifiers=True,
        mesh_smooth_type='OFF',colors_type='LINEAR',prioritize_active_color=True,
        use_triangles=True,bake_anim=bool(bpy.data.actions),bake_anim_use_nla_strips=False,
        bake_anim_use_all_actions=False,bake_anim_simplify_factor=0.0,add_leaf_bones=False)
    # Unlit node graph for the baked illustration. Workbench and Eevee both show Color.
    for mat in bpy.data.materials:
        mat.use_nodes=True
        nt=mat.node_tree;nt.nodes.clear()
        c=nt.nodes.new('ShaderNodeVertexColor');c.layer_name='Color';c.location=(-460,0)
        e=nt.nodes.new('ShaderNodeEmission');e.location=(-200,0)
        out=nt.nodes.new('ShaderNodeOutputMaterial');out.location=(80,0)
        nt.links.new(c.outputs['Color'],e.inputs['Color'])
        nt.links.new(e.outputs[0],out.inputs['Surface'])
        mat.use_backface_culling=False
    if name=='Coffer':scene.frame_set(scene.frame_end)
    # Orthographic study camera. No extra camera or light is exported as gameplay geometry.
    yaw={'Rime':.33,'Gallows':.20,'Sanctum':.258,'Warren':.23,'Coffer':.42,'Scorch':.18,'Coliseum':.424}[name]
    pitch={'Coliseum':.59,'Sanctum':.456,'Scorch':.534,'Warren':.37,'Gallows':.41,'Coffer':.365,'Rime':.34}[name]
    angle=Vector((math.sin(yaw)*math.cos(pitch),-math.cos(yaw)*math.cos(pitch),math.sin(pitch)))
    q=(-angle).to_track_quat('-Z','Y')
    verts=[]
    for obj in objs:
        co=np.empty(len(obj.data.vertices)*3,dtype='f4')
        obj.data.vertices.foreach_get('co',co)
        P=co.reshape(-1,3)
        world=np.asarray(obj.matrix_world)
        verts.append(P@world[:3,:3].T+world[:3,3])
    vertices=np.vstack(verts)@np.asarray(q.to_matrix())
    lo,hi=vertices.min(0),vertices.max(0)
    width,height,_=hi-lo
    centre=q@Vector((hi+lo)/2)
    cam=bpy.data.cameras.new('Gallery lens');camera=bpy.data.objects.new('Gallery camera',cam)
    scene.collection.objects.link(camera);scene.camera=camera
    camera.rotation_euler=q.to_euler();camera.location=centre+angle*66
    cam.type='ORTHO';cam.ortho_scale=max(width,height*1.25)*1.11
    scene.render.resolution_x=1500;scene.render.resolution_y=1200;scene.render.resolution_percentage=100
    scene.render.film_transparent=True;scene.render.engine='BLENDER_WORKBENCH'
    for panel in [scene.display.shading]+[a.spaces.active.shading for scr in bpy.data.screens for a in scr.areas if a.type=='VIEW_3D']:
        panel.color_type='VERTEX';panel.light='FLAT';panel.show_specular_highlight=False
        panel.show_shadows=False;panel.show_cavity=False;panel.background_type='VIEWPORT'
        panel.background_color=(.851,.843,.785)
    for scr in bpy.data.screens:
        for area in scr.areas:
            if area.type!='VIEW_3D':continue
            s=area.spaces.active;s.overlay.show_overlays=False
            r=s.region_3d;r.view_rotation=q;r.view_perspective='ORTHO'
            r.view_distance=cam.ortho_scale*1.15;r.view_location=centre
    bpy.ops.wm.save_as_mainfile(filepath=str((paths/(name+'.blend')).resolve()),compress=True)
    print('EXPORTED',name,len(paint),len(bpy.data.actions),scene.frame_end,flush=True)

if __name__=='__main__':
    for fname in (sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else names):build(fname)

