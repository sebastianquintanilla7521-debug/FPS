exec(open('BossWork~/load.py').read())
import maya.api.OpenMaya as om
from maya import mel
import os, math
def point(n,p,parent=None):
 g=c.createNode('transform',n=n,p=parent) if parent else c.createNode('transform',n=n)
 c.xform(g,ws=True,t=p)
 return g
root=point('RoofGiant',(0,0,0))
chest=point('Chest',(76,786,-11),root)
head=point('Head',(-459,1652,-3),chest)
tail=point('TailPivot',(76,786,-11),root)
parts={}
for side,s in [('Left',-1),('Right',1)]:
 par=chest
 for k,p in [('Shoulder',(-12,1104,452*s)),('Elbow',(-49,1051,1283*s)),('Wrist',(-97,966,1898*s))]:
  par=point(side+k,p,par)
  parts[side,k]=par
materials={}
for n in ['GiantShell','GiantCRT']:
 mat=c.shadingNode('lambert',asShader=True,name=n)
 sg=c.sets(renderable=True,noSurfaceShader=True,empty=True,name=n+'SG')
 c.connectAttr(mat+'.outColor',sg+'.surfaceShader')
 materials[n]=sg
groups={}
facePoints=[]; normals=[]
for path in c.ls(type='mesh',ni=True,l=True):
 if not path.startswith('|polySurface697|'):continue
 sel=om.MSelectionList();sel.add(path); dag=sel.getDagPath(0); mesh=om.MFnMesh(dag)
 if '|LeftArm1|' in path or '|RightArm1|' in path:
  side='Left' if '|LeftArm1|' in path else 'Right'
  count=sum(1 for x in path.split('|') if 'loop_CTRL' in x)
  p=parts[side,'Wrist' if count>=3 else 'Elbow' if count==2 else 'Shoulder']
 elif '598Shape' in path:p=head
 elif '|Tail|' in path:p=tail
 else:p=chest
 dest=c.createNode('transform',n='Plate#')
 sl=om.MSelectionList();sl.add(dest)
 obj=om.MFnMesh().copy(dag.node(),sl.getDependNode(0))
 new=om.MFnMesh(obj); pts=mesh.getPoints(om.MSpace.kWorld)
 new.setPoints(pts)
 # Bake normals through the original transform as well.
 ns=mesh.getNormals(om.MSpace.kWorld)
 new.setNormals(ns)
 if dag.inclusiveMatrix().det3x3()<0:
  faceids=[];verts=[];vectors=[]
  for fi in range(mesh.numPolygons):
   for vi in mesh.getPolygonVertices(fi):
    faceids.append(fi);verts.append(vi);vectors.append(mesh.getFaceVertexNormal(fi,vi,om.MSpace.kWorld))
  c.polyNormal(dest,normalMode=0,userNormalMode=0,constructionHistory=False)
  sl2=om.MSelectionList();sl2.add(c.listRelatives(dest,shapes=True,fullPath=True)[0])
  om.MFnMesh(sl2.getDagPath(0)).setFaceVertexNormals(vectors,faceids,verts)
 shaders,ids=mesh.getConnectedShaders(dag.instanceNumber())
 fac=[i for i,v in enumerate(ids) if v>=0 and 'robotface' in om.MFnDependencyNode(shaders[v]).name().lower()]
 c.sets(dest,e=True,forceElement=materials['GiantShell'])
 if fac:
  c.sets([dest+'.f[%d]'%i for i in fac],e=True,forceElement=materials['GiantCRT'])
  if p==head:
   for i in fac:
    facePoints.extend(tuple(pts[j])[:3] for j in mesh.getPolygonVertices(i))
    normals.append(mesh.getPolygonNormal(i,om.MSpace.kWorld))
 groups.setdefault(p,[]).append(dest)
for p,items in groups.items():
 merged=c.polyUnite(items,ch=False,mergeUVSets=1,n=p+'Mesh')[0] if len(items)>1 else items[0]
 c.parent(merged,p)
assert facePoints,'Missing head screen faces'
center=om.MPoint(*(sum(v[j] for v in facePoints)/len(facePoints) for j in range(3)))
normal=sum(normals,om.MVector()).normal()
point('ScreenCenter',tuple(center)[:3],head)
point('ScreenForward',tuple(center+normal*100)[:3],head)
point('ModelFront',(-100,0,0),root)
c.select(root)
c.loadPlugin('fbxmaya',quiet=True)
mel.eval('FBXResetExport; FBXExportInputConnections -v false; FBXExportAnimationOnly -v false; FBXExportConstraints -v false; FBXExportCameras -v false; FBXExportLights -v false; FBXExportSkins -v false; FBXExportTangents -v true;')
mel.eval('FBXExport -f "'+os.path.abspath('Animations/RoofGiant/MotelGiant.fbx').replace(chr(92),'/')+'" -s')
print('EXPORTED',groups.keys(),center,normal)

