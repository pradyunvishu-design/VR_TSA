"""Offline stock study. Geometry in Unity metres relative to a cart footprint."""
from dataclasses import dataclass
from pathlib import Path
import re
import sys

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parent / "TeleportSurvey"))
from world import (ASSETS, SCRIPTS, read, scenes, Box, Room, Rays, FACES, boundary,
                   rotation, norm, unit, UP, ancestors, bpy, np)
import check as routes

# yaw 0 faces the -Z edge. Positive 90 faces -X. Keep pickup pivots 83 mm
# above the model floor, 85 mm above the stock scene's worktop.
GESTURES = ("rub", "loosen", "thrusts", "backblows")
PIECES = ("safety", "monitor", "call", "water", "pressure", "tourniquet", "protect", "shelter")
# The rear strip has four low-profile practice choices. The right edge
# carries the two bleeding supplies clear of the raised lid.
PLAN = {
    "rub":        (-1.050, .805, 180), "loosen":    (-.645, .805, 180),
    "thrusts":    (-.240, .805, 180), "backblows":  (.165, .805, 180),
    "water":      (-.690,-.71, 0), "call":        (-.230,-.71, 0),
    "protect":    ( .230,-.71, 0), "shelter":     ( .690,-.71, 0),
    "safety":     (-1.015, .237, 90), "monitor":  (-1.015,-.237, 90),
    "pressure":   ( 1.015,-.095,-90), "tourniquet": ( 1.015,-.495,-90)
}
CASE_AT = np.array((.85, .897, .65))
TURN = rotation(180)
BASELINE = (
    "safety call epinephrine monitor water",
    "safety call backblows thrusts monitor water",
    "safety call pressure tourniquet monitor water loosen",
    "safety call pressure tourniquet preserve monitor water loosen",
    "safety call shelter protect monitor water rub"
)
CARTS = (np.array((-5.35, 0, -3.35)), np.array((-2.95, 0, -18.0)))
NORMAL = np.array((0.,0.,-1.))


def tilt(degree):
    c, s = np.cos(np.radians(degree)), np.sin(np.radians(degree))
    return np.array([[1.,0,0],[0,c,-s],[0,s,c]])


@dataclass
class Model:
    key: str
    meshes: dict
    points: dict

    def visible(self):
        for name, tri in self.meshes.items():
            if name not in ("Connected","Riser","Lock"):
                yield tri

    def __post_init__(self):
        self.tri = np.concatenate(list(self.visible()))

    @classmethod
    def load(cls,key):
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.ops.wm.fbx_import(filepath=str(ASSETS/"Resources/FieldKit"/(key+".fbx")))
        markers = {o.name:np.array(o.matrix_world.translation) for o in bpy.context.scene.objects
                   if o.type=="EMPTY"}
        origin = markers["Origin"]
        basis = np.array([markers[k]-origin for k in ("Right","Up","Forward")])
        assert np.allclose(basis @ basis.T,np.eye(3),atol=1e-5)
        meshes = {}
        for obj in bpy.context.scene.objects:
            if obj.type != "MESH": continue
            m = np.array(obj.matrix_world)
            verts = np.empty((len(obj.data.vertices),3),np.float32)
            tri = np.empty((len(obj.data.loop_triangles),3),np.int32)
            obj.data.vertices.foreach_get("co",verts.ravel())
            obj.data.loop_triangles.foreach_get("vertices",tri.ravel())
            points = (verts @ m[:3,:3].T + m[:3,3]-origin) @ basis.T
            meshes[obj.name] = points[tri]
        return cls(key,meshes,{k:basis @ (v-origin) for k,v in markers.items()})


@dataclass
class Item:
    key: str
    hit: Box
    plate: Box
    art: np.ndarray
    edge: np.ndarray
    stock: bool

    @property
    def focus(self):
        # A visible centre on the top of the item. The collision centre is often
        # well above a flat phone, which matters for the low seated controller.
        if self.stock:
            v=self.art.reshape(-1,3)
            return (v.min(axis=0)+v.max(axis=0))*.5
        return self.plate.center-self.plate.axes[:,2]*.006


def station(models, layout="strip"):
    items = []
    for key, (x,z,yaw) in PLAN.items():
        facing = rotation(yaw)
        edge = facing @ NORMAL
        strip = layout=="strip" and key in GESTURES
        if key in GESTURES and not strip: z=.710
        y = .944 if strip else .968
        hit = boundary(key,np.array((x,y,z)) + (0 if strip else .070)*edge,
                       (.368,.092,.195) if strip else (.325,.140,.380),yaw,True)
        # The trigger includes the plaque, so the user can aim at either.
        plate = Box(key+" plate",
                    np.array([x,.940 if strip else .916,z])+(0. if strip else .194)*edge,
                    .5*np.array([.358 if strip else .316,.174 if strip else .112,.008]),
                    facing @ tilt(64 if strip else 75))
        art = (models[key].tri @ facing.T + (x,.897,z)) if not strip else np.empty((0,3,3))
        items.append(Item(key,hit,plate,art,edge,not strip))
    return items


def lid(models, degrees):
    kit=models["kit"]
    rotation_local=tilt(degrees)
    pivot=kit.points["Hinge"]
    def arc(p):
        return ((p-pivot) @ rotation_local.T + pivot) @ TURN.T + CASE_AT
    handle=arc(kit.points["Handle"])
    touch=Box("lid",arc(kit.points["Handle"]+(0.,-.025,.075)),np.array([.43,.099,.208])*.5,
              TURN @ rotation_local,True)
    return touch,handle,arc(kit.meshes["Lid"])


def check_source():
    requirements = {
        "PracticePlayer.cs": ("hit.distance<3", "care.AvailableTool(tool)", "KeyCode.E"),
        "VRInteractionManager.cs": ("gripDown&&hitDistance<2.5f", "care.Grab(tool,hand)"),
        "FieldKit/ResponseKit.cs": ("-.025f,.075f", ".43f,.099f,.208f", "1.95f",
                                    ".168f,.078f,.17f", ".14f*.14f"),
        "FieldKit/KitMechanism.cs": ("Seconds=.52f", "Arc=104f"),
        "FieldKit/FieldInstrument.cs": ("Tray=-.083f", "104f*Mathf.Clamp01"),
        "FieldKit/TreatmentManager.Kits.cs": (".85f,.5f*top.localScale.y+.002f,.65f","where,180f"),
        "TrainingManager.cs": ("tools=FindObjectsByType<TreatmentTool>()",),
        "PersonalKit/TreatmentManager.Carry.cs": ("if(!mount||!mount.Valid)return;",),
        "FieldCareArt/TreatmentManager.Workshop.cs": ('item.actionId=="preserve"',),
        "Interface/PracticeOptions.cs": ("0=>.55f,1=>.80f,_=>1f",),
        "StationStock/StationStock.cs": (
            "!room.Assessment","!care.HasPersonalDevice","!care.PersonalTrainer.Art",
            "if(!sites[i].Ready(care.Kit(i)))returnfalse;", "if(!site.Build(font))returnfalse;",
            "if(!site.Show())returnfalse;", "if(!installed)foreach(varsiteinsites)site.Abort();",
            ".368f,.092f,.195f",".325f,.140f,.380f","0,-.036f,0","0,-.012f,-.070f",
            "gesture?.940f:.916f","gesture?0f:.194f","gesture?64f:75f",
            ".358f,.174f,.008f",".316f,.112f,.008f","newVector3(x,.98f,z)",
        ),
        "StationStock/StationGesture.cs": ("form.forceRenderingOff=!owner.Held;",),
    }
    for path,terms in requirements.items():
        code="".join(read(SCRIPTS/path).split())
        for term in terms: assert term in code,(path,term)
    assert len(PLAN)==12 and set(PLAN)==set(GESTURES+PIECES)
    code=read(SCRIPTS/"StationStock/StationStock.cs")
    card=re.findall(r'\("(\w+)",\s*"([^"]+)",\s*([.\d-]+)f,\s*([.\d-]+)f,\s*([.\d-]+)f\)',code)
    assert len(card)==12 and {key:(float(x),float(z),float(turn)) for key,label,x,z,turn in card}==PLAN
    assert all("epinephrine" not in text.lower() and "preserve" not in text.lower() for _,text,*_ in card)
    # The original hold lifecycle controls visibility without a frame callback.
    life=read(SCRIPTS/"TreatmentTool.cs")
    take=life.split("public void Grab(",1)[1].split("public void Release(",1)[0]
    drop=life.split("public void Release(",1)[1]
    assert take.index("Held = true") < take.index("transform.SetParent(")
    assert drop.index("Held = false") < drop.index("transform.SetParent(")
    assert set(re.findall(r'\("(\w+)", "',read(SCRIPTS/"FieldKit/ResponseKit.cs").split('};')[0])) == set(PIECES)-{"shelter","water"}


def check_scene(scene,j):
    carts=[]
    for go in scene.transforms:
        if scene.docs[go].attr("m_Name")=="Instrument worktop":
            m,p,active=scene.world(go)
            assert active and np.allclose(m,np.diag([2.62,.09,2.05]))
            carts.append(np.asarray(p)-.85*UP)
    carts.sort(key=lambda v:-v[2])
    assert np.allclose(carts,CARTS)
    baseline=[{},{}]
    for tool in scene.components(114,"TreatmentTool"):
        go=tool.ref("m_GameObject")
        scale,world,active=scene.world(go)
        wing=int(world[2]<-10)
        pivot=np.array(world)-CARTS[wing]
        action=tool.attr("actionId")
        assert active and np.allclose(scale,np.eye(3))
        assert abs(pivot[0])<=1.10 and abs(pivot[2])<=.8 and abs(pivot[1]-.98)<.0001
        assert action not in baseline[wing]
        baseline[wing][action]=pivot
    for group in baseline:
        assert set(group)==set(BASELINE[j].split())
    assert all(np.allclose(p,baseline[1][k],atol=1e-5) for k,p in baseline[0].items())
    for marker in ("Equipment label"," tray label"):
        assert sum(scene.docs[go].attr("m_Name").endswith(marker) for go in scene.transforms)==2*len(baseline[0])
    for kind,f,expect in (("PracticePlayer","speed",4.2), ("VRInteractionManager","moveSpeed",1.8)):
        comp,=scene.components(114,kind)
        assert np.isclose(float(comp.attr(f)),expect),(scene.name,kind,comp.attr(f))
    return baseline[0]
