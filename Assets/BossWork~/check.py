import bpy,sys
from mathutils import Vector
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=sys.argv[-1])
for o in bpy.context.scene.objects:
 if o.type=='MESH':
  pts=[o.matrix_world@Vector(p) for p in o.bound_box]
  print('BOUNDS',o.name,tuple(round(min(p[i] for p in pts),1) for i in range(3)),tuple(round(max(p[i] for p in pts),1) for i in range(3)),list(s.name for s in o.material_slots))
 else:print('PIVOT',o.name, list(o.matrix_world.translation))
