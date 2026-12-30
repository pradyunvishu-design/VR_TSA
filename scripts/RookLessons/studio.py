"""Consistent close views of existing PULSE props. Coordinates use millimetres, +Z up."""
from pathlib import Path
import sys

import bpy
from mathutils import Matrix,Vector
import numpy as np

ROOT=Path(__file__).resolve().parents[2]
sys.path[:0]=[str(ROOT/'scripts/PersonalKit'),str(ROOT/'scripts')]
from kit import RES,imported,split,world_points,triangles,frame,turn,transform,unit,Item,mesh_part
from survey import glove,finger_states,prop_seat,surface
from render_kit import place
from FieldCareArt.preview import print_material

TEMP=ROOT/'tmp/rook-lessons'
DOC=ROOT/'Design/PracticeDevelopment/Immersive/RookLessons'
ART=RES/'RookLessons'
CODE=RES.parent/'Scripts/RookLessons'
WIDTH,HEIGHT=488,384


def sleeve(left):
    # Original supporting fabric for these renders only. Continue the actual glove
    # cuff off the edge of the crop, with no exposed cut planes.
    cloth=Item('Responder')
    th=np.linspace(0.,np.pi*2,49)
    def curve(q):return np.sign(q)*np.abs(q)**.68
    pts=[]
    for y,w,h in [(105,31,20),(110,33,21.2),(117,34,24),(126,34,24.8),
                  (130,37,27),(136,38,28.5),(142,37,27.5),(164,40,31),
                  (205,46,36),(254,52,43),(334,56,47),(420,57,48),(1060,55,47)]:
        x=curve(np.cos(th))*w+(-1.7 if left else 1.7)
        z=curve(np.sin(th))*h+.9
        pts.append(np.stack((x,np.full(len(th),-y),z),axis=1))
    pts=np.array(pts)
    normal=unit(np.cross(np.gradient(pts,axis=1),np.gradient(pts,axis=0)))
    for a,b,shade in ((0,3,'sea'),(3,5,'ink'),(5,12,'carbon')):
        cloth.grid(pts[a:b+1],normal[a:b+1],shade)
    key,v,f=next(cloth.batches())
    return mesh_part('Sleeve',(v,f))


class Hand:
    def __init__(self,left,form,rest=0.):
        self.ob,self.marks=glove(left)
        self.arm=sleeve(left)
        self.faces=triangles(self.ob)
        self.states=finger_states(self.ob)
        self.pts=self.states[form]*(1.-rest)+self.states['Rest']*rest
        if form!='Rest': self.ob.data.shape_keys.key_blocks[form].value=1.-rest
        self.mat=print_material()
        node=next(n for n in self.mat.node_tree.nodes if n.type=='TEX_IMAGE')
        node.image=bpy.data.images.load(str(RES/'ResponderHands/GloveWeave.png'),check_existing=True)

    def move(self,motion):
        place(self.ob,motion,self.mat)
        place(self.arm,motion,print_material())
        self.motion=motion
        self.pts=transform(self.pts,motion)
        self.tree=surface(self.pts,self.faces)

    def hold(self,key,motion):
        rotation,point=prop_seat(self.marks,key)
        self.move(motion@frame(-rotation@point,rotation))


def gear(name):
    return split(imported(RES/'FieldKit'/(name+'.fbx')))


def basis(approach,up):
    y=unit(np.array(approach))
    x=unit(np.cross(y,up))
    return np.stack([x,y,np.cross(x,y)],axis=1)


def view(width,focus,direction,up=(0.,0.,1.),backdrop=True):
    scene=bpy.context.scene
    focus=np.array(focus)*.001
    width*=.001
    rig=basis(-np.array(direction),up)
    right,forward,high=rig.T
    lens=bpy.data.cameras.new('Demonstration')
    lens.type='ORTHO'
    lens.ortho_scale=width
    lens.clip_start=.001
    camera=bpy.data.objects.new('Detail',lens)
    scene.collection.objects.link(camera)
    camera.matrix_world=Matrix(frame(focus-forward*2,np.stack((right,high,-forward),axis=1)))
    scene.camera=camera
    scene.world=bpy.data.worlds.new('Diffuse')
    scene.world.use_nodes=True
    scene.world.node_tree.nodes['Background'].inputs[0].default_value=(.28,.39,.51,1)
    scene.world.node_tree.nodes['Background'].inputs[1].default_value=.54
    if backdrop:
        bpy.ops.mesh.primitive_plane_add(size=5.)
        plane=bpy.context.object
        plane.matrix_world=Matrix(frame(focus+forward*1.7,np.stack((right,high,-forward),axis=1)))
        plane.visible_shadow=plane.visible_diffuse=plane.visible_glossy=False
        mat=bpy.data.materials.new('Blue slate')
        mat.use_nodes=True
        nodes=mat.node_tree.nodes
        links=mat.node_tree.links
        uv=nodes.new('ShaderNodeTexCoord')
        gradient=nodes.new('ShaderNodeVectorMath')
        gradient.operation='DISTANCE'
        gradient.inputs[1].default_value=(.45,.64,0)
        links.new(uv.outputs['Window'],gradient.inputs[0])
        tone=nodes.new('ShaderNodeValToRGB')
        tone.color_ramp.elements[0].color=(.062,.137,.195,1.)
        tone.color_ramp.elements[1].position=.8
        tone.color_ramp.elements[1].color=(.006,.022,.046,1.)
        links.new(gradient.outputs['Value'],tone.inputs[0])
        glow=nodes.new('ShaderNodeEmission')
        links.new(tone.outputs[0],glow.inputs[0])
        links.new(glow.outputs[0],nodes['Material Output'].inputs[0])
        plane.data.materials.append(mat)
    size=max(width,.52)
    for label,offset,dims,power,light in (
        ('Window',(-.75,-.95,1.15),(.98,1.08),34,(1,.91,.83)),
        ('Contour',(.3,.75,1.),(.83,.4),27,(.66,.89,1)),
        ('Bounce',(.66,-1.09,.20),(.82,.95),16,(.87,.94,1)),
        ('Lower fill',(-.25,-.47,-1.08),(.80,.83),7,(.76,.93,1.))):
        data=bpy.data.lights.new(label,type='AREA')
        data.shape='RECTANGLE'
        data.size,data.size_y=np.array(dims)*size
        data.energy=power*size*size
        data.color=light
        lamp=bpy.data.objects.new(label,data)
        scene.collection.objects.link(lamp)
        lamp.location=focus+rig@offset*size
        lamp.rotation_euler=(Vector(focus)-lamp.location).to_track_quat('-Z','Y').to_euler()


def render(name,full=False):
    scene=bpy.context.scene
    scene.render.engine='CYCLES'
    scene.cycles.device='CPU'
    scene.render.threads_mode='FIXED'
    scene.render.threads=2
    scene.cycles.samples=10 if full else 4
    scene.cycles.max_bounces=4
    scene.cycles.transparent_max_bounces=16
    scene.cycles.use_denoising=True
    scene.render.resolution_x=WIDTH*(2 if full else 1)
    scene.render.resolution_y=HEIGHT*(2 if full else 1)
    scene.render.resolution_percentage=100
    scene.view_settings.view_transform='AgX'
    scene.view_settings.look='AgX - Medium High Contrast'
    scene.render.image_settings.file_format='PNG'
    scene.render.image_settings.color_mode='RGB'
    scene.render.use_stamp=False
    scene.render.use_stamp_filename=False
    folder=TEMP/('frames' if full else 'pilots')
    folder.mkdir(parents=True,exist_ok=True)
    scene.render.filepath=str(folder/(name+'.png'))
    bpy.ops.render.render(write_still=True)


def shell(ob):
    graph=bpy.context.evaluated_depsgraph_get()
    return surface(world_points(ob,graph)*1000,triangles(ob))


def settle(hand,rotation,dest,probe,out,items):
    # Seat an intact glove against the first physical cloth/prop surface in
    # its approach. Stop just clear of the material, without a cut-through.
    xyz=(hand.pts-probe)@rotation.T+dest
    normal=unit(np.asarray(out))
    def blocked(mm):
        tree=surface(xyz+normal*mm,hand.faces)
        return any(other.overlap(tree) for other in items)
    low=next((mm for mm in range(115,-105,-5) if blocked(mm)),None)
    assert low is not None and low<115,('No safe gesture fit',low)
    high=low+5.
    for _ in range(8):
        middle=(high+low)*.5
        if blocked(middle):low=middle
        else:high=middle
    hand.move(frame(dest-rotation@probe+normal*(high+.1),rotation))
    assert not any(other.overlap(hand.tree) for other in items)
    return high
