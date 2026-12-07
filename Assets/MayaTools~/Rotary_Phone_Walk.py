# MT_ID: rotary_phone_walk
# MT_NAME: Rotary Phone Walk Cycle
# MT_CATEGORY: Rigging & Animation
# MT_VERSION: 1.0
# MT_DESCRIPTION: Key an editable 24-frame walk on the six-branch phone spider FK rig.
import math
import maya.cmds as c
from maya.api import OpenMaya as om

V = om.MVector
TAU = 2*math.pi


def xyz(node):
    return V(c.xform(node,q=True,ws=True,t=True))


def rotation(matrix):
    return om.MTransformationMatrix(matrix).rotation(asQuaternion=True).asMatrix()


def chain_controls(root):
    knob = (c.listConnections(root+'.mtPoseDriver',s=True,d=False) or [None])[0] if c.attributeQuery('mtPoseDriver',node=root,exists=True) else None
    if not knob or abs(c.getAttr(knob+'.tPose'))>.00001:
        raise ValueError('Select the Smart-rigged body joint and lower its T-pose slider fully.')
    def ctrl(j):
        drivers=c.listConnections(j+'.translateX',s=True,d=False,type='parentConstraint') or []
        targets=c.parentConstraint(drivers[0],q=True,targetList=True) if len(drivers)==1 else []
        if len(targets)!=1:
            raise ValueError('Missing FK control for '+j)
        return c.ls(targets[0],long=True)[0]
    chains=[]
    for branch in c.listRelatives(root,children=True,type='joint',fullPath=True) or []:
        chain=[branch]
        while True:
            kids=c.listRelatives(chain[-1],children=True,type='joint',fullPath=True) or []
            if not kids: break
            if len(kids)>1: raise ValueError('Expected an unbranched phone appendage.')
            chain.append(kids[0])
        chains.append(([xyz(j) for j in chain],[ctrl(j) for j in chain]))
    if sorted(len(p) for p,_ in chains)!=[5,6,9,9,9,9]:
        raise ValueError('This cycle expects the phone skeleton with four 9-joint legs and the two shorter accessory chains.')
    return ctrl(root),chains


def solve(points,offset,foot):
    count=len(points)
    lengths=[(b-a).length() for a,b in zip(points,points[1:])]
    anchor=points[0]+offset
    # Distribute the lift through the cord arch before enforcing segment lengths.
    delta=foot-points[-1]
    q=[p+offset*(1-i/(count-1))+delta*(i/(count-1)) for i,p in enumerate(points)]
    for _ in range(35):
        q[-1]=foot
        for i in range(count-2,-1,-1):
            q[i]=q[i+1]+(q[i]-q[i+1]).normal()*lengths[i]
        q[0]=anchor
        for i in range(1,count):
            q[i]=q[i-1]+(q[i]-q[i-1]).normal()*lengths[i-1]
        if (q[-1]-foot).length()<sum(lengths)*.00001: break
    return q


def build(root,start=1):
    body,chains=chain_controls(root)
    if c.upAxis(q=True,axis=True)!='y':
        raise ValueError('This phone cycle uses the original Y-up, +Z-forward orientation.')
    if not c.undoInfo(q=True,state=True): raise ValueError('Enable Maya Undo first.')
    center=xyz(root)
    legs=sorted((ch for ch in chains if len(ch[0])==9),key=lambda ch:ch[0][-1].x)
    phases={}
    for side in range(2):
        ordered=sorted(legs[2*side:2*side+2],key=lambda ch:ch[0][-1].z)
        for rank,(_,controls) in enumerate(ordered):
            phases[controls[0]]=.5*((rank+side)%2)
    size=max(p[-1].x for p,_ in legs)-min(p[-1].x for p,_ in legs)
    base_translate=V(c.getAttr(body+'.translate')[0])
    parent=c.listRelatives(body,parent=True,fullPath=True)[0]
    inv_parent=om.MMatrix(c.xform(parent,q=True,ws=True,m=True)).inverse()
    rest={}
    for _,controls in chains:
        for ctrl in controls[:-1]:
            local=rotation(om.MMatrix(c.xform(ctrl,q=True,os=True,matrix=True)))
            world=rotation(om.MMatrix(c.xform(ctrl,q=True,ws=True,matrix=True)))
            rest[ctrl]=(world,(local.inverse()*world).inverse(),c.getAttr(ctrl+'.rotateOrder'))
    c.undoInfo(openChunk=True,chunkName='Key phone walk')
    try:
        layer=c.animLayer('PhoneSpider_Walk#',override=True)
        for obj,attr in [(body,'translate')]+[(ctrl,'rotate') for ctrl in rest]:
            for axis in 'XYZ':
                c.animLayer(layer,e=True,attribute=obj+'.'+attr+axis)
        def key(obj,attr,value,t):
            for axis,val in zip('XYZ',value):
                c.setKeyframe(obj,at=attr+axis,animLayer=layer,t=t,v=val,noResolve=True,itt='linear',ott='linear')
        for frame in range(0,25,2):
            t=(frame%24)/24.
            offset=size*V(.011*math.sin(TAU*t),.009*(1-math.cos(2*TAU*t)),.002*math.sin(2*TAU*t))
            key(body,'translate',base_translate+offset*inv_parent,start+frame)
            for points,controls in chains:
                if len(points)==9:
                    phase=(t+phases[controls[0]])%1
                    swing=phase<1/3
                    u=phase*3 if swing else (phase-1/3)*1.5
                    forward=(u*u*(3-2*u)-.5) if swing else .5-u
                    lift=math.sin(math.pi*u)**2 if swing else 0.
                    sign=1 if points[-1].x>center.x else -1
                    foot=points[-1]+size*V(sign*.012*lift,.053*lift,.15*forward)
                else:
                    # The handset lags the body; the rear lead flicks in the opposite phase.
                    sign=1 if len(points)==6 else -1
                    foot=points[-1]+size*V(.009*math.sin(TAU*t)*sign,
                        .012*(1+math.sin(TAU*t-.7)*sign),.023*math.sin(TAU*t-.5)*sign)
                q=solve(points,offset,foot)
                parent_delta=om.MMatrix()
                for i,ctrl in enumerate(controls[:-1]):
                    turn=(points[i+1]-points[i]).rotateTo(q[i+1]-q[i]).asMatrix()
                    world,parent_inv,order=rest[ctrl]
                    local=world*turn*parent_delta.inverse()*parent_inv
                    angles=om.MTransformationMatrix(local).rotation()
                    angles.reorderIt(order)
                    key(ctrl,'rotate',[math.degrees(a) for a in angles],start+frame)
                    parent_delta=turn
        c.playbackOptions(minTime=start,maxTime=start+23)
        c.currentTime(start)
    except Exception:
        c.undoInfo(closeChunk=True)
        c.undo()
        raise
    c.undoInfo(closeChunk=True)
    return layer


def show():
    win='mtPhoneSpiderWalk'
    if c.window(win,exists=True): c.deleteUI(win)
    c.window(win,title='Rotary Phone Walk Cycle',widthHeight=(390,145))
    c.columnLayout(adjustableColumn=True,rowSpacing=8,columnAttach=('both',10))
    c.text(label='Select the phone body joint in its neutral pose.',align='left')
    start=c.intFieldGrp(label='First frame',value1=1)
    def go(*_):
        try:
            js=c.ls(sl=True,type='joint',long=True) or []
            if len(js)!=1: raise ValueError('Select the body joint alone.')
            layer=build(js[0],c.intFieldGrp(start,q=True,value1=True))
            c.inViewMessage(amg='Created '+layer,pos='midCenter',fade=True)
        except Exception as exc: c.warning(str(exc))
    c.button(label='Key 24-frame walk on a new layer',command=go)
    c.showWindow(win)


if __name__=='__main__':
    show()
