# MT_ID: rotary_phone_foot_ik
# MT_NAME: Rotary Phone Foot IK
# MT_CATEGORY: Rigging & Animation
# MT_VERSION: 1.0
# MT_DESCRIPTION: Add independent foot targets to the four walking legs of the Smart phone rig.
import maya.cmds as c


def parent(node):
    return node.rpartition('|')[0]


def long(node):
    return c.ls(node,long=True)[0]


def joint_chain(first):
    chain=[first]
    while True:
        children=c.listRelatives(chain[-1],children=True,type='joint',fullPath=True) or []
        if not children:
            return chain
        if len(children)!=1:
            return []
        chain.append(children[0])


def add_rig(root):
    root=long(root)
    if not c.attributeQuery('mtPoseDriver',node=root,exists=True):
        raise ValueError('Select the Smart-rigged phone body joint.')
    if c.attributeQuery('phoneIKFeet',node=root,exists=True):
        feet=c.listConnections(root+'.phoneIKFeet',s=True,d=False) or []
        if feet: c.select(feet)
        return feet
    chains=[joint_chain(j) for j in c.listRelatives(root,c=True,type='joint',f=True) or []]
    legs=[chain for chain in chains if len(chain)==9]
    if len(legs)!=4: raise ValueError('Select the phone body above its four nine-joint walking legs.')
    slider=c.listConnections(root+'.mtPoseDriver',s=True,d=False)[0]
    if c.getAttr(slider+'.tPose')>1e-5: raise ValueError('Lower the T-pose slider before adding IK.')
    tip=lambda ch:c.xform(ch[-1],q=True,ws=True,t=True)
    legs.sort(key=lambda ch:tip(ch)[0])
    span=max(tip(ch)[0] for ch in legs)-min(tip(ch)[0] for ch in legs)
    constraints={}
    for chain in legs:
        for j in chain:
            links=c.listConnections(j+'.translateX',s=True,d=False,type='parentConstraint') or []
            if len(links)!=1 or len(c.parentConstraint(links[0],q=True,tl=True) or [])!=1:
                raise ValueError('Expected one FK constraint on '+j)
            constraints[j]=links[0]
    if not c.undoInfo(q=True,state=True): raise ValueError('Enable Undo before installing IK.')
    c.undoInfo(openChunk=True,chunkName='Add phone foot IK')
    try:
        feet=[]
        base=c.createNode('transform',name='PhoneFootIK_GRP#',**({'parent':parent(root)} if parent(root) else {}))
        base=long(base)
        skeleton=long(c.createNode('transform',name='LegSolvers_GRP#',parent=base))
        c.xform(skeleton,ws=True,matrix=c.xform(root,q=True,ws=True,matrix=True))
        c.parentConstraint(root,skeleton,mo=True)
        c.scaleConstraint(root,skeleton,mo=True)
        c.setAttr(skeleton+'.visibility',0)
        c.addAttr(root,ln='phoneIKFeet',at='message',multi=True)
        tpose=c.createNode('reverse',name='FootIK_TPoseReverse#')
        c.connectAttr(slider+'.tPose',tpose+'.inputX')
        for i in range(2):
            for k,chain in enumerate(sorted(legs[2*i:2*i+2],key=lambda ch:tip(ch)[2])):
                stem=('NegX' if i==0 else 'PosX')+('_Rear' if k==0 else '_Front')
                copies=[]
                for j in chain:
                    duplicate=c.duplicate(j,parentOnly=True,name=stem+'_Solve_JNT#')[0]
                    duplicate=long(c.parent(duplicate,copies[-1] if copies else skeleton,relative=True)[0])
                    c.setAttr(duplicate+'.preferredAngle',*c.getAttr(duplicate+'.rotate')[0])
                    copies.append(duplicate)
                target=tip(chain)
                zero=long(c.createNode('transform',name=stem+'_Foot_ZERO#',parent=base))
                # Unit world axes keep handle size independent of imported rig scale.
                c.xform(zero,ws=True,matrix=[1,0,0,0,0,1,0,0,0,0,1,0,*target,1])
                r=span*.038
                foot=c.curve(n=stem+'_Foot_IK_CTRL',d=1,p=[(-r,0,0),(0,0,r),(r,0,0),(0,0,-r),(-r,0,0),(0,r*.45,0),(r,0,0)])
                foot=long(c.parent(foot,zero,relative=True)[0])
                shape=c.listRelatives(foot,s=True,f=True)[0]
                for attr,value in [('alwaysDrawOnTop',True),('lineWidth',3),('overrideEnabled',True),('overrideColor',17)]:
                    c.setAttr(shape+'.'+attr,value)
                for a in ('rx','ry','rz','sx','sy','sz','v'):
                    c.setAttr(foot+'.'+a,lock=True,keyable=False,channelBox=False)
                c.addAttr(foot,ln='footIK',at='double',min=0,max=1,dv=0,keyable=True)
                c.addAttr(foot,ln='ankleJoint',at='message')
                c.connectAttr(chain[-1]+'.message',foot+'.ankleJoint')
                c.connectAttr(foot+'.message',f'{root}.phoneIKFeet[{len(feet)}]')
                handle=c.ikHandle(sj=copies[0],ee=copies[-1],solver='ikSCsolver',name=stem+'_FootHandle#')[0]
                handle=c.parent(handle,base)[0]
                c.setAttr(handle+'.visibility',0)
                c.pointConstraint(foot,handle,mo=False)
                weight=c.createNode('multiplyDivide',name=stem+'_IKWeight#')
                c.connectAttr(foot+'.footIK',weight+'.input1X')
                c.connectAttr(tpose+'.outputX',weight+'.input2X')
                reverse=c.createNode('reverse',name=stem+'_FKWeight#')
                c.connectAttr(weight+'.outputX',reverse+'.inputX')
                for j,driver in zip(chain,copies):
                    con=constraints[j]
                    c.parentConstraint(driver,j,mo=False,weight=0)
                    aliases=c.parentConstraint(con,q=True,wal=True)
                    if len(aliases)!=2: raise ValueError('Could not attach IK to '+j)
                    c.connectAttr(reverse+'.outputX',con+'.'+aliases[0])
                    c.connectAttr(weight+'.outputX',con+'.'+aliases[1])
                    c.setAttr(con+'.interpType',2)
                feet.append(foot)
        c.select(feet)
    except Exception:
        c.undoInfo(closeChunk=True)
        c.undo()
        raise
    c.undoInfo(closeChunk=True)
    return feet


def match(*_):
    feet=c.ls(sl=True,long=True) or []
    if not feet or any(not c.attributeQuery('ankleJoint',node=f,exists=True) for f in feet):
        raise ValueError('Select one or more gold foot controls.')
    c.undoInfo(openChunk=True,chunkName='Match feet and enable IK')
    try:
        for f in feet:
            ankle=c.listConnections(f+'.ankleJoint',s=True,d=False)[0]
            c.xform(f,ws=True,t=c.xform(ankle,q=True,ws=True,t=True))
            c.setAttr(f+'.footIK',1)
    finally:
        c.undoInfo(closeChunk=True)


def show():
    win='mtRotaryPhoneFootIK'
    if c.window(win,exists=True): c.deleteUI(win)
    c.window(win,title='Rotary Phone Foot IK')
    c.columnLayout(adjustableColumn=True,rowSpacing=8)
    c.text(label='Pick the body joint to install, then select a gold foot control.')
    def install(*_):
        joints=c.ls(sl=True,type='joint',long=True) or []
        if len(joints)!=1: raise ValueError('Select the phone body joint.')
        add_rig(joints[0])
    c.button(label='Add / select four foot controls',command=install)
    c.button(label='Match selected feet to current pose and enable IK',command=match)
    c.showWindow(win)


if __name__=='__main__':
    show()
