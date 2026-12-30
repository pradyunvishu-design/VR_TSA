"""Opaque wrapped, sealed and cooled training parcels, using the workshop case at life size."""
import numpy as np
from studio import RES,Hand,print_material,view,frame,basis,shell
from FieldCareArt.preview import recovery


def preserve(index):
    objects=recovery(RES/'FieldCareArt',print_material(),(1,2,4)[index],angle=100)
    if index==2:
        # Overhead view preserves the separating wall between the two compartments.
        for item in objects:
            if item.name=='Board':item.hide_render=True
        view(449,(0.,12.,75.),(.07,-.55,1.))
        return
    for item in objects:
        if item.name in ('Lid','Body','Board','Coolant'):item.hide_render=True
    seals=[(-263.,-126.,18.2),(-498.,-27.,67.63)]
    fingertip=np.array(seals[index])+[0.,0.,6.0]
    helper=Hand(False,'Point')
    rot=basis([-.71,.87,-.34],[0.,0.,1.])
    helper.move(frame(fingertip-rot@helper.marks['Pointer'],rot))
    for item in objects:
        if not item.hide_render:assert not helper.tree.overlap(shell(item)),item.name
    view(448,(-381.,-21.,33.),(.04,-.68,1.))
