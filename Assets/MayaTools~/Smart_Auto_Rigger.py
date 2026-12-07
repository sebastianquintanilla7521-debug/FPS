# MT_ID: smart_auto_rigger
# MT_NAME: Smart Auto Rigger
# MT_CATEGORY: Rigging & Animation
# MT_VERSION: 1.3
# MT_DESCRIPTION: Name and parent placed joints, build FK circle controls and blend to a saved T-pose.
import math
import re
from maya.api import OpenMaya as om
import maya.cmds as c
from maya import OpenMayaUI
from PySide6 import QtCore as Q, QtWidgets as W
from shiboken6 import wrapInstance
from mt_theme import STYLE


def pos(node):
    return c.xform(node,q=True,ws=True,rp=True)

def parent_path(node):
    return node.rpartition('|')[0]


def full(node):
    paths = c.ls(node, long=True) or []
    if len(paths) != 1:
        raise ValueError('Missing or ambiguous assignment: '+node)
    return paths[0]


def transaction(label, fn):
    if not c.undoInfo(q=True,state=True):
        raise ValueError('Enable Maya undo before editing the rig.')
    c.undoInfo(openChunk=True,chunkName=label)
    try:
        marker = c.createNode('network',name='mtRigEditTemp#')
        c.delete(marker)
        result = fn()
    except Exception:
        c.undoInfo(closeChunk=True)
        c.undo()
        raise
    c.undoInfo(closeChunk=True)
    return result


def rig_dimensions(plan):
    points = {j:pos(full(j)) for j in plan}
    lo = list(map(min,zip(*points.values())))
    hi = list(map(max,zip(*points.values())))
    span = max(b-a for a,b in zip(lo,hi))
    if span==0:
        root = full(next(iter(plan)))
        scale = max(abs(s) for s in c.xform(root,q=True,ws=True,s=True))
        span = max(c.getAttr(root+'.radius')*scale*4,1e-8)
    links = {j:[] for j in plan}
    for j,(_,parent) in plan.items():
        if parent:
            length = math.dist(points[j],points[parent])
            if length>0:
                links[j].append(length)
                links[parent].append(length)
    radii = {}
    for j,(_,parent) in plan.items():
        nearby = min(links[j]) if links[j] else span*.08
        radii[j] = min(span*.045, nearby*.43) if parent else span*.095
    travel = span*.24
    origin = (hi[0]+span*.18,(hi[1]+lo[1]-travel)*.5,(hi[2]+lo[2])*.5)
    return radii,travel,origin


def circle_profile():
    sample = c.circle(normal=(1,0,0),radius=1,ch=False)[0]
    try:
        return [om.MVector(c.pointPosition(cv,local=True))
                for cv in c.ls(sample+'.cv[*]',flatten=True)]
    finally:
        c.delete(sample)


def fit_ring(ctrl,profile,radius):
    # Convert a world-sized circle back to shape space, including inherited shear.
    matrix = om.MMatrix(c.xform(ctrl,q=True,ws=True,matrix=True))
    if matrix.isSingular():
        raise ValueError('Cannot size a control under zero scale: '+ctrl)
    rotation = om.MTransformationMatrix(matrix).rotation(asQuaternion=True)
    inverse = matrix.inverse()
    shapes = c.listRelatives(ctrl,shapes=True,type='nurbsCurve',noIntermediate=True,fullPath=True) or []
    if not shapes:
        temp = c.circle(normal=(1,0,0),radius=1,ch=False)[0]
        source = c.listRelatives(temp,shapes=True,fullPath=True)[0]
        moved = c.parent(source,ctrl,shape=True,relative=True)[0]
        shape = c.rename(moved,leaf(ctrl)+'Shape')
        c.delete(temp)
    elif len(shapes)==1:
        shape = shapes[0]
    else:
        raise ValueError('Multiple custom curve shapes on '+ctrl)
    for attr,value in [('alwaysDrawOnTop',True),('lineWidth',2.5),('overrideEnabled',True),
                       ('overrideDisplayType',0),('overrideRGBColors',True),('overrideVisibility',True)]:
        c.setAttr(shape+'.'+attr,value)
    c.setAttr(shape+'.overrideColorRGB',0.1,0.85,1.0,type='double3')
    if c.getAttr(shape+'.visibility',settable=True):
        c.setAttr(shape+'.visibility',True)
    cvs = c.ls(shape+'.cv[*]',flatten=True)
    if len(cvs)!=len(profile):
        raise ValueError('Unexpected controller curve topology: '+ctrl)
    for cv,point in zip(cvs,profile):
        local = (point.rotateBy(rotation)*radius)*inverse
        c.xform(cv,objectSpace=True,translation=tuple(local))


def refit_slider(knob,travel,origin):
    rail = parent_path(knob)
    ends = [c.pointPosition(rail+'.cv[%d]'%i,world=True) for i in (0,1)]
    ratio = travel/math.dist(*ends)
    c.scale(ratio,ratio,ratio,rail,relative=True,objectSpace=True)
    c.xform(rail,ws=True,t=origin)


def side_slider(travel,origin,parent):
    rail = c.curve(name='T_POSE_RAIL#',d=1,p=[(0,0,0),(0,travel,0)])
    c.xform(rail,ws=True,t=origin)
    if parent:
        rail = c.parent(rail,parent)[0]
    shape = c.listRelatives(rail,shapes=True,fullPath=True)[0]
    c.setAttr(shape+'.template',1)
    r = travel*.13
    knob = c.curve(name='T_POSE_SLIDER#',d=1,p=[(-r,0,0),(0,r,0),(r,0,0),(0,-r,0),(-r,0,0)])
    knob = full(c.parent(knob,rail,relative=True)[0])
    c.setAttr(knob+'.overrideEnabled',1)
    c.setAttr(knob+'.overrideColor',17)
    c.transformLimits(knob,ty=(0,travel),ety=(True,True))
    for attr in ['tx','tz','rx','ry','rz','sx','sy','sz','v']:
        c.setAttr(knob+'.'+attr,lock=True,keyable=False,channelBox=False)
    c.addAttr(knob,ln='tPose',at='double',min=0,max=1)
    for value in (0,1):
        c.setDrivenKeyframe(knob+'.tPose',currentDriver=knob+'.ty',driverValue=value*travel,value=value,itt='linear',ott='linear')
    c.setAttr(knob+'.tPose',channelBox=True)
    c.addAttr(knob,ln='mtPoseControls',at='message',multi=True)
    return knob


def capture(knob):
    if not knob or not c.attributeQuery('mtPoseControls',node=knob,exists=True):
        raise ValueError('Select the yellow T-pose slider.')
    if c.getAttr(knob+'.tPose')>0.000001:
        raise ValueError('Lower the slider fully before capturing.')
    def save():
        indices = c.getAttr(knob+'.mtPoseControls',multiIndices=True) or []
        for idx in indices:
            src = c.connectionInfo(f'{knob}.mtPoseControls[{idx}]',sourceFromDestination=True)
            ctrl = src.rsplit('.',1)[0]
            node = c.listConnections(ctrl+'.mtPoseCorrection',s=True,d=False)[0]
            matrix = c.xform(ctrl,q=True,objectSpace=True,matrix=True)
            c.setAttr(node+'.matrixIn[1]',*matrix,type='matrix')
    transaction('Capture T-pose',save)



def pose_network(ctrl, layer, knob):
    # At full weight the local matrix cancels out, leaving the saved pose.
    correction = c.createNode('multMatrix',name='mtPoseCorrection#')
    blend = c.createNode('blendMatrix',name='mtPoseBlend#')
    c.connectAttr(ctrl+'.inverseMatrix',correction+'.matrixIn[0]')
    c.setAttr(correction+'.matrixIn[1]',*c.xform(ctrl,q=True,objectSpace=True,matrix=True),type='matrix')
    c.connectAttr(correction+'.matrixSum',blend+'.target[0].targetMatrix')
    c.connectAttr(knob+'.tPose',blend+'.target[0].weight')
    c.connectAttr(blend+'.outputMatrix',layer+'.offsetParentMatrix')
    c.addAttr(ctrl,ln='mtPoseCorrection',at='message')
    c.connectAttr(correction+'.message',ctrl+'.mtPoseCorrection')

def ident(node):
    return c.ls(node,uuid=True)[0]


def leaf(node):
    return node.rsplit('|',1)[-1]


def joint_selection():
    nodes = c.ls(orderedSelection=True,long=True) or []
    if not nodes or any(c.nodeType(n)!='joint' for n in nodes):
        raise ValueError('Select joint(s) in the viewport or Outliner first.')
    return [ident(n) for n in nodes]


def resolve(start,end,ordered):
    if ordered:
        if ordered[0]!=start or ordered[-1]!=end:
            raise ValueError('Reassign the ordered chain after changing its endpoints.')
        return [full(n) for n in ordered]
    a,b = full(start),full(end)
    if a==b:
        return [a]
    if b.startswith(a+'|'):
        result = [b]
        while result[-1]!=a:
            node = parent_path(result[-1])
            if c.nodeType(node)!='joint':
                raise ValueError('A transform interrupts this chain. Assign its joints in order.')
            result.append(node)
        return list(reversed(result))
    if parent_path(a)==parent_path(b):
        first = re.fullmatch(r'(.*?)(\d+)',leaf(a))
        last = re.fullmatch(r'(.*?)(\d+)',leaf(b))
        if first and last and first[1]==last[1]:
            pattern = re.compile(re.escape(first[1])+r'(\d+)')
            parent = parent_path(a)
            siblings = (c.listRelatives(parent,children=True,type='joint',fullPath=True) if parent
                        else [n for n in c.ls(assemblies=True,long=True) if c.nodeType(n)=='joint'])
            numbered = {}
            for node in siblings or []:
                match = pattern.fullmatch(leaf(node))
                if match:
                    numbered.setdefault(int(match[1]),[]).append(node)
            n,m = int(first[2]),int(last[2])
            step = 1 if n<=m else -1
            indices = range(n,m+step,step)
            if len(indices)<=len(numbered) and all(len(numbered.get(i,[]))==1 for i in indices):
                return [numbered[i][0] for i in indices]
    raise ValueError('Cannot infer intermediate joints. Select this limb base-to-tip and click Use ordered selection.')


def make_plan(body,rows,prefix):
    if not body:
        raise ValueError('Pick the main body joint.')
    root = full(body)
    if not re.fullmatch('[A-Za-z][A-Za-z0-9_]*',prefix):
        raise ValueError('Rig name must start with a letter and use letters, numbers or underscores.')
    ns = leaf(root).rpartition(':')[0]
    base = (ns+':' if ns else '')+prefix+'_'
    plan = {body:(base+'Body_JNT',None)}
    for row in rows:
        start,end,ordered,attach = [row[k] for k in ('start','end','ordered','attach')]
        if row.get('optional') and not (start or end or ordered):
            continue
        label = row['label'].strip()
        if not re.fullmatch('[A-Za-z][A-Za-z0-9_]*',label):
            raise ValueError('Enter a valid limb name: '+label)
        if not start or not end:
            raise ValueError('Pick both endpoints for '+label+'.')
        side = row['side']
        if side=='Auto X':
            diff = pos(full(start))[0]-pos(root)[0]
            side = 'Center' if abs(diff)<1e-5 else ('Left' if diff>0 else 'Right')
        tag = {'Left':'L_','Right':'R_'}.get(side,'')
        chain = resolve(start,end,ordered)
        parent = attach or body
        for index,node in enumerate(chain,1):
            joint = ident(node)
            if joint in plan:
                raise ValueError('Joint assigned twice: '+node+'. Start each limb after its attachment joint.')
            plan[joint] = (base+tag+label+f'_{index:02d}_JNT',parent)
            parent = joint
    if len(plan)<2:
        raise ValueError('Assign at least one appendage.')
    names = [item[0] for item in plan.values()]
    if len(set(names))!=len(names):
        raise ValueError('Two limbs have the same name and side. Give each a distinct label.')
    ordered_plan = {}
    while len(ordered_plan)<len(plan):
        ready = [j for j,(_,p) in plan.items() if j not in ordered_plan and (p is None or p in ordered_plan)]
        if not ready:
            raise ValueError('Each attachment must belong to this rig, with no parenting loops.')
        for j in ready:
            ordered_plan[j] = plan[j]
    for j,(name,p) in ordered_plan.items():
        node = full(j)
        if p and (root.startswith(node+'|') or full(p).startswith(node+'|')):
            raise ValueError('Proposed parenting conflicts with the existing hierarchy: '+node)
        if any(ident(other)!=j for other in (c.ls(':'+name,long=True) or [])):
            raise ValueError('Name already in use: '+name+'. Choose another rig name.')
        if c.referenceQuery(node,isNodeReferenced=True) or c.lockNode(node,q=True,lock=True)[0]:
            raise ValueError('Locked or referenced joint: '+node)
        if c.attributeQuery('mtPoseDriver',node=node,exists=True):
            raise ValueError('Joint already has a pose rig: '+node)
        for channel in ('translate','rotate','jointOrient','scale'):
            for axis in 'XYZ':
                plug = node+'.'+channel+axis
                if c.getAttr(plug,lock=True) or c.connectionInfo(plug,isDestination=True):
                    raise ValueError('Joint has a locked or driven channel: '+plug)
    return ordered_plan


def selected_root():
    candidates = set()
    for n in c.ls(sl=True,long=True) or []:
        if c.nodeType(n)=='joint':
            candidates.add(n)
        elif c.nodeType(n)=='transform':
            candidates.update(c.listRelatives(n,ad=True,type='joint',fullPath=True) or [])
    roots = [n for n in candidates if not any(n.startswith(a+'|') for a in candidates)]
    if len(roots)!=1:
        raise ValueError('Select one skeleton root joint or its enclosing group.')
    return ident(roots[0])


def existing_plan(body,prefix):
    root = full(body)
    if not re.fullmatch('[A-Za-z][A-Za-z0-9_]*',prefix):
        raise ValueError('Use a rig name starting with a letter, with letters, numbers or underscores.')
    ns = leaf(root).rpartition(':')[0]
    base = (ns+':' if ns else '')+prefix+'_'
    children = {}
    stack = [(root,None)]
    while stack:
        node,parent = stack.pop()
        if c.nodeType(node)=='joint':
            children.setdefault(parent,[]).append(node)
            parent = node
        stack.extend((n,parent) for n in reversed(c.listRelatives(node,children=True,type='transform',fullPath=True) or []))
    plan = {}
    branch_count = 0
    stack = [(root,None,0,0)]
    while stack:
        node,parent,branch,index = stack.pop()
        if node!=root and index==1:
            branch_count += 1
            branch = branch_count
        name = base+('Body_JNT' if node==root else f'Branch_{branch:02d}_{index:02d}_JNT')
        j = ident(node)
        if j in plan or len(c.ls(j,long=True,allPaths=True) or [])!=1:
            raise ValueError('Instanced joint has multiple parents: '+node)
        if c.referenceQuery(node,isNodeReferenced=True) or c.lockNode(node,q=True,lock=True)[0]:
            raise ValueError('Locked or referenced joint: '+node)
        if any(ident(other)!=j for other in (c.ls(':'+name,long=True) or [])):
            raise ValueError('Name in use: '+name+'. Choose another rig name.')
        plan[j]=(name,parent)
        kids = children.get(node,[])
        next_index = 1 if node==root or len(kids)>1 else index+1
        stack.extend((child,j,branch,next_index) for child in reversed(kids))
    return plan


def drivers_for(plan,check_channels=True,ignore=()):
    """Collect removable animation inputs at the joint plugs before changing anything."""
    bindings = []
    candidates = set()
    def removable(node):
        kind = c.nodeType(node)
        return (kind.startswith('animCurve') or kind.startswith('animBlendNode') or
                kind in ('pairBlend','unitConversion','blendWeighted') or
                'constraint' in c.nodeType(node,inherited=True))
    def trace(node):
        u = ident(node)
        if u in candidates:
            return
        candidates.add(u)
        if c.nodeType(node).startswith('animCurve'):
            return
        for src in c.listConnections(node,s=True,d=False,skipConversionNodes=False) or []:
            if removable(src):
                trace(src)
    for j in plan:
        joint = full(j)
        links = c.listConnections(joint,s=True,d=False,plugs=True,connections=True,skipConversionNodes=False) or []
        for dest,src in zip(links[::2],links[1::2]):
            attr = dest.split('.',1)[1]
            if attr in ignore:
                continue
            plug = joint+'.'+attr
            node = src.split('.')[0]
            if removable(node) and c.getAttr(plug,type=True)!='message':
                if c.getAttr(plug,lock=True):
                    raise ValueError('Unlock the animated joint channel first: '+plug)
                trace(node)
                bindings.append((plug,src,c.getAttr(plug)))
        for attr in (('translate','rotate') if check_channels else ()):
            for axis in 'XYZ':
                plug = joint+'.'+attr+axis
                src = c.connectionInfo(plug,sourceFromDestination=True)
                if c.getAttr(plug,lock=True) or (src and not removable(src.split('.')[0])):
                    raise ValueError('Unsupported driver or locked channel: '+plug)
    return bindings,candidates


def clear_inputs(bindings,candidates):
    # Disconnect only the chosen skeleton, then delete unused drivers downstream first.
    for plug,src,_ in bindings:
        c.disconnectAttr(src,plug)
    remaining = set(candidates)
    while remaining:
        unused = []
        for u in remaining:
            found = c.ls(u,long=True)
            if not found or all(ident(dest)==u for dest in (c.listConnections(found[0],s=False,d=True) or [])):
                unused.append(u)
        if not unused:
            break
        for u in unused:
            found = c.ls(u,long=True)
            if found:
                c.delete(found[0])
            remaining.remove(u)
    for plug,_,value in bindings:
        if isinstance(value,list) and isinstance(value[0],tuple):
            c.setAttr(plug,*value[0])
        else:
            c.setAttr(plug,value)


def old_controls(plan):
    knobs = set()
    for j in plan:
        node = full(j)
        if c.attributeQuery('mtPoseDriver',node=node,exists=True):
            knobs.update(c.listConnections(node+'.mtPoseDriver',s=True,d=False) or [])
    if not knobs:
        return None,{}
    if len(knobs)!=1:
        raise ValueError('Select one complete Smart rig for a rebuild.')
    knob = full(knobs.pop())
    members = {ident(n) for n in (c.listConnections(knob+'.mtPoseControls',s=True,d=False) or [])}
    links = c.listConnections(knob+'.message',s=False,d=True,plugs=True) or []
    joints = {ident(s.rsplit('.',1)[0]) for s in links if s.endswith('.mtPoseDriver')}
    if joints!=set(plan):
        raise ValueError('Select the top of the complete Smart rig to clean its animation.')
    controls = {}
    for j in plan:
        node = full(j)
        constraints = c.listConnections(node+'.translateX',s=True,d=False,type='parentConstraint') or []
        if len(constraints)!=1:
            raise ValueError('Cannot identify the existing Smart control for '+node)
        targets = c.parentConstraint(constraints[0],q=True,targetList=True) or []
        if len(targets)!=1 or ident(targets[0]) not in members:
            raise ValueError('Existing Smart control assignment is ambiguous at '+node)
        controls[j]=ident(targets[0])
    return knob,controls


def reveal_curves(controls):
    if c.about(batch=True):
        return
    # Isolate Select has its own membership, independent of the NURBS filter.
    for panel in c.getPanel(type='modelPanel') or []:
        c.modelEditor(panel,edit=True,nurbsCurves=True)
        if c.isolateSelect(panel,q=True,state=True):
            group = c.isolateSelect(panel,q=True,viewObjects=True)
            if group:
                c.sets(controls,addElement=group)
                c.isolateSelect(panel,update=True)


def repair_rings():
    nodes = c.ls(sl=True,long=True) or []
    if len(nodes)!=1:
        raise ValueError('Select a joint on the built Smart rig, or its T-pose slider.')
    node = nodes[0]
    if c.attributeQuery('mtPoseControls',node=node,exists=True):
        knob = node
    else:
        connected = (c.listConnections(node+'.mtPoseDriver',s=True,d=False) or []) if c.attributeQuery('mtPoseDriver',node=node,exists=True) else []
        if len(connected)!=1:
            raise ValueError('Select a joint on the built Smart rig, or its T-pose slider.')
        knob = full(connected[0])
    plugs = c.listConnections(knob+'.message',s=False,d=True,plugs=True) or []
    joints = {full(plug.rsplit('.',1)[0]) for plug in plugs if plug.endswith('.mtPoseDriver')}
    if not joints:
        raise ValueError('This slider has no connected joints.')
    plan = {}
    for joint in sorted(joints,key=lambda n:(n.count('|'),n)):
        parent = parent_path(joint)
        while parent and parent not in joints:
            parent = parent_path(parent)
        plan[ident(joint)] = (leaf(joint),ident(parent) if parent else None)
    _,controls = old_controls(plan)
    def apply():
        radii,_,_ = rig_dimensions(plan)
        profile = circle_profile()
        for j,ctrl in controls.items():
            fit_ring(full(ctrl),profile,radii[j])
        reveal_curves([full(a) for a in controls.values()]+[knob])
        c.select(full(controls[next(iter(plan))]),r=True)
        return len(controls)
    return transaction('Repair controller rings',apply)


def cleanup_data(plan):
    knob,controls = old_controls(plan)
    bindings,nodes = drivers_for(plan)
    if knob:
        cb,cn = drivers_for(controls.values(),False)
        kb,kn = drivers_for([ident(knob)],False,('tPose',))
        bindings.extend(cb+kb)
        nodes.update(cn|kn)
    return knob,controls,bindings,nodes


def build_rig(plan,keep_parents=False):
    original = {j:c.xform(full(j),q=True,ws=True,matrix=True) for j in plan}
    def create():
        knob,controls,bindings,nodes = cleanup_data(plan) if keep_parents else (None,{},[],set())
        control_pose = {j:c.xform(full(a),q=True,ws=True,m=True) for j,a in controls.items()}
        if keep_parents:
            clear_inputs(bindings,nodes)
        root = next(iter(plan))
        for j,(name,p) in plan.items():
            node = full(j)
            if not keep_parents and p and parent_path(node)!=full(p):
                c.parent(node,full(p),absolute=True)
                if parent_path(full(j))!=full(p):
                    raise ValueError('Maya needed an intermediate transform at '+node+'. Build was rolled back.')
            c.rename(full(j),':'+name)
            if leaf(full(j))!=name:
                raise ValueError('Maya could not assign '+name)
        radii,travel,origin = rig_dimensions(plan)
        profile = circle_profile()
        if knob:
            refit_slider(knob,travel,origin)
            c.setAttr(knob+'.ty',0)
            for j,a in controls.items():
                ctrl = full(a)
                c.xform(ctrl,ws=True,matrix=control_pose[j])
                fit_ring(ctrl,profile,radii[j])
                c.parentConstraint(ctrl,full(j),mo=True)
                correction = c.listConnections(ctrl+'.mtPoseCorrection',s=True,d=False)[0]
                c.setAttr(correction+'.matrixIn[1]',*c.xform(ctrl,q=True,objectSpace=True,matrix=True),type='matrix')
            reveal_curves([full(a) for a in controls.values()]+[knob])
            c.select(knob,r=True)
            return knob
        anchor = parent_path(full(root))
        knob = side_slider(travel,origin,anchor)
        controls = {}
        for i,(j,(name,p)) in enumerate(plan.items()):
            joint = full(j)
            stem = name[:-4]
            parent = controls[p] if p else anchor
            zero = full(c.createNode('transform',name=':'+stem+'_ZERO',**({'parent':parent} if parent else {})))
            c.matchTransform(zero,joint,pos=True,rot=True)
            layer = full(c.createNode('transform',name=':'+stem+'_POSE',parent=zero))
            ctrl = c.circle(n=':'+stem+'_CTRL',nr=(1,0,0),r=1,ch=False)[0]
            ctrl = full(c.parent(ctrl,layer,relative=True)[0])
            fit_ring(ctrl,profile,radii[j])
            controls[j] = ctrl
            c.parentConstraint(ctrl,joint,mo=True)
            pose_network(ctrl,layer,knob)
            c.connectAttr(ctrl+'.message',f'{knob}.mtPoseControls[{i}]')
            c.addAttr(joint,ln='mtPoseDriver',at='message')
            c.connectAttr(knob+'.message',joint+'.mtPoseDriver')
        for j,initial in original.items():
            final = c.xform(full(j),q=True,ws=True,matrix=True)
            if any(abs(a-b)>1e-5*max(1,abs(a)) for a,b in zip(initial,final)):
                raise ValueError('Placement changed at '+full(j)+'. Build was rolled back.')
        reveal_curves(list(controls.values())+[knob])
        c.select(knob,r=True)
        return knob
    return transaction('Build Smart Auto Rig',create)


def presets(kind,count):
    if kind=='Custom':
        specs = [(f'Leg_{i+1:02d}','Numbered',False) for i in range(count)]
    elif kind=='Humanoid':
        specs = [('Spine','Center',True),('Arm','Left',False),('Arm','Right',False),
                 ('Leg','Left',False),('Leg','Right',False),('Neck','Center',True)]
    else:
        specs = [('Spine','Center',True)]+[(part,side,False) for part in ('FrontLeg','HindLeg') for side in ('Left','Right')]+[('Tail','Center',True),('Neck','Center',True)]
    return [dict(label=label,side=side,optional=optional,start=None,end=None,ordered=[],attach=None) for label,side,optional in specs]


class AutoRigger(W.QDialog):
    def __init__(self,parent):
        super().__init__(parent)
        self.setObjectName('MTSmartAutoRigger')
        self.setWindowTitle('Smart Auto Rigger | Maya Master Tools')
        self.setStyleSheet(STYLE)
        self.resize(600,680)
        self.body = None
        self.rows = []
        self.plan = None
        self.setAttribute(Q.Qt.WidgetAttribute.WA_DeleteOnClose)
        layout = W.QVBoxLayout(self)
        title = W.QLabel('Smart Auto Rigger')
        title.setObjectName('headline')
        layout.addWidget(title)
        self.tabs = W.QTabWidget()
        layout.addWidget(self.tabs)
        self.setup = W.QWidget()
        self.assign = W.QWidget()
        self.review = W.QWidget()
        for page,title in [(self.setup,'1   Rig type'),(self.assign,'2   Assign joints'),(self.review,'3   Preview & build')]:
            self.tabs.addTab(page,title)
        self.tabs.setTabEnabled(1,False)
        self.tabs.setTabEnabled(2,False)
        setup = W.QFormLayout(self.setup)
        self.kind = W.QComboBox()
        self.kind.addItems(['Humanoid','Four-legged dog / cat','Custom'])
        setup.addRow('Rig type',self.kind)
        self.count = W.QSpinBox()
        self.count.setRange(1,256)
        self.count.setValue(4)
        self.count.setEnabled(False)
        setup.addRow('Custom appendages',self.count)
        self.prefix = W.QLineEdit('Character')
        setup.addRow('Rig name',self.prefix)
        self.kind.currentTextChanged.connect(lambda kind:self.count.setEnabled(kind=='Custom'))
        self.button(setup,'Use selected existing hierarchy',self.use_existing)
        setup.addRow(W.QLabel('Already parented? Select the root joint or its group, then preview the whole rig.'))
        self.button(setup,'Continue to manual joint assignment',self.configure)
        assign = W.QVBoxLayout(self.assign)
        self.body_btn = self.button(assign,'Use selected joint as main body',lambda:self.pick('body'))
        self.limbs = W.QComboBox()
        assign.addWidget(self.limbs)
        form = W.QFormLayout()
        assign.addLayout(form)
        self.label = W.QLineEdit()
        self.side = W.QComboBox()
        self.side.addItems(['Numbered','Left','Right','Center','Auto X'])
        form.addRow('Limb name',self.label)
        form.addRow('Side (+X is left for Auto X)',self.side)
        self.limbs.currentIndexChanged.connect(self.display)
        self.label.textEdited.connect(self.edit_name)
        self.side.currentTextChanged.connect(self.edit_side)
        self.picks = {}
        for key,label in [('start','Start'),('end','End'),('attach','Attach to')]:
            self.picks[key]=self.button(assign,label,lambda k=key:self.pick(k))
        self.button(assign,'Use main body as attachment',self.clear_attach)
        self.button(assign,'Use ordered selection (base to tip)',lambda:self.pick('ordered'))
        self.button(assign,'Clear this appendage',self.clear_row)
        hint = W.QLabel('Pick the first and last joint of each limb. For loose joints with irregular names, Ctrl-select every joint in order in the Outliner. Attachment defaults to the body. You can pick a spine joint instead.')
        hint.setWordWrap(True)
        assign.addWidget(hint)
        self.button(assign,'Preview names and hierarchy',self.preview)
        assign.addStretch()
        review = W.QVBoxLayout(self.review)
        self.tree = W.QTreeWidget()
        self.tree.setHeaderLabels(['New joint hierarchy','Current joint'])
        review.addWidget(self.tree)
        self.build_button = self.button(review,'Build FK rig',self.build)
        self.button(layout,'Repair / show controller rings',self.repair)
        self.button(layout,'Capture T-pose from selected slider',self.save_pose)
        self.status = W.QLabel('')
        self.status.setWordWrap(True)
        layout.addWidget(self.status)
        self.kind.currentIndexChanged.connect(self.setup_changed)
        self.count.valueChanged.connect(self.setup_changed)
        self.prefix.textEdited.connect(self.setup_changed)
        self.existing_root = None
        self.signature = None
        c.selectPref(trackSelectionOrder=True)

    def button(self,layout,text,fn):
        btn = W.QPushButton(text)
        def invoke(*_):
            try:
                fn()
            except Exception as exc:
                self.status.setText(str(exc))
        btn.clicked.connect(invoke)
        if isinstance(layout,W.QFormLayout):
            layout.addRow(btn)
        else:
            layout.addWidget(btn)
        return btn

    def setup_changed(self,*_):
        self.tabs.setTabEnabled(1,False)
        self.tabs.setTabEnabled(2,False)

    def configure(self):
        self.existing_root = None
        kind = self.kind.currentText()
        sig = (kind,self.count.value() if kind=='Custom' else 0)
        if sig!=self.signature:
            if self.rows and any(r['start'] or r['end'] or r['attach'] for r in self.rows):
                if W.QMessageBox.question(self,'Change rig type','Replace the current appendage assignments?')!=W.QMessageBox.StandardButton.Yes:
                    return
            self.signature = sig
            self.rows = presets(*sig)
            self.limbs.blockSignals(True)
            self.limbs.clear()
            self.limbs.addItems([self.caption(i) for i in range(len(self.rows))])
            self.limbs.blockSignals(False)
        self.tabs.setTabEnabled(1,True)
        self.tabs.setTabEnabled(2,False)
        self.tabs.setCurrentIndex(1)
        self.display()

    def caption(self,i):
        r = self.rows[i]
        return f"{i+1}. {r['label']}  {r['side']}"+('  (optional)' if r['optional'] else '')

    def row(self):
        return self.rows[self.limbs.currentIndex()]

    def display(self,*_):
        if self.limbs.currentIndex()<0:
            return
        r = self.row()
        self.label.setText(r['label'])
        self.side.blockSignals(True)
        self.side.setCurrentText(r['side'])
        self.side.blockSignals(False)
        for key,btn in self.picks.items():
            node = r[key]
            value = leaf(full(node)) if node else ('main body' if key=='attach' else 'pick selected joint')
            btn.setText({'start':'Start','end':'End','attach':'Attach to'}[key]+'   ·   '+value)
        self.body_btn.setText('Main body   ·   '+(leaf(full(self.body)) if self.body else 'pick selected joint'))

    def edit_name(self,text):
        self.row()['label']=text
        self.changed()

    def edit_side(self,text):
        self.row()['side']=text
        self.changed()

    def changed(self):
        self.tabs.setTabEnabled(2,False)
        i = self.limbs.currentIndex()
        self.limbs.setItemText(i,self.caption(i))

    def pick(self,key):
        nodes = joint_selection()
        if key!='ordered' and len(nodes)!=1:
            raise ValueError('Select exactly one joint for this field.')
        r = self.row()
        if key=='body':
            self.body=nodes[0]
        elif key=='ordered':
            r.update(start=nodes[0],end=nodes[-1],ordered=nodes)
        else:
            r[key]=nodes[0]
            if key in ('start','end'):
                r['ordered']=[]
        self.changed()
        self.display()
        self.status.setText('Assignment updated.')

    def clear_row(self):
        self.row().update(start=None,end=None,ordered=[],attach=None)
        self.changed()
        self.display()

    def clear_attach(self):
        self.row()['attach']=None
        self.changed()
        self.display()

    def use_existing(self):
        self.existing_root = selected_root()
        self.tabs.setTabEnabled(1,False)
        self.preview()

    def current_plan(self):
        prefix = self.prefix.text().strip()
        if self.existing_root:
            return existing_plan(self.existing_root,prefix)
        return make_plan(self.body,self.rows,prefix)

    def preview(self):
        self.plan = self.current_plan()
        cleanup = cleanup_data(self.plan) if self.existing_root else None
        self.build_button.setText('Clear old animation and constraints, then build' if cleanup else 'Build FK rig')
        self.tree.clear()
        items = {}
        for j,(name,p) in self.plan.items():
            items[j] = W.QTreeWidgetItem(items.get(p,self.tree),[name,leaf(full(j))])
            items[j].setToolTip(1,full(j))
        self.tree.expandAll()
        self.tree.resizeColumnToContents(0)
        self.tabs.setTabEnabled(2,True)
        self.tabs.setCurrentIndex(2)
        info = f'{len(cleanup[2])} driven channels will be cleared at frame {c.currentTime(q=True):g}. ' if cleanup else ''
        self.status.setText(f'{len(self.plan)} joints. '+info+'The current pose becomes the slider target.')

    def build(self):
        current = self.current_plan()
        if current!=self.plan:
            raise ValueError('Assignments changed. Preview the hierarchy again.')
        knob = build_rig(current,keep_parents=bool(self.existing_root))
        self.status.setText('Rig built. Drag '+leaf(knob)+' up to recall the build pose. One Undo removes the build.')

    def repair(self):
        count = repair_rings()
        self.status.setText(f'Repaired {count} rings. Body control selected.')

    def save_pose(self):
        selected = c.ls(sl=True,long=True) or []
        capture(selected[0] if len(selected)==1 else None)
        self.status.setText('T-pose captured. Raise the slider to recall it.')


def show():
    parent = wrapInstance(int(OpenMayaUI.MQtUtil.mainWindow()),W.QWidget)
    for old in W.QApplication.topLevelWidgets():
        if old.objectName()=='MTSmartAutoRigger':
            old.close()
    dialog = AutoRigger(parent)
    dialog.show()
    return dialog


if __name__=='__main__':
    _dialog = show()

