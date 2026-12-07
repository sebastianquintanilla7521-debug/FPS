import sys,pathlib,re
sys.path.insert(0,str(pathlib.Path('BossWork~').resolve()))
from assets import *
import bpy, math
from mathutils import Vector as V,Quaternion as Q
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str((D/'MotelGiant.fbx').resolve()))
for o in bpy.context.scene.objects:
 if o.type=='MESH':
  assert o.data.uv_layers.active
  n=[o.data.corner_normals[p.loop_start].vector.dot(p.normal) for p in o.data.polygons]
  print('NORMALS',o.name,round(sum(a<-.2 for a in n)/len(n),3))
clip=(D/'Peel Motel Roof.anim').read_text()
paths=re.findall('^    path: (.+)$',clip,re.M)
for p in set(paths):
 if '/MotelGiant/' not in p:continue
 parts=p.split('/MotelGiant/')[1].split('/');ob=bpy.data.objects['RoofGiant']
 for name in parts:
  ob=next((ch for ch in ob.children if ch.name==name),None);assert ob, p
s=P('Scenes/Terrain.unity').read_text()
ids=re.findall(r'^--- !u!\d+ &(-?\d+)',s,re.M)
assert len(ids)==len(set(ids))
for i in re.findall(r'\{fileID: (245015\d+)\}',s):assert i in ids,i
assert 'm_DefaultState: {fileID: -8523741978504872655}' in (D/'Motel Giant Reveal.controller').read_text()
# Evaluate serialized right-arm keys independently against the lifted panel.
def tracks(section,end):
 h=clip.split(section+':\n')[1].split(end+':')[0];out={}
 for c in h.split('  - curve:\n')[1:]:
  out[re.search(r'    path: ([^\n]+)',c)[1]]= [V(tuple(map(float,m))) for m in re.findall(r'value: \{x: ([-.\d]+), y: ([-.\d]+), z: ([-.\d]+)',c)]
 return out
r=tracks('m_EulerCurves','m_PositionCurves');d=tracks('m_PositionCurves','m_ScaleCurves')
rot=lambda a,v:Q(V(a),math.radians(v))
def unity(v):return rot((0,1,0),v.y)@rot((1,0,0),v.x)@rot((0,0,1),v.z)
prefix='Giant Rig/Reveal Motion/MotelGiant/Chest/RightShoulder'
S,E,W=[V(p) for p in [(.12,11.04,4.52),(.49,10.51,12.83),(.97,9.66,18.98)]]
for i in range(2,8):
 q=unity(r[prefix][i]);r2=unity(r[prefix+'/RightElbow'][i])
 w=V((178,52,85))+d['Giant Rig/Reveal Motion'][i]+rot((0,1,0),-90)@((S+q@(E-S+r2@(W-E)))*.72)
 hinge=V((180,58.5,103.1));target=hinge+unity(r['Roof Hinge'][i])@(V((169.8,58.7,92.4))-hinge)
 print('GRIP',i,round((target-w).length,3))
print('BINDINGS VERIFIED',len(set(paths)))
