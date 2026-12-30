"""A continuous original glove finish with a sealed wrist lip and fine knitted cuff."""
from functools import lru_cache
from pathlib import Path

import numpy as np
from PIL import Image

ROOT=Path(__file__).resolve().parents[2]
ASSETS=ROOT/'New Unity Project/Assets/Practice'
ART=ASSETS/'Resources/ResponderHands'
SCRIPTS=ASSETS/'Scripts/Hands'
TEMP=ROOT/'tmp/hand-art'
REVIEW=ROOT/'Design/PracticeDevelopment/Immersive/Hands'


@lru_cache(maxsize=1)
def surface():
    count=1024
    v,u=np.mgrid[0:count,0:count]/count
    v=1-v
    rng=np.random.default_rng(260342)
    def paint(h):
        return np.array(tuple(bytes.fromhex(h)),float)
    def mix(a,b,t):
        return a+(b-a)*np.asarray(t)[...,None]
    colour=mix(paint('32898F'),paint('48AFAF'),np.clip((v-.15)*1.76,0,1))
    # A very fine raised stipple at the fingertips and on the palm. Avoid high-contrast moire.
    front=np.exp(-((u-.637)/.21)**6)
    grip=front*np.clip((v-.4)*12,0,1)
    stipple=np.cos(2*np.pi*94*u)*np.cos(2*np.pi*119*v)
    colour+=grip[...,None]*(3.0+4.1*np.maximum(0,stipple)**2)[...,None]
    # Fine elastic gathers visible primarily on the palm and at the flexion creases.
    folds=np.zeros_like(v)
    for centre in (.675,.796,.813,.891):
        groove=v-centre+.011*np.sin((u-.68)*5.7)+.002*np.sin(u*31)
        folds+=front*np.exp(-np.square(groove/.0022))
        folds+=.44*np.exp(-np.square((u-.13)/.102)-np.square(groove/.0023))
    for centre in (.278,.298,.331):
        band=centre+.008*np.sin(13*u+centre*60)
        folds+=.42*np.exp(-np.square((v-band)/.0031))
    folds+=.80*np.exp(-np.square((v-.548+.08*np.sin((u-.493)*6.3))/.003)-np.square((u-.71)/.122))
    colour*=1-.079*folds[...,None]
    colour=mix(colour,paint('276974'),np.exp(-((v-.148)/.017)**2))
    colour=mix(colour,paint('54ADA7'),np.exp(-((v-.169)/.016)**2))
    fabric=np.full_like(colour,paint('213D4B'))
    fabric=mix(fabric,paint('2B5261'),(v>.048)&(v<.128))
    weave=3.2*np.sin(2*np.pi*u*153)+1.9*np.sin(2*np.pi*(u*111+v*186))
    fabric+=weave[...,None]
    for y,h,w in [(.041,'132C3A',.003),(.057,'487684',.0018),(.091,'96C7BE',.0053),
                  (.109,'FF9E57',.0029),(.128,'173541',.003)]:
        fabric[np.abs(v-y)<w]=paint(h)
    fabric[(np.abs(v-.069)<.00175)&(np.sin(u*2*np.pi*60)>.1)]=paint('65959A')
    colour=mix(colour,fabric,v<.147)
    colour+=rng.normal(0,2.0,(count,count,1))
    return Image.fromarray(np.uint8(np.clip(colour,0,255)))


def preview_material(source):
    import bpy
    mat=bpy.data.materials.new('Aqua nitrile')
    mat.use_nodes=True
    nodes=mat.node_tree.nodes
    shader=nodes['Principled BSDF']
    texture=nodes.new('ShaderNodeTexImage')
    texture.location=(-470,320)
    texture.image=bpy.data.images.load(str(source),check_existing=True)
    mat.node_tree.links.new(texture.outputs['Color'], shader.inputs['Base Color'])
    uv=nodes.new('ShaderNodeUVMap')
    uv.uv_map='Finish'
    uv.location=(-680,-80)
    rough=nodes.new('ShaderNodeSeparateXYZ')
    rough.location=(-420,-80)
    mat.node_tree.links.new(uv.outputs['UV'],rough.inputs['Vector'])
    mat.node_tree.links.new(rough.outputs[0],shader.inputs['Roughness'])
    nodes.active=texture
    return mat
