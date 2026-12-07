exec(open('BossWork~/load.py').read())
with open('BossWork~/info','w') as out:
 for x in c.ls(type='nurbsCurve',l=True)+c.ls(type='joint',l=True):
  print('NODE',x, [round(v,2) for v in c.xform(x.rsplit('|',1)[0] if c.nodeType(x)=='nurbsCurve' else x,q=True,ws=True,rp=True)],file=out)
 for x in c.ls(type='mesh',ni=True,l=True):
  print('GEO',x,[round(v,1) for v in c.exactWorldBoundingBox(x)], c.listConnections(x,type='shadingEngine'),file=out)
 for x in ['Robot_Basemesh_MAT','RobotFAce_MAT','Robot_Basemesh','RobotFAce']:
  print('TEX',x,[c.getAttr(f+'.fileTextureName') for f in c.ls(c.listHistory(x),type='file')],file=out)
