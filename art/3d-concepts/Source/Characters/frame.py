import bpy
from mathutils import Vector
# Point a solid colour viewport at the figure, using vertex colors.
for screen in bpy.data.screens:
 for area in screen.areas:
  if area.type!='VIEW_3D':continue
  s=area.spaces.active
  s.overlay.show_overlays=False
  s.shading.type='SOLID'
  s.shading.color_type='VERTEX'
  s.shading.light='FLAT'
  s.shading.background_type='VIEWPORT'
  s.shading.background_color=(.91,.86,.76)
  r=s.region_3d
  r.view_rotation=Vector((-.09,1,-.08)).to_track_quat('-Z','Y')
  r.view_perspective='ORTHO'
  r.view_distance=2.58
  r.view_location=(0,0,.89)
for o in bpy.context.scene.objects:
 o.select_set(False)
 if o.type=='MESH':o.data.color_attributes.active_color=o.data.color_attributes['Color']
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=bpy.data.filepath)
