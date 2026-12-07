# MT_ID: smart_skin_weights
# MT_NAME: Smart Skin Weights
# MT_CATEGORY: Rigging & Animation
# MT_VERSION: 1.0
# MT_DESCRIPTION: Isolate appendage weights by joint hierarchy and polygon shells.
import heapq
import sys
import types
import uuid
from collections import defaultdict
from contextlib import contextmanager

import numpy as np
import maya.cmds as cmds
from maya.api import OpenMaya as om
from maya.api import OpenMayaAnim as oma
from maya import OpenMayaUI
from PySide6 import QtCore, QtWidgets as W
from shiboken6 import wrapInstance
from mt_theme import STYLE


def full(node):
    paths = cmds.ls(node, long=True) or []
    if len(paths) != 1:
        raise ValueError('Missing or ambiguous node. Pick the mesh and body joint again.')
    return paths[0]


def dag(path):
    names = om.MSelectionList()
    names.add(path)
    return names.getDagPath(0)


def mesh_shape(node):
    if cmds.nodeType(node) == 'mesh' and not cmds.getAttr(node+'.intermediateObject'):
        return full(node)
    shapes = cmds.listRelatives(node, shapes=True, noIntermediate=True, type='mesh', fullPath=True) or []
    if len(shapes) != 1:
        raise ValueError('Select one polygon mesh.')
    return shapes[0]


def skeleton(root):
    joints, parents, branches = [], [], []
    pending = [(root, -1, 0)]
    names = ['Body only']
    while pending:
        node, parent, branch = pending.pop()
        if cmds.nodeType(node) == 'joint':
            if parent == 0:
                branch = len(names)
                names.append(node.rsplit('|', 1)[-1])
            joints.append(node)
            parents.append(parent)
            branches.append(branch)
            parent = len(joints)-1
        children = cmds.listRelatives(node, children=True, type='transform', fullPath=True) or []
        pending.extend((child, parent, branch) for child in reversed(children))
    if len(names) == 1:
        raise ValueError('Pick the body joint above the leg chains.')
    return joints, parents, branches, names


def topology(path, count):
    representative = list(range(count))
    def find(v):
        while v != representative[v]:
            representative[v] = representative[representative[v]]
            v = representative[v]
        return v
    edges = om.MItMeshEdge(path)
    pairs = []
    while not edges.isDone():
        a,b = edges.vertexId(0),edges.vertexId(1)
        representative[find(a)] = find(b)
        pairs.append((a,b))
        edges.next()
    shells = defaultdict(list)
    for i in range(count):
        shells[find(i)].append(i)
    return list(shells.values()), pairs


class WeightPlan:
    def __init__(self, mesh, root, welded=False):
        self.mesh = mesh
        self.joints, parents, branches, self.names = skeleton(root)
        path = dag(mesh)
        pts = om.MFnMesh(path).getPoints(om.MSpace.kWorld)
        points = np.array([(p.x,p.y,p.z) for p in pts], dtype=float)
        # DAG matrices and mesh API points both use Maya's internal centimeters.
        coords = np.array([list(dag(j).inclusiveMatrix())[12:15] for j in self.joints])
        n = len(points)
        self.shells,edges = topology(path,n)
        distances = np.full((len(self.names),n),np.inf)
        self.start = np.zeros(distances.shape,dtype=np.int32)
        self.end = np.zeros_like(self.start)
        self.t = np.zeros_like(distances)
        # Use one rigid body region around the body pivot up to the leg sockets.
        offsets = [np.linalg.norm(coords[j]-coords[0]) for j,p in enumerate(parents) if p==0]
        nonzero = [d for d in offsets if d>1e-10]
        radius = min(nonzero)*.70 if nonzero else 0.
        distances[0] = np.maximum(0., np.linalg.norm(points-coords[0],axis=1)-radius)
        for j in range(1,len(self.joints)):
            group = branches[j]
            p = parents[j] if parents[j]!=0 else j
            axis = coords[j]-coords[p]
            length2 = np.dot(axis,axis)
            delta = points-coords[p]
            fraction = np.clip(np.einsum('ij,j->i',delta,axis)/length2,0,1) if length2>1e-20 else np.zeros(n)
            dist = np.linalg.norm(delta-fraction[:,None]*axis,axis=1)
            better = dist<distances[group]
            distances[group,better]=dist[better]
            self.start[group,better]=p
            self.end[group,better]=j
            self.t[group,better]=fraction[better]
        nearest = np.argmin(distances,axis=0)
        self.owner = np.empty(n,dtype=int)
        for shell in self.shells:
            # Equal votes per vertex prevent a single end near a crossing from stealing a shell.
            votes = np.bincount(nearest[shell],minlength=len(self.names))
            tied = np.flatnonzero(votes==votes.max())
            best = tied[np.argmin(np.mean(distances[tied][:,shell],axis=1))]
            self.owner[shell]=best
        if welded:
            self.partition_welded(points,edges,distances,nearest)

    def partition_welded(self,points,edges,distances,nearest):
        neighbors = [[] for _ in points]
        for a,b in edges:
            length = max(1e-12,np.linalg.norm(points[a]-points[b]))
            neighbors[a].append((b,length))
            neighbors[b].append((a,length))
        ordered = np.partition(distances,1,axis=0)
        certain = ordered[0] < .65*ordered[1]
        for shell in self.shells:
            seeds = [v for v in shell if certain[v]]
            if len(set(nearest[seeds]))<2:
                continue
            costs = {v:0. for v in seeds}
            queue = [(0.,int(nearest[v]),v) for v in seeds]
            heapq.heapify(queue)
            while queue:
                cost,label,v = heapq.heappop(queue)
                if cost!=costs[v]:
                    continue
                self.owner[v]=label
                for w,length in neighbors[v]:
                    new = cost+length
                    if new<costs.get(w,float('inf')):
                        costs[w]=new
                        heapq.heappush(queue,(new,label,w))

# Maya registers this command from the same .py file. One bulk skin edit
# stores one undo record instead of a full skin snapshot per vertex batch.
def maya_useNewAPI():
    pass


COMMAND = 'mtWriteBranchSkinWeightsV1'
BRIDGE = '_mt_skin_weights_pending_v1'


class SetWeightsCommand(om.MPxCommand):
    def doIt(self,args):
        token = args.asString(0)
        skin,mesh,vertices,new = sys.modules[BRIDGE].jobs.pop(token)
        selection = om.MSelectionList()
        selection.add(skin)
        self.skin = oma.MFnSkinCluster(selection.getDependNode(0))
        self.mesh = dag(mesh)
        comp = om.MFnSingleIndexedComponent()
        self.component = comp.create(om.MFn.kMeshVertComponent)
        comp.addElements(vertices)
        self.influences = om.MIntArray(range(len(self.skin.influenceObjects())))
        self.previous,_ = self.skin.getWeights(self.mesh,self.component)
        self.updated = om.MDoubleArray(new.ravel())
        self.redoIt()

    def redoIt(self):
        self.skin.setWeights(self.mesh,self.component,self.influences,self.updated,False)

    def undoIt(self):
        self.skin.setWeights(self.mesh,self.component,self.influences,self.previous,False)

    def isUndoable(self):
        return True


def initializePlugin(plugin):
    om.MFnPlugin(plugin,'Maya Master Tools','1.0','Any').registerCommand(COMMAND,SetWeightsCommand)


def uninitializePlugin(plugin):
    om.MFnPlugin(plugin).deregisterCommand(COMMAND)


def data_plug(name):
    selection = om.MSelectionList()
    selection.add(name)
    return selection.getPlug(0)


def visible_to_skin(mesh,skin):
    # Replay downstream component deletions on private mesh data carrying vertex IDs.
    source=cmds.connectionInfo(mesh+'.inMesh',sourceFromDestination=True)
    chain=[]
    while source:
        node=source.split('.')[0]
        if node==skin:
            break
        if cmds.nodeType(node)!='deleteComponent':
            raise ValueError('Unsupported mesh history after the skinCluster: '+node+
                             '. No weights were written.')
        chain.append(node)
        source=cmds.connectionInfo(node+'.inputGeometry',sourceFromDestination=True)
    if not source:
        raise ValueError('Could not trace the visible mesh back to its skinCluster.')
    count=om.MFnMesh(dag(mesh)).numVertices
    if not chain:
        return np.arange(count)
    container=om.MFnMeshData().create()
    mesh_copy=om.MFnMesh().copy(data_plug(source).asMObject(),container)
    fn=om.MFnMesh(mesh_copy)
    points=fn.getPoints()
    fn.setPoints(om.MPointArray([om.MPoint(float(i),p.y,p.z) for i,p in enumerate(points)]))
    temp=[]
    try:
        for original in reversed(chain):
            duplicate=cmds.duplicate(original,name='mtSkinVertexMap#')[0]
            upstream=temp[-1] if temp else None
            temp.append(duplicate)
            if upstream:
                cmds.connectAttr(upstream+'.outputGeometry',duplicate+'.inputGeometry',force=True)
            else:
                data_plug(duplicate+'.inputGeometry').setMObject(container)
        mapped=om.MFnMesh(data_plug(temp[-1]+'.outputGeometry').asMObject()).getPoints()
        raw=np.array([p.x for p in mapped])
        indices=np.rint(raw).astype(int)
        if (len(indices)!=count or len(np.unique(indices))!=count or
                not np.array_equal(raw,indices) or np.any(indices<0) or np.any(indices>=len(points))):
            raise ValueError('Could not verify the vertex mapping through the mesh history.')
        return indices
    finally:
        if temp:
            cmds.delete(temp)


@contextmanager
def skin_topology(mesh,skin):
    # Maya clips component IDs to the evaluated output shape. Expose the original
    # skin topology only during the bulk command; Undo replays the same sequence.
    plug=mesh+'.inMesh'
    previous=cmds.connectionInfo(plug,sourceFromDestination=True)
    source=previous
    while source.split('.')[0]!=skin:
        node=source.split('.')[0]
        if not node or cmds.nodeType(node)!='deleteComponent':
            raise ValueError('Unsupported topology after the skinCluster.')
        source=cmds.connectionInfo(node+'.inputGeometry',sourceFromDestination=True)
    if previous==source:
        yield
        return
    cmds.connectAttr(source,plug,force=True)
    try:
        om.MFnMesh(dag(mesh)).numVertices
        yield
    finally:
        cmds.connectAttr(previous,plug,force=True)


def bulk_write(skin,plan,indices,override):
    if not hasattr(cmds,COMMAND):
        cmds.loadPlugin(__file__,quiet=True)
    sel = om.MSelectionList()
    sel.add(skin)
    fn = oma.MFnSkinCluster(sel.getDependNode(0))
    influences = {d.fullPathName():i for i,d in enumerate(fn.influenceObjects())}
    columns = np.array([influences.get(j,-1) for j in plan.joints])
    vertices = np.array(sorted(indices),dtype=int)
    physical = visible_to_skin(plan.mesh,skin)[vertices]
    order = np.argsort(physical)
    vertices = vertices[order]
    physical = physical[order]
    group = plan.owner[vertices] if override is None else override
    a = columns[plan.start[group,vertices]]
    b = columns[plan.end[group,vertices]]
    if np.any(a<0) or np.any(b<0):
        raise ValueError("Missing influence for the selected region.")
    t = plan.t[group,vertices]
    rows = np.arange(len(vertices))
    weights = np.zeros((len(vertices),len(influences)),dtype=float)
    weights[rows,a] = 1.-t
    weights[rows,b] += t
    bridge = sys.modules.setdefault(BRIDGE,types.ModuleType(BRIDGE))
    if not hasattr(bridge,'jobs'):
        bridge.jobs = {}
    token = uuid.uuid4().hex
    bridge.jobs[token] = (skin,plan.mesh,physical.tolist(),weights)
    try:
        with skin_topology(plan.mesh,skin):
            getattr(cmds,COMMAND)(token)
    finally:
        bridge.jobs.pop(token,None)


@contextmanager
def undo_edit():
    if not cmds.undoInfo(q=True,state=True):
        raise ValueError('Enable Maya Undo before writing weights.')
    cmds.undoInfo(openChunk=True,chunkName='Smart Skin Weights')
    try:
        temp=cmds.createNode('network',name='mtWeightTransaction#')
        cmds.delete(temp)
        yield
    except Exception:
        cmds.undoInfo(closeChunk=True)
        cmds.undo()
        raise
    else:
        cmds.undoInfo(closeChunk=True)


def mesh_components(mesh,indices):
    ids = sorted(indices)
    if not ids:
        return []
    result=[]
    first=last=ids[0]
    for v in ids[1:]:
        if v==last+1:
            last=v
            continue
        result.append(f'{mesh}.vtx[{first}:{last}]')
        first=last=v
    result.append(f'{mesh}.vtx[{first}:{last}]')
    return result


def skin_for(mesh):
    skins = list(dict.fromkeys(cmds.ls(cmds.listHistory(mesh,pruneDagObjects=True) or [],type='skinCluster') or []))
    if len(skins)>1:
        raise ValueError('This mesh has multiple skinClusters. Choose a mesh with one skin layer.')
    return skins[0] if skins else None


def write_weights(plan,indices,override=None):
    indices=list(indices)
    if not indices:
        raise ValueError('No vertices selected.')
    group=plan.owner[indices] if override is None else override
    used=np.union1d(plan.start[group,indices],plan.end[group,indices])
    required=[plan.joints[i] for i in used]
    skin=skin_for(plan.mesh)
    if not skin and len(indices)!=len(plan.owner):
        raise ValueError('Run Auto-weight whole mesh once before correcting selected faces.')
    if skin:
        active={full(n) for n in cmds.skinCluster(skin,q=True,influence=True)}
        if not active.intersection(plan.joints):
            raise ValueError('The picked skeleton and existing skinCluster have no common joints.')
        for n in active:
            if cmds.objExists(n+'.liw') and cmds.getAttr(n+'.liw'):
                raise ValueError('Unlock the skin influence before applying: '+n)
        if set(required)-active and len(cmds.skinCluster(skin,q=True,geometry=True) or [])>1:
            raise ValueError('This shared skinCluster is missing rig joints. Add its influences first.')
        if cmds.getAttr(skin+'.maintainMaxInfluences') and cmds.getAttr(skin+'.maxInfluences')<2:
            raise ValueError('Set the skinCluster maximum influences to at least 2 for joint blending.')
    with undo_edit():
        if not skin:
            skin=cmds.skinCluster(plan.joints,plan.mesh,toSelectedBones=True,normalizeWeights=1,maximumInfluences=2)[0]
        else:
            for joint in required:
                if joint not in active:
                    cmds.skinCluster(skin,e=True,addInfluence=joint,weight=0)
        bulk_write(skin,plan,indices,override)
    return skin


def selected_vertices(mesh):
    selected=cmds.ls(sl=True,long=True) or []
    if not selected or any('.' not in s or mesh_shape(s.split('.')[0])!=mesh for s in selected):
        raise ValueError('Select faces, edges or vertices on the picked mesh.')
    converted=cmds.polyListComponentConversion(selected,toVertex=True)
    return sorted({int(v.rsplit('[',1)[1][:-1]) for v in cmds.ls(converted,flatten=True) or []})


class SkinWindow(W.QDialog):
    def __init__(self,parent):
        super().__init__(parent)
        self.setObjectName('MTSmartSkinWeights')
        self.setWindowTitle('Smart Skin Weights | Maya Master Tools')
        self.setAttribute(QtCore.Qt.WidgetAttribute.WA_DeleteOnClose)
        self.resize(510,490)
        self.setStyleSheet(STYLE)
        self.root_id=self.mesh_id=None
        self.box=W.QVBoxLayout(self)
        title=W.QLabel('Smart Skin Weights')
        title.setObjectName('headline')
        self.box.addWidget(title)
        self.mesh_btn=self.button('Pick selected polygon mesh',self.pick_mesh)
        self.root_btn=self.button('Pick selected body / root joint',self.pick_root)
        self.welded=W.QCheckBox('Partition welded shells across limbs')
        self.box.addWidget(self.welded)
        self.note('Use the neutral pose. Each disconnected shell goes to one branch. Enable partitioning if the body and legs share welded vertices.')
        self.branch=W.QComboBox()
        self.box.addWidget(self.branch)
        self.button('Preview vertices assigned to this branch',self.preview)
        self.button('Auto-weight whole mesh',self.apply_all).setObjectName('primary')
        self.note('For a correction, choose Body only or a limb above, then select faces on the mesh. Whole-mesh auto-weighting recalculates previous corrections.')
        self.expand=W.QCheckBox('Include entire shells touched by my selection')
        self.box.addWidget(self.expand)
        self.button('Weight selected region to chosen branch',self.apply_selection)
        self.status=self.note('')
        self.box.addStretch()

    def note(self,text):
        w=W.QLabel(text)
        w.setWordWrap(True)
        self.box.addWidget(w)
        return w

    def button(self,text,action):
        b=W.QPushButton(text)
        def invoke(*_):
            try:
                action()
            except Exception as exc:
                self.status.setText(str(exc))
        b.clicked.connect(invoke)
        self.box.addWidget(b)
        return b

    def pick_mesh(self):
        nodes=cmds.ls(sl=True,long=True,objectsOnly=True) or []
        if len(nodes)!=1:
            raise ValueError('Select one polygon mesh.')
        mesh=mesh_shape(nodes[0])
        self.mesh_id=cmds.ls(mesh,uuid=True)[0]
        self.mesh_btn.setText('Mesh   ·   '+mesh.rsplit('|',1)[-1])

    def pick_root(self):
        nodes=cmds.ls(sl=True,long=True,type='joint') or []
        if len(nodes)!=1:
            raise ValueError('Select the body joint alone.')
        names=skeleton(nodes[0])[3]
        self.root_id=cmds.ls(nodes[0],uuid=True)[0]
        self.root_btn.setText('Body   ·   '+nodes[0].rsplit('|',1)[-1])
        self.branch.clear()
        self.branch.addItems(names)

    def plan(self):
        if not self.mesh_id or not self.root_id:
            raise ValueError('Pick the mesh and body joint first.')
        return WeightPlan(full(self.mesh_id),full(self.root_id),self.welded.isChecked())

    def preview(self):
        plan=self.plan()
        ids=np.flatnonzero(plan.owner==self.branch.currentIndex())
        if len(ids):
            cmds.select(mesh_components(plan.mesh,ids),r=True)
        else:
            cmds.select(clear=True)
        self.status.setText(f'{len(ids):,} vertices assigned to {self.branch.currentText()} in the automatic preview.')

    def apply_all(self):
        plan=self.plan()
        skin=write_weights(plan,range(len(plan.owner)))
        self.status.setText(f'Weighted {len(plan.owner):,} vertices across {len(plan.shells)} shells on {skin}. One Undo restores the previous skin.')

    def apply_selection(self):
        plan=self.plan()
        ids=selected_vertices(plan.mesh)
        if self.expand.isChecked():
            selected=set(ids)
            ids=[v for shell in plan.shells if not selected.isdisjoint(shell) for v in shell]
        write_weights(plan,ids,self.branch.currentIndex())
        self.status.setText(f'Weighted {len(ids):,} vertices to {self.branch.currentText()}.')


def show():
    parent=wrapInstance(int(OpenMayaUI.MQtUtil.mainWindow()),W.QWidget)
    for w in W.QApplication.topLevelWidgets():
        if w.objectName()=='MTSmartSkinWeights':
            w.close()
    dialog=SkinWindow(parent)
    dialog.show()
    return dialog


if __name__=='__main__':
    _dialog=show()
