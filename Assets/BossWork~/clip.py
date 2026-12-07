import sys,pathlib,math,re,zlib
sys.path.insert(0,str(pathlib.Path('BossWork~').resolve()))
from assets import *
from mathutils import Vector as V, Quaternion as Q
template=P('Animations/Shotgun/Shotgun_Fire.anim')
s=template.read_text()
def between(a,b):return s.split(a,1)[1].split(b,1)[0]
rot={};pos={}
rig='Giant Rig/Reveal Motion';model=rig+'/MotelGiant/Chest/'
times=[0,.45,1.05,1.4,2.0,2.65,3.25,3.7,4.35]
angles=[0,0,0,2,18,48,73,76,76]
motion=[(0,-3,-1),(0,-1,0),(0,0,0),(0,0,.3),(0,.8,1),(0,2.5,3),(0,5.4,8),(0,5.6,8.4),(0,4,7)]
pos[rig]=motion
rot['Roof Hinge']=[(a,0,0) for a in angles]
yaw=Q(V((0,1,0)),math.radians(-90));inv=yaw.inverted()
S,E,W=[V(p) for p in [(.12,11.04,4.52),(.49,10.51,12.83),(.97,9.66,18.98)]]
A=E-S;B=W-E
def rad(q):
 e=q.to_euler('ZXY');return tuple(round(math.degrees(x),4) for x in e)
def solve(goal):
 d=goal-S;length=min(A.length+B.length-.01,max(abs(A.length-B.length)+.01,d.length));u=d.normalized()
 side=V((-.6,1,.2));side=(side-u*side.dot(u)).normalized()
 along=(A.length**2-B.length**2+length**2)/(2*length)
 elbow=S+u*along+side*math.sqrt(max(0,A.length**2-along**2))
 q=A.rotation_difference(elbow-S)
 r=B.rotation_difference(q.inverted()@(S+u*length-elbow))
 return rad(q),rad(r)
right=[];elbow=[]
for i,(angle,offset) in enumerate(zip(angles,motion)):
 edge=V((169.8,58.7,92.4));hinge=V((180,58.5,103.1))
 grip=hinge+Q(V((1,0,0)),math.radians(angle))@(edge-hinge)
 # Draw hand back as the panel reaches its stop.
 if i==0:grip+=V((1.6,2.6,-2.2))
 if i==1:grip+=V((.8,1,-1))
 if i==8:grip+=V((2,-2,-2))
 target=inv@(grip-V((178,52,85))-V(offset))/.72
 a,b=solve(target);right.append(a);elbow.append(b)
rot[model+'RightShoulder']=right;rot[model+'RightShoulder/RightElbow']=elbow
rot[model+'RightShoulder/RightElbow/RightWrist']=[(v,0,0) for v in [8,12,18,18,15,6,-9,-13,-6]]
rot[model+'LeftShoulder']=[(x,y,0) for x,y in zip([-18,-14,-8,-8,-5,4,9,10,8],[38,43,48,48,54,62,64,62,55])]
rot[model+'LeftShoulder/LeftElbow']=[(0,y,0) for y in [52,57,64,68,72,68,60,55,52]]
rot[model+'Head']=[(0,y,z) for y,z in zip([10,7,3,1,0,-3,-5,-4,0],[5,0,-5,-7,-4,0,4,4,0])]
def vec(v):return '{x: %.6f, y: %.6f, z: %.6f}'%tuple(v)
def curve(vals,vector):
 fmt=vec if vector else str;zero=fmt((0,0,0)) if vector else '0'
 t='    curve:\n' if not vector else '  - curve:\n'
 t+='      serializedVersion: 2\n      m_Curve:\n'
 for time,v in zip(times,vals):
  t+=f'      - serializedVersion: 3\n        time: {time}\n        value: {fmt(v)}\n        inSlope: {zero}\n        outSlope: {zero}\n        tangentMode: 0\n        weightedMode: 0\n        inWeight: {zero}\n        outWeight: {zero}\n'
 return t+'      m_PreInfinity: 2\n      m_PostInfinity: 2\n      m_RotationOrder: 4\n'
def tracks(d):return ''.join(curve(v,True)+'    path: '+k+'\n' for k,v in d.items())
def insert(s,a,b,t):return s.split(a,1)[0]+a+t+b+s.split(b,1)[1]
s=insert(s,'  m_EulerCurves:\n','  m_PositionCurves:',tracks(rot))
s=insert(s,'  m_PositionCurves:\n','  m_ScaleCurves:',tracks(pos))
bind='';editor=''
for d,attribute,tag in [(pos,1,'m_LocalPosition'),(rot,4,'localEulerAnglesRaw')]:
 for path,v in d.items():
  bind+=f'    - serializedVersion: 2\n      path: {zlib.crc32(path.encode())}\n      attribute: {attribute}\n      script: {{fileID: 0}}\n      typeID: 4\n      customType: {4 if attribute==4 else 0}\n      isPPtrCurve: 0\n      isIntCurve: 0\n      isSerializeReferenceCurve: 0\n      metaData: 0\n'
  for i,axis in enumerate('xyz'):
   editor+='  - serializedVersion: 2\n'+curve([v1[i] for v1 in v],False)+f'    attribute: {tag}.{axis}\n    path: {path}\n    classID: 4\n    script: {{fileID: 0}}\n    flags: 0\n'
s=insert(s,'    genericBindings:\n','    pptrCurveMapping:',bind)
s=insert(s,'  m_EditorCurves:\n','  m_EulerEditorCurves:',editor)
s=s.replace('Shotgun_Fire','Peel Motel Roof').replace('m_StopTime: 0.18','m_StopTime: 4.35')
out=D/'Peel Motel Roof.anim';out.write_text(s);meta(out,template)
print('AUTHORED',len(pos)+len(rot),'tracks',times[-1])
