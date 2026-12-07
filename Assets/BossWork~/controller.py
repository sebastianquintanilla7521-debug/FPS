from assets import *
d=P('Animations/Enemy.controller').read_text()
def doc(key):return re.search(r'^--- !u!'+key+r'\n.*?(?=^--- !u!|\Z)',d,re.S|re.M)[0]
ctrl=doc('91 &9100000').replace('m_Name: Enemy','m_Name: Motel Giant Reveal')
ctrl=re.sub(r'  m_AnimatorParameters:.*?  m_AnimatorLayers:', '  m_AnimatorParameters: []\n  m_AnimatorLayers:',ctrl,flags=re.S)
sm=doc('1107 &6471446526118367339');sm=re.sub(r'(m_ChildStates:\n    - serializedVersion: 1\n      m_State: [^\n]+\n      m_Position: [^\n]+\n).*?  m_ChildStateMachines:',lambda m:m[1]+'  m_ChildStateMachines:',sm,flags=re.S)
st=doc('1102 &-8523741978504872655');st=re.sub(r'm_Transitions:.*?  m_StateMachineBehaviours:', 'm_Transitions: []\n  m_StateMachineBehaviours:',st,flags=re.S)
clip=D/'Peel Motel Roof.anim';clip.write_text(clip.read_text().replace('m_Legacy: 1','m_Legacy: 0'))
st=re.sub(r'  m_Name: .*','  m_Name: Peel Motel Roof',st);st=re.sub(r'm_Motion: .*','m_Motion: {fileID: 7400000, guid: '+guid(clip)+', type: 2}',st)
p=D/'Motel Giant Reveal.controller';p.write_text(d.split('--- !u!')[0]+ctrl+sm+st);meta(p,P('Animations/Enemy.controller'))
f=P('Scenes/Terrain.unity');raw=f.read_bytes();s=raw.decode().replace('\r\n','\n')
src=P('PreFabs/Enemy.prefab').read_text();anim=re.search(r'^--- !u!95 &\d+\nAnimator:\n.*?(?=^--- !u!|\Z)',src,re.M|re.S)[0]
anim=re.sub(r'^--- !u!95 &\d+','--- !u!95 &2450150003',anim)
anim=re.sub(r'm_GameObject: .*','m_GameObject: {fileID: 2450150000}',anim)
anim=re.sub(r'm_Avatar: .*','m_Avatar: {fileID: 0}',anim)
anim=re.sub(r'm_Controller: .*','m_Controller: {fileID: 9100000, guid: '+guid(p)+', type: 2}',anim)
anim=re.sub(r'm_ApplyRootMotion: \d','m_ApplyRootMotion: 0',anim)
s=re.sub(r'^--- !u!111 &2450150003\n.*?(?=^--- !u!)',lambda m:anim,s,flags=re.M|re.S)
f.write_bytes((s.replace('\n','\r\n') if b'\r\n' in raw else s).encode())
