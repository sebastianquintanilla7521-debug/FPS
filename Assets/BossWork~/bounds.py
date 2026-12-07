import bpy,re,pathlib,sys,math
from mathutils import Matrix,Vector,Quaternion
from mathutils.bvhtree import BVHTree
base=pathlib.Path.cwd(); s=(base/'Scenes/Terrain.unity').read_text();docs=re.split(r'(?m)^--- !u!',s)[1:]
trans={};inst={};gos={}; candidates=[]
def vals(b,key,axes):
 m=re.search(key+r': \{([^}]+)',b)
 return [float(re.search(a+r': ([-\d.Ee+]+)',m[1])[1]) for a in axes]
for d in docs:
 k,n=d.splitlines()[0].split(' &');n=int(n.split()[0])
 if k=='4' and ' stripped' not in d.splitlines()[0]:
  trans[n]=(int(re.search(r'm_Father: \{fileID: (\d+)',d)[1]),Matrix.LocRotScale(Vector(vals(d,'m_LocalPosition','xyz')),Quaternion(vals(d,'m_LocalRotation','wxyz')),Vector(vals(d,'m_LocalScale','xyz'))))
 if k=='1001':
  h=d.split('m_RemovedComponents:')[0];guid=re.search(r'm_SourcePrefab: \{fileID: \d+, guid: (\w+)',d)
  if not guid:continue
  rootprops={}
  for fid,prop,val in re.findall(r'target: \{fileID: (-?\d+), guid: \w+, type: \d+}\s+propertyPath: (.+)\n      value: ([^\n]*)',h):
   rootprops.setdefault(fid,{})[prop]=val
  props=rootprops.get('-8679921383154817045',{})
  pos=lambda key,axis,default:[float(props.get(key+'.'+a,default[i])) for i,a in enumerate(axis)]
  inst[n]=(int(re.search(r'm_TransformParent: \{fileID: (\d+)',d)[1]),Matrix.LocRotScale(Vector(pos('m_LocalPosition','xyz',[0]*3)),Quaternion(pos('m_LocalRotation','wxyz',[1,0,0,0])),Vector(pos('m_LocalScale','xyz',[1]*3))))
  if props:candidates.append((n,guid[1],next((p['m_Name'] for p in rootprops.values() if 'm_Name' in p),'')))
 if k=='4' and ' stripped' in d.splitlines()[0]:trans[n]=int(re.search(r'm_PrefabInstance: \{fileID: (\d+)',d)[1])
def world(t):
 if not t:return Matrix.Identity(4)
 v=trans.get(t,(0,Matrix.Identity(4)))
 if isinstance(v,int):v=inst.get(v,(0,Matrix.Identity(4)))
 return world(v[0])@v[1]
paths={re.search('guid: (\w+)',m.read_text())[1]:str(m)[:-5] for m in (base/'Models').glob('*.fbx.meta')}
cache={}
for n,g,name in candidates:
 if g not in paths:continue
 par,mat=inst[n];m=world(par)@mat
 if (m.translation-Vector((169.8,55.21,99.96))).length>35:continue
 if g not in cache:
  bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=paths[g])
  vs=[];polys=[]
  for ob in bpy.context.scene.objects:
   if ob.type!='MESH':continue
   offset=len(vs)
   for v in ob.data.vertices:
    p=ob.matrix_world@v.co;vs.append(Vector((-p.x,p.z,-p.y)))
   polys.extend([offset+i for i in f.vertices] for f in ob.data.polygons)
  cache[g]=(vs,polys)
 vs,polys=cache[g]; tree=BVHTree.FromPolygons([m@v for v in vs],polys)
 loc,norm,idx,dist=tree.ray_cast(Vector((169.8,56.6,99.96)),Vector((0,1,0)),22)
 if loc:print('EXTENT',[(min((m@v)[i] for v in vs),max((m@v)[i] for v in vs)) for i in range(3)]);print('HIT',name,n,paths[g],list(loc),flush=True)

