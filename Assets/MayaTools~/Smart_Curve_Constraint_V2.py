# MT_ID: smart_curve_constraint
# MT_NAME: Smart Curve Constraint
# MT_CATEGORY: Rigging & Animation
# MT_VERSION: 2.0
# MT_DESCRIPTION: Build FK controller hierarchies, constraints and a blendable T-pose slider.
import re
import math
import maya.cmds as c
from maya import OpenMayaUI
from PySide6 import QtWidgets as W, QtCore as Q
from shiboken6 import wrapInstance
from mt_theme import STYLE


def selected():
    curves, joints = [], []
    for n in c.ls(orderedSelection=True, long=True, objectsOnly=True) or []:
        if c.nodeType(n) == 'nurbsCurve':
            n = c.listRelatives(n, parent=True, fullPath=True)[0]
        if c.nodeType(n) == 'joint':
            if n not in joints: joints.append(n)
        elif c.nodeType(n) == 'transform' and any(c.nodeType(s) == 'nurbsCurve' for s in c.listRelatives(n, shapes=True, noIntermediate=True, fullPath=True) or []):
            if n not in curves: curves.append(n)
    return curves, joints


def key(n):
    s = n.rsplit('|', 1)[-1].rsplit(':', 1)[-1].lower()
    return re.sub(r'(?:[_\-]?(?:controller|control|curve|ctrl|joint|jnt|ctl|crv))+$', '', s)


def pos(n):
    return c.xform(n, q=True, ws=True, rp=True)


def distance(a,b):
    return math.sqrt(sum((x-y)**2 for x,y in zip(a,b)))


def pairs_for(curves, joints, mode):
    if not curves or not joints: raise ValueError('Select at least one NURBS curve and one joint.')
    if mode == 2:
        if len(curves) != len(joints): raise ValueError('Selection order requires equal numbers of curves and joints.')
        return list(zip(curves,joints))
    pairs, remaining, unused = [], list(curves), list(joints)
    if mode == 0:
        for a in curves:
            matches = [b for b in unused if key(a) == key(b)]
            if len(matches) == 1 and sum(key(x)==key(a) for x in remaining)==1:
                b=matches[0]; pairs.append((a,b)); remaining.remove(a); unused.remove(b)
    positions = {n:pos(n) for n in remaining+unused}
    candidates = sorted((distance(positions[a],positions[b]),a,b) for a in remaining for b in unused)
    used_a, used_b = set(),set()
    for _,a,b in candidates:
        if a not in used_a and b not in used_b:
            pairs.append((a,b)); used_a.add(a); used_b.add(b)
    return pairs


def manual_panel():
    ptr=OpenMayaUI.MQtUtil.mainWindow()
    parent=wrapInstance(int(ptr),W.QWidget) if ptr else None
    for w in W.QApplication.topLevelWidgets():
        if w.objectName()=='MTManualConstraints': w.close(); w.deleteLater()
    d=W.QDialog(parent); d.setObjectName('MTManualConstraints'); d.setAttribute(Q.Qt.WidgetAttribute.WA_DeleteOnClose)
    d.setWindowTitle('Smart Curve Constraint | V2.0'); d.resize(520,620); d.setStyleSheet(STYLE)
    layout=W.QVBoxLayout(d); layout.setContentsMargins(16,15,16,14); layout.setSpacing(10)
    def label(t, name, box):
        l=W.QLabel(t); l.setObjectName(name); l.setWordWrap(True); box.addWidget(l); return l
    def card(t):
        f=W.QFrame(); f.setObjectName('card'); b=W.QVBoxLayout(f); layout.addWidget(f); label(t,'section',b); return b
    label('Manual constraint settings','section',layout)
    label('Maya Master Tools / Rigging & Animation | V2.0','muted',layout)
    b=card('Matching & Constraints'); form=W.QFormLayout(); b.addLayout(form)
    match=W.QComboBox(); match.addItems(['Name first, then nearest position','Nearest position','Selection order']); form.addRow('Match by',match)
    direction=W.QComboBox(); direction.addItems(['Curve drives joint','Joint drives curve']); form.addRow('Direction',direction)
    kind=W.QComboBox(); kind.addItems(['Parent (translate + rotate)','Orient (rotate only)','Point (translate only)','Scale']); form.addRow('Constraint',kind)
    offset=W.QCheckBox('Maintain offset'); offset.setChecked(True); b.addWidget(offset)
    b=card('Pair Preview'); status=label('Select curves and joints, then refresh.','muted',b)
    preview=W.QPlainTextEdit(); preview.setReadOnly(True); b.addWidget(preview)
    refresh=W.QPushButton('Refresh Selected Pairs'); b.addWidget(refresh)
    state={'pairs':[]}
    def refresh_pairs(*_):
        try:
            a,j=selected(); p=pairs_for(a,j,match.currentIndex()); state['pairs']=p
            status.setText(f'{len(a)} curves / {len(j)} joints / {len(p)} pairs. {len(a)+len(j)-2*len(p)} unmatched.')
            preview.setPlainText('\n'.join(f'{x}  ->  {y}' if direction.currentIndex()==0 else f'{y}  ->  {x}' for x,y in p)); return p
        except Exception as e:
            state['pairs']=[]; status.setText(str(e)); preview.clear(); return []
    refresh.clicked.connect(refresh_pairs); match.currentIndexChanged.connect(refresh_pairs); direction.currentIndexChanged.connect(refresh_pairs)
    def apply():
        p=state['pairs']
        if not p: W.QMessageBox.warning(d,'No pairs','Refresh the pair preview first.'); return
        if not c.undoInfo(q=True,state=True): W.QMessageBox.warning(d,'Undo disabled','Enable Maya undo before applying constraints.'); return
        k=kind.currentIndex(); fn=[c.parentConstraint,c.orientConstraint,c.pointConstraint,c.scaleConstraint][k]
        attrs=[['translate','rotate'],['rotate'],['translate'],['scale']][k]
        jobs=[]; skipped=[]
        for a,j in p:
            source,target=(a,j) if direction.currentIndex()==0 else (j,a)
            if not c.objExists(source) or not c.objExists(target): skipped.append(target+': missing'); continue
            if source.startswith(target+'|'): skipped.append(target+': source is its descendant'); continue
            plugs=[target+'.'+at+axis for at in attrs for axis in 'XYZ']
            if any(c.getAttr(pl,lock=True) or c.connectionInfo(pl,isDestination=True) for pl in plugs): skipped.append(target+': locked or connected channels'); continue
            jobs.append((source,target))
        if not jobs: W.QMessageBox.warning(d,'No safe pairs','\n'.join(skipped)); return
        if W.QMessageBox.question(d,'Create constraints',f'Create {len(jobs)} constraints? {len(skipped)} pairs will be skipped. Existing incoming connections are preserved.') != W.QMessageBox.StandardButton.Yes: return
        made=[]; errors=[]
        c.undoInfo(openChunk=True,chunkName='Smart Curve Constraint')
        try:
            for source,target in jobs:
                try: made.extend(fn(source,target,maintainOffset=offset.isChecked()) or [])
                except Exception as e: errors.append(target+': '+str(e))
        finally: c.undoInfo(closeChunk=True)
        W.QMessageBox.information(d,'Result',f'Created {len(made)} constraints.\n'+'\n'.join(skipped+errors))
    go=W.QPushButton('Create Constraints'); go.setObjectName('primary'); layout.addWidget(go); go.clicked.connect(apply)
    reset=W.QPushButton('Reset Settings'); layout.addWidget(reset)
    def defaults():
        match.setCurrentIndex(0); direction.setCurrentIndex(0); kind.setCurrentIndex(0); offset.setChecked(True); refresh_pairs()
    reset.clicked.connect(defaults)
    c.selectPref(trackSelectionOrder=True); refresh_pairs(); return d



def parent_path(node):
    return node.rpartition('|')[0]


def full(node):
    paths = c.ls(node, long=True) or []
    if len(paths) != 1:
        raise ValueError('Missing or ambiguous assignment: '+node)
    return paths[0]


def preview_pairs(expand, mode):
    curves, joints = selected()
    if expand:
        for joint in list(joints):
            for child in reversed(c.listRelatives(joint, ad=True, type='joint', fullPath=True) or []):
                if child not in joints:
                    joints.append(child)
    if not joints or (curves and len(curves)!=len(joints)):
        raise ValueError('Select joints alone, or equal numbers of curves and joints.')
    pairs = pairs_for(curves,joints,mode) if curves else [(None,j) for j in joints]
    return [(c.ls(a,uuid=True)[0] if a else None,c.ls(j,uuid=True)[0]) for a,j in pairs]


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


def side_slider(joints, parent):
    points = [pos(j) for j in joints]
    lo = list(map(min,zip(*points)))
    hi = list(map(max,zip(*points)))
    size = max(max(b-a for a,b in zip(lo,hi)),1.0)
    travel = size*.24
    rail = c.curve(name='T_POSE_RAIL#',d=1,p=[(0,0,0),(0,travel,0)])
    c.xform(rail,ws=True,t=(hi[0]+size*.18,(hi[1]+lo[1]-travel)*.5,(hi[2]+lo[2])*.5))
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
    return knob,size


def preflight(mapping):
    ctrls = {ctrl for ctrl in mapping.values() if ctrl}
    reuse = set()
    for joint,ctrl in mapping.items():
        if c.attributeQuery('mtPoseDriver',node=joint,exists=True):
            raise ValueError(joint+' already has a pose rig.')
        if ctrl:
            if any(joint.startswith(a+'|') for a in ctrls) or any(ctrl.startswith(j+'|') for j in mapping):
                raise ValueError('Separate the controller and skeleton hierarchies before building.')
            if c.attributeQuery('mtPoseCorrection',node=ctrl,exists=True) or not c.getAttr(ctrl+'.inheritsTransform'):
                raise ValueError('Unsupported or already rigged controller: '+ctrl)
            if c.listConnections(ctrl+'.offsetParentMatrix',s=True,d=False) or tuple(c.getAttr(ctrl+'.offsetParentMatrix')) != (1,0,0,0,0,1,0,0,0,0,1,0,0,0,0,1):
                raise ValueError('Controller has an existing offset matrix: '+ctrl)
            for attr in [a+axis for a in ('translate','rotate','scale','shear') for axis in ('XYZ' if a!='shear' else ('XY','XZ','YZ'))]:
                if not c.getAttr(ctrl+'.'+attr,settable=True) or c.connectionInfo(ctrl+'.'+attr,isDestination=True):
                    raise ValueError('Build before animating. Locked or connected: '+ctrl+'.'+attr)
        plugs = [joint+'.'+a+axis for a in ('translate','rotate') for axis in 'XYZ']
        sources = [c.connectionInfo(p,sourceFromDestination=True) for p in plugs]
        if any(c.getAttr(p,lock=True) for p in plugs):
            raise ValueError('Locked joint: '+joint)
        if any(sources):
            nodes = {s.split('.')[0] for s in sources if s}
            if ctrl and all(sources) and len(nodes)==1:
                constraint = nodes.pop()
                if c.nodeType(constraint)=='parentConstraint':
                    targets = c.parentConstraint(constraint,q=True,targetList=True) or []
                    if len(targets)==1 and c.ls(targets[0],long=True)==[ctrl]:
                        reuse.add(joint)
                        continue
            raise ValueError('Joint already has animation or another driver: '+joint)
    return reuse


def build(ids):
    mapping = {full(j):full(a) if a else None for a,j in ids}
    reuse = preflight(mapping)
    parents = {}
    for joint in mapping:
        p = parent_path(joint)
        while p and p not in mapping:
            p = parent_path(p)
        parents[joint] = p
    roots = [j for j in parents if not parents[j]]
    if len(roots)!=1:
        raise ValueError('Include the common root joint and build one rig at a time.')
    root = roots[0]
    anchor = parent_path(mapping[root] or root)
    if any(a and (anchor==a or anchor.startswith(a+'|')) for a in mapping.values()):
        raise ValueError('The root control sits under a child control. Unparent it first.')

    def create():
        knob,size = side_slider(mapping,anchor)
        controls = {}
        for a,j in sorted(ids,key=lambda pair:full(pair[1]).count('|')):
            joint = full(j)
            ctrl = full(a) if a else None
            stem = joint.split('|')[-1]
            p = controls.get(parents[joint],anchor)
            zero = full(c.createNode('transform',name=stem+'_ZERO#',**({'parent':p} if p else {})))
            c.matchTransform(zero,ctrl or joint,pos=True,rot=True)
            layer = full(c.createNode('transform',name=stem+'_POSE#',parent=zero))
            if ctrl:
                ctrl = full(c.parent(ctrl,layer,absolute=True)[0])
            else:
                ctrl = c.circle(name=stem+'_CTRL#',normal=(1,0,0),radius=size*.035,ch=False)[0]
                ctrl = full(c.parent(ctrl,layer,relative=True)[0])
            controls[joint] = ctrl
            if joint not in reuse:
                c.parentConstraint(ctrl,joint,maintainOffset=True)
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
            c.connectAttr(ctrl+'.message',f'{knob}.mtPoseControls[{len(controls)-1}]')
            c.addAttr(joint,ln='mtPoseDriver',at='message')
            c.connectAttr(knob+'.message',joint+'.mtPoseDriver')
        c.select(knob,r=True)
        return knob
    return transaction('Build FK pose rig',create)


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
            c.setAttr(node+'.matrixIn[1]',*c.xform(ctrl,q=True,objectSpace=True,matrix=True),type='matrix')
    transaction('Capture T-pose',save)


def show():
    parent = wrapInstance(int(OpenMayaUI.MQtUtil.mainWindow()),W.QWidget)
    for old in W.QApplication.topLevelWidgets():
        if old.objectName()=='MTSmartCurveConstraint':
            old.close()
    dialog = W.QDialog(parent)
    dialog.setObjectName('MTSmartCurveConstraint')
    dialog.setAttribute(Q.Qt.WidgetAttribute.WA_DeleteOnClose)
    dialog.setWindowTitle('Smart Curve Constraint | V2.0')
    dialog.setStyleSheet(STYLE)
    dialog.resize(575,650)
    layout = W.QVBoxLayout(dialog)
    title = W.QLabel('Smart Curve Constraint')
    title.setObjectName('headline')
    layout.addWidget(title)
    tabs = W.QTabWidget()
    layout.addWidget(tabs)
    page = W.QWidget()
    page.setObjectName('page')
    tabs.addTab(page,'FK Rig & T-Pose')
    box = W.QVBoxLayout(page)
    def note(message,style='muted'):
        label = W.QLabel(message)
        label.setWordWrap(True)
        label.setObjectName(style)
        box.addWidget(label)
        return label
    note('Controller assignments','section')
    note('Select a root joint to generate ring controls, or select your curves and their joints.')
    expand = W.QCheckBox('Include descendant joints')
    expand.setChecked(True)
    box.addWidget(expand)
    mode = W.QComboBox()
    mode.addItems(['Name first, then nearest position','Nearest position','Selection order'])
    box.addWidget(mode)
    preview = W.QPlainTextEdit()
    preview.setReadOnly(True)
    box.addWidget(preview)
    refresh = W.QPushButton('Preview selected assignments')
    box.addWidget(refresh)
    go = W.QPushButton('Build hierarchy, constraints and T-pose slider')
    go.setObjectName('primary')
    box.addWidget(go)
    note('T-pose target','section')
    note('The slider starts with the build pose. To change it, lower the slider, pose your controls, select the yellow handle and capture.')
    save = W.QPushButton('Capture current controls as T-pose')
    box.addWidget(save)
    status = note('')
    state = {}
    def update(*_):
        state.clear()
        try:
            ids = preview_pairs(expand.isChecked(),mode.currentIndex())
            state['ids'] = ids
            preview.setPlainText('\n'.join((full(a) if a else '[New control]')+'  ->  '+full(j) for a,j in ids))
            status.setText(f'{len(ids)} assignments ready.')
        except Exception as exc:
            preview.clear()
            status.setText(str(exc))
        go.setEnabled(bool(state))
    def run_build():
        try:
            knob = build(state['ids'])
            status.setText('Built rig. Selected '+knob.split('|')[-1]+'.')
            state.clear()
            go.setEnabled(False)
        except Exception as exc:
            status.setText(str(exc))
    def run_capture():
        try:
            nodes = c.ls(sl=True,long=True) or []
            capture(nodes[0] if len(nodes)==1 else None)
            status.setText('Captured the T-pose.')
        except Exception as exc:
            status.setText(str(exc))
    refresh.clicked.connect(update)
    expand.toggled.connect(update)
    mode.currentIndexChanged.connect(update)
    go.clicked.connect(run_build)
    save.clicked.connect(run_capture)
    manual = manual_panel()
    manual.setParent(tabs,Q.Qt.WindowType.Widget)
    tabs.addTab(manual,'Manual constraints')
    update()
    dialog.show()
    return dialog


if __name__=='__main__':
    _dialog = show()
