from assets import *
f=P('Scenes/Terrain.unity');raw=f.read_bytes();s=raw.decode('utf-8');crlf='\r\n' in s;s=s.replace('\r\n','\n')
boss=2450150000
assert str(boss) not in s
def ref(n):return '{fileID: '+str(n)+'}'
def asset(p,n,typ=3):return '{fileID: %s, guid: %s, type: %s}'%(n,guid(p),typ)
def group(n,name,pos,parent,children,components=[]):
 return f"""--- !u!1 &{n}
GameObject:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  serializedVersion: 6
  m_Component:
"""+''.join('  - component: '+ref(k)+'\n' for k in [n+1]+components)+f"""  m_Layer: 0
  m_Name: {name}
  m_TagString: Untagged
  m_Icon: {{fileID: 0}}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &{n+1}
Transform:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {ref(n)}
  serializedVersion: 2
  m_LocalRotation: {{x: 0, y: 0, z: 0, w: 1}}
  m_LocalPosition: {{x: {pos[0]}, y: {pos[1]}, z: {pos[2]}}}
  m_LocalScale: {{x: 1, y: 1, z: 1}}
  m_ConstrainProportionsScale: 0
  m_Children:"""+ ('\n'+''.join('  - '+ref(k)+'\n' for k in children) if children else ' []\n')+f'  m_Father: {ref(parent)}\n  m_LocalEulerAnglesHint: {{x: 0, y: 0, z: 0}}\n'
def stripped(n,fid,g,instance):
 return f'--- !u!4 &{n} stripped\nTransform:\n  m_CorrespondingSourceObject: {{fileID: {fid}, guid: {g}, type: 3}}\n  m_PrefabInstance: {ref(instance)}\n  m_PrefabAsset: {{fileID: 0}}\n'
root=boss;hinge=boss+10;actor=boss+20;motion=boss+30;model=boss+40;car=boss+50;roof=boss+51
clip=asset(D/'Peel Motel Roof.anim',7400000,2)
carGuid='f459255e75f96aa409d21a441104b5bd';roofGuid=guid(P('Models/Roofpiecealternet.fbx'));modelGuid=guid(D/'MotelGiant.fbx')
positions=[(188,57,88),(195,58,104),(173,57,108),(157,56,99)]
way=[boss+60+i*2 for i in range(len(positions))]
# Origin at the room to keep scene focus and the rig handles near the model.
origin=(178,52,85)
def local(p):return tuple(round(a-b,4) for a,b in zip(p,origin))
docs=group(root,'Motel Roof Giant',origin,0,[hinge+1,actor+1]+[i+1 for i in way],[root+2,root+3])
docs+=group(hinge,'Roof Hinge',local((180,58.5,103.1)),root+1,[roof])
docs+=group(actor,'Giant Rig',(0,0,0),root+1,[motion+1])
docs+=group(motion,'Reveal Motion',(0,0,0),actor+1,[model+1])
for i,p in enumerate(positions):docs+=group(way[i],'Roof Patrol '+str(i+1),local(p),root+1,[])
docs+=f"""--- !u!114 &{root+2}
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {ref(root)}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {asset(P('Scripts/GameSystems/RooftopGiant.cs'),11500000)}
  m_Name:
  m_EditorClassIdentifier:
  actor: {ref(actor+1)}
  escapeCar: {ref(car)}
  reveal: {clip}
  patrolPoints:
"""+''.join('  - '+ref(i+1)+'\n' for i in way)+f"  laserMaterial: {asset(P('PreFabs/GameSystems/Materials/Robot_Laser.mat'),2100000,2)}\n"
for k,frm in [('startupDot','01_Dot'),('startupLine','02_Line'),('neutral','01_Neutral'),('tense','01_Tense'),('glare','02_Glare'),('glitch','03_Glitch')]:
 docs+=f"  {k}: {asset(next(P('Animations/RobotFrames').rglob('*'+frm+'.png')),2800000)}\n"
docs+=f"""  patrolSpeed: 3.5
  headDegreesPerSecond: 110
--- !u!111 &{root+3}
Animation:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {ref(root)}
  m_Enabled: 1
  serializedVersion: 3
  m_Animation: {clip}
  m_Animations:
  - {clip}
  m_WrapMode: 0
  m_PlayAutomatically: 0
  m_AnimatePhysics: 0
  m_CullingType: 0
--- !u!1001 &{model}
PrefabInstance:
  m_ObjectHideFlags: 0
  serializedVersion: 2
  m_Modification:
    serializedVersion: 3
    m_TransformParent: {ref(motion+1)}
    m_Modifications:
"""
tf=-8679921383154817045
for prop,v in [('m_Name','MotelGiant')]+[('m_LocalScale.'+a,.72) for a in 'xyz']+[('m_LocalRotation.'+a,v) for a,v in zip('xyzw',[0,-.70710678,0,.70710678])]+[('m_LocalPosition.'+a,0) for a in 'xyz']:
 target=919132149155446097 if prop=='m_Name' else tf
 docs+=f'    - target: {{fileID: {target}, guid: {modelGuid}, type: 3}}\n      propertyPath: {prop}\n      value: {v}\n      objectReference: {{fileID: 0}}\n'
docs+=f'    m_RemovedComponents: []\n    m_RemovedGameObjects: []\n    m_AddedGameObjects: []\n    m_AddedComponents: []\n  m_SourcePrefab: {{fileID: 100100000, guid: {modelGuid}, type: 3}}\n'
docs+=stripped(model+1,tf,modelGuid,model)+stripped(roof,tf,roofGuid,629950102)+stripped(car,73333456218158346,carGuid,425758249)
a=s.index('--- !u!1001 &629950102\n');b=s.index('--- !u!',a+5);r=s[a:b]
r=r.replace('m_TransformParent: {fileID: 0}','m_TransformParent: '+ref(hinge+1))
for axis,value in zip('xyz',[18.16,-1.47,-23.54]):
 r=re.sub(r'(propertyPath: m_LocalPosition\.'+axis+r'\n      value: )[^\n]+',lambda m:m[1]+str(value),r)
s=s[:a]+r+s[b:]
s=s.replace('  - {fileID: 629950102}\n','  - '+ref(root+1)+'\n')
i=s.index('--- !u!1660057539');s=s[:i]+docs+s[i:]
f.write_bytes((s.replace('\n','\r\n') if crlf else s).encode('utf-8'))
