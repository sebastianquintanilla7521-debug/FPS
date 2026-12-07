import re,pathlib
s=pathlib.Path('Scenes/Terrain.unity').read_text()
for b in s.split('--- !u!1001 &')[1:]:
 h=b.split('--- !u!')[0]; props=dict(re.findall(r'propertyPath: ([^\n]+)\n      value: ([^\n]*)',h))
 name=props.get('m_Name','')
 if not re.search('roof|floor|room',name,re.I) or 'm_TransformParent: {fileID: 1409612507}' not in h:continue
 pos=[float(props.get('m_LocalPosition.'+axis,0))+off for axis,off in zip('xyz',[156.27383,51.67817,79.03045])]
 if abs(pos[0]-169.8)<13 and abs(pos[2]-99.95)<13:print(name,pos,b.splitlines()[0])
