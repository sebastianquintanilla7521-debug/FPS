from assets import *
from PySide6.QtGui import QImage
from PySide6.QtCore import Qt
import numpy as np
src=P('C:/Users/Sebastian/Downloads/robot textures_textures')
def read(name):
 im=QImage(str(src/('Robot_Basemesh_'+name+'.png')))
 assert not im.isNull()
 return im.scaled(2048,2048,Qt.KeepAspectRatio,Qt.SmoothTransformation).convertToFormat(QImage.Format_RGBA8888)
def save(im,name,templ):
 p=D/(name+'.png');assert im.save(str(p))
 return meta(p,P('Models/substancetext')/('fixedmotelbase_BASE_'+templ+'.png'))
base=save(read('Base_color'),'GiantPaint','BaseColor')
normal=save(read('Normal'),'GiantNormal','Normal')
metal=read('Metallic');rough=read('Roughness')
a=np.frombuffer(metal.bits(),dtype=np.uint8).reshape(-1,4)
a[:,3]=255-np.frombuffer(rough.constBits(),dtype=np.uint8).reshape(-1,4)[:,0]
packed=save(metal,'GiantMetalSmooth','URP_MetallicSmoothness')
def mat(name,template,bindings):
 p=D/(name+'.mat');t=template.read_text()
 t=t.replace('m_Name: '+template.stem,'m_Name: '+name)
 for slot,g in bindings.items():
  t=re.sub(r'(- '+slot+r':\s+m_Texture:) \{[^}]+}',r'\1 {fileID: 2800000, guid: '+g+', type: 3}',t)
 t=re.sub(r'(- _(?:BaseColor|Color): )\{[^}]+}',r'\1{r: 1, g: 1, b: 1, a: 1}',t)
 if name=='GiantShell':
  t=t.replace('m_ValidKeywords: []','m_ValidKeywords:\n  - _METALLICSPECGLOSSMAP\n  - _NORMALMAP')
  t=re.sub(r'(- _Smoothness:) [^\n]+',r'\1 1',t)
 p.write_text(t);return meta(p,template)
shell=mat('GiantShell',P('PreFabs/GameSystems/Materials/Robot_Laser.mat'),{'_BaseMap':base,'_BumpMap':normal,'_MetallicGlossMap':packed})
crt=mat('GiantCRT',P('PreFabs/GameSystems/Materials/PortalScreen_Unlit.mat'),{'_BaseMap':guid(next(P('Animations/RobotFrames').rglob('*01_Neutral.png')))})
p=D/'MotelGiant.fbx';meta(p,P('Models/Riggedmotelrobbotwjointsandcurves.fbx'));f=P(str(p)+'.meta');t=f.read_text()
a=t.index('  - first:');b=t.index('  materials:',a);entry=t[a:b]
t=t[:a]+''.join(entry.replace('Robot_Basemesh',n).replace('da1cc269210331b4ba8a1a925f184004',g) for n,g in [('GiantCRT',crt),('GiantShell',shell)])+t[b:]
f.write_text(t.replace('animationType: 2','animationType: 0').replace('importAnimation: 1','importAnimation: 0'))
for p in ['RooftopGiant','RoofEscapeCar']:meta(P('Scripts/GameSystems')/(p+'.cs'))
meta(D,P('Animations/Shotgun'))
